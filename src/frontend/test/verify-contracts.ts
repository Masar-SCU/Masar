import assert from 'node:assert';
import {
  api,
  apiClient,
  ApiClientError,
  setAccessToken,
  getAccessToken,
  setUseMockData,
  isUseMockData,
  setAuthFailureHandler,
  refreshAccessToken,
  invalidateSession,
} from '../src/lib/api.ts';
import {
  getCorrelationId,
  getFieldErrors,
  getSafeReturnPath,
  isAuthEndpoint,
  splitFieldErrors,
  validateNewPassword,
} from '../src/lib/auth.ts';
import { useAuthStore } from '../src/stores/useAuthStore.ts';
import type {
  ProblemDetails,
  CohortGapItem,
  CohortGapResponse,
  CohortAtomsResponse,
  StudentListResponse,
  CreateLessonSessionResponse,
  PathResponse,
  PathUnitDetail,
  SystemMetaResponse,
  AuthResponse,
  RegisterResponse,
  PagedResult,
  SkillDto,
  AssessmentAttempt,
  SaveAssessmentAnswersResult,
} from '../src/types/api.ts';
import {
  mockAuth,
  mockRegister,
  mockProfile,
  mockProfileSkills,
  mockProfileCompleteness,
  mockSkillsCatalogue,
  mockCareers,
  mockRecommendations,
  mockGapAnalysis,
  mockMeta,
  mockPath,
  mockUnitDetail,
  mockGameSummary,
  mockReviewsDue,
  mockProjects,
  mockPathPreferences,
  mockNotifications,
} from '../src/mocks/index.ts';

console.log('--- Verifying API Contract Types & Mocks (v2.1.0) ---');

// Ensure mock adapter is active for request-level testing
setUseMockData(true);

// 1. Verify ApiClientError structure & RFC 9457 ProblemDetails extraction
const testProblem: ProblemDetails = {
  type: 'https://masar.app/errors/validation-failed',
  title: 'Validation Failed',
  status: 400,
  code: 'VALIDATION_FAILED',
  detail: 'Field hoursPerWeek is invalid.',
  details: [{ field: 'hoursPerWeek', message: 'Must be between 1 and 20.' }],
  correlationId: '0HN7A2K3P9QRS',
};

const testError = new ApiClientError(
  testProblem.status,
  testProblem.code,
  testProblem.detail,
  testProblem.details,
  testProblem.correlationId,
  testProblem
);

assert.strictEqual(testError.name, 'ApiClientError');
assert.strictEqual(testError.status, 400);
assert.strictEqual(testError.code, 'VALIDATION_FAILED');
assert.strictEqual(testError.correlationId, '0HN7A2K3P9QRS');
assert.strictEqual(testError.details?.length, 1);
assert.strictEqual(testError.details?.[0]?.field, 'hoursPerWeek');
assert.strictEqual(testError.problemDetails?.type, 'https://masar.app/errors/validation-failed');
console.log('✓ ApiClientError RFC 9457 ProblemDetails extraction verified.');

// 2. Verify System Meta mock
assert.strictEqual(mockMeta.contractVersion, '2.1.0');
assert.strictEqual(mockMeta.contentVersion, 1);
assert.strictEqual(mockMeta.algorithmVersion, '2.1.0');
assert.strictEqual(typeof mockMeta.demoMode, 'boolean');
console.log('✓ System Meta mock fixture (v2.1.0) verified.');

// 3. Verify Auth & Register mocks (Findings 4 & 7)
assert.ok(mockAuth.accessToken.length > 0, 'Auth mock must include accessToken');
assert.strictEqual(mockAuth.expiresIn, 900);
assert.ok(['student', 'advisor', 'admin', 'Student', 'Advisor', 'Admin'].includes(mockAuth.role));
assert.strictEqual(mockAuth.user?.email, 'student@ci.suez.edu.eg');
assert.strictEqual(
  (mockAuth as unknown as { refreshToken?: unknown }).refreshToken,
  undefined,
  'AuthResponse must not expose refreshToken in JSON contract'
);
assert.strictEqual(mockRegister.userId, 'd3b07384-d113-404d-b0a8-b6159670eb82');
console.log('✓ Auth & Register mock fixtures verified (no refreshToken, dedicated RegisterResponse).');

// 4. Verify Profile mock & goal derivation invariant
assert.strictEqual(typeof mockProfile.academicYear, 'number');
assert.ok(mockProfile.hoursPerWeek >= 1 && mockProfile.hoursPerWeek <= 20, 'hoursPerWeek must be 1..20');
assert.strictEqual(
  mockProfile.dailyGoalMinutes,
  Math.round((mockProfile.hoursPerWeek * 60) / 7),
  'dailyGoalMinutes must be derived as round(hoursPerWeek * 60 / 7)'
);
assert.strictEqual(typeof mockProfile.timezone, 'string');
assert.ok(mockProfile.interests.length > 0);
console.log('✓ Student Profile & derived dailyGoalMinutes verified.');

// 5. Verify Profile Skills mock
assert.ok(Array.isArray(mockProfileSkills));
for (const s of mockProfileSkills) {
  assert.strictEqual(typeof s.skillId, 'number');
  assert.strictEqual(typeof s.skillName, 'string');
  assert.ok(s.selfLevel >= 0 && s.selfLevel <= 5, 'Level must be 0-5');
}
console.log('✓ Profile Skills mock fixture verified.');

// 6. Verify Profile Completeness mock
assert.ok(mockProfileCompleteness.percentage >= 0 && mockProfileCompleteness.percentage <= 100);
assert.ok(Array.isArray(mockProfileCompleteness.missing));
console.log('✓ Profile Completeness mock fixture verified.');

// 7. Verify Skills Catalogue mock
assert.ok(mockSkillsCatalogue.items.length >= 5);
for (const item of mockSkillsCatalogue.items) {
  assert.strictEqual(typeof item.id, 'number');
  assert.ok(Array.isArray(item.aliases), 'Aliases must be array');
}
console.log('✓ Skills Catalogue mock fixture verified.');

// 8. Verify Careers mock
assert.ok(mockCareers.length >= 3);
for (const c of mockCareers) {
  assert.strictEqual(typeof c.careerId, 'number');
  assert.ok(c.tracks.length > 0, 'Career must have tracks');
}
console.log('✓ Careers mock fixture verified.');

// 9. Verify Career Recommendations mock
assert.strictEqual(typeof mockRecommendations.lowConfidence, 'boolean');
assert.ok(['model-first', 'fallback', 'unavailable'].includes(mockRecommendations.mode));
assert.ok(mockRecommendations.recommendations.length > 0);
for (const rec of mockRecommendations.recommendations) {
  assert.ok(rec.matchScore >= 0 && rec.matchScore <= 100);
  assert.ok(rec.reasons.length > 0);
}
console.log('✓ Recommendations mock fixture verified.');

// 10. Verify Gap Analysis mock invariants
assert.strictEqual(typeof mockGapAnalysis.readinessScore, 'number');
const summaryTotal =
  mockGapAnalysis.summary.critical +
  mockGapAnalysis.summary.moderate +
  mockGapAnalysis.summary.minor +
  mockGapAnalysis.summary.met +
  mockGapAnalysis.summary.strengths;
assert.strictEqual(
  summaryTotal,
  mockGapAnalysis.rows.length,
  'Summary counts must match rows.length'
);

for (const row of mockGapAnalysis.rows) {
  assert.ok(row.gap >= 0, `Gap cannot be negative: found ${row.gap} for ${row.canonicalName}`);
  assert.ok(['critical', 'moderate', 'minor', 'met', 'strengths'].includes(row.severity));
  assert.strictEqual(typeof row.priority, 'number');
  assert.ok(row.severityLabel.length > 0);

  // Check monotone severity boundaries (F-16)
  if (row.currentLevel > row.requiredLevel) {
    assert.strictEqual(row.severity, 'strengths');
  } else if (row.gap === 0) {
    assert.strictEqual(row.severity, 'met');
  } else if (row.priority >= 1.5) {
    assert.strictEqual(row.severity, 'critical');
  } else if (row.priority >= 0.75) {
    assert.strictEqual(row.severity, 'moderate');
  } else {
    assert.strictEqual(row.severity, 'minor');
  }
}
console.log('✓ Gap Analysis mock & monotone severity invariants verified.');

// 11. Verify Atomic Roadmap Path mock
const bundleUrlRegex = /^\/content\/v\d+\/units\/[a-z0-9-]+\.[a-f0-9]{8}\.json$/;
const validDisplayStates = ['learned', 'assumed', 'current', 'available', 'shaky', 'locked'];

assert.strictEqual(mockPath.pathVersion, 1);
assert.strictEqual(mockPath.careerName, 'Backend Development');
assert.ok(mockPath.totals.atomsTotal > 0);
assert.ok(mockPath.stages.length > 0);
for (const stage of mockPath.stages) {
  assert.ok(stage.units.length > 0);
  for (const unit of stage.units) {
    assert.ok(
      validDisplayStates.includes(unit.displayState),
      `Unit ${unit.slug} has invalid displayState: ${unit.displayState}`
    );
    assert.strictEqual(typeof unit.canTestOut, 'boolean');
    assert.ok(['available', 'locked', 'completed'].includes(unit.state));
    assert.ok(['locked', 'available', 'passed'].includes(unit.checkpointState));
  }
}
console.log('✓ Atomic Roadmap Path fixture verified.');

// 12. Verify Unit Detail mock
assert.strictEqual(mockUnitDetail.unitId, mockPath.stages[0].units[0].unitId);
assert.ok(mockUnitDetail.atoms.length > 0);
for (const atom of mockUnitDetail.atoms) {
  assert.ok(
    validDisplayStates.includes(atom.displayState),
    `Atom ${atom.slug} has invalid displayState: ${atom.displayState}`
  );
}
console.log('✓ Unit Detail 6-state displayState verified.');

// 13. Verify Game Summary mock & examPause invariants
assert.ok(mockGameSummary.totalXp >= 0);
assert.ok(mockGameSummary.currentStreak >= 0);
assert.strictEqual(mockGameSummary.hoursPerWeek, 5);
assert.strictEqual(mockGameSummary.dailyGoalMinutes, 43);
assert.strictEqual(typeof mockGameSummary.minutesCompletedThisWeek, 'number');
assert.strictEqual(mockGameSummary.examPause.maxPausesPerYear, 2);
assert.ok(
  mockGameSummary.examPause.pausesUsedThisYear <= mockGameSummary.examPause.maxPausesPerYear,
  'pausesUsedThisYear cannot exceed maxPausesPerYear'
);
console.log('✓ Gamification Summary & examPause bounds verified.');

// 14. Verify Spaced Repetition Reviews mock
assert.strictEqual(typeof mockReviewsDue.dueCount, 'number');
assert.ok(Array.isArray(mockReviewsDue.nextReviewBatch));
for (const review of mockReviewsDue.nextReviewBatch) {
  assert.ok(review.box >= 1 && review.box <= 5, 'Leitner queue boxes are 1 to 5');
}
console.log('✓ Spaced Repetition Reviews mock fixture verified.');

// 15. Verify Capstone Projects, Path Preferences, and Notifications mocks
assert.ok(Array.isArray(mockProjects) && mockProjects.length > 0);
assert.strictEqual(typeof mockProjects[0].projectId, 'number');
assert.ok(mockProjects[0].milestones.length > 0);
assert.ok(Array.isArray(mockPathPreferences.requirementGroupChoices));
assert.strictEqual(typeof mockNotifications.emailStreakReminders, 'boolean');
assert.strictEqual(typeof mockNotifications.emailWeeklyDigest, 'boolean');
console.log('✓ Capstone Projects, Path Preferences & Notifications verified.');

// 16. Verify In-memory Auth Token Management (Finding 3)
setAccessToken('test-in-memory-token-123');
assert.strictEqual(getAccessToken(), 'test-in-memory-token-123');
setAccessToken(null);
assert.strictEqual(getAccessToken(), null);
console.log('✓ In-memory access token storage and lifecycle verified.');

// 17. Verify Advisor Privacy Suppression & Discriminated Union (Findings 8 & 10)
const suppressedGap: CohortGapItem = {
  skillId: 101,
  skillName: 'Advanced Distributed Systems',
  suppressed: true,
  studentCount: null,
  meanLevel: null,
};
assert.strictEqual(suppressedGap.suppressed, true);
assert.strictEqual(suppressedGap.studentCount, null);
assert.strictEqual(suppressedGap.meanLevel, null);

const visibleGap: CohortGapItem = {
  skillId: 102,
  skillName: 'Relational Database Design',
  suppressed: false,
  studentCount: 18,
  meanLevel: 3.2,
};
assert.strictEqual(visibleGap.suppressed, false);
assert.strictEqual(visibleGap.studentCount, 18);
assert.strictEqual(visibleGap.meanLevel, 3.2);

const cohortGapResponse: CohortGapResponse = {
  academicYear: 3,
  careerId: 1,
  careerName: 'Backend Development',
  totalStudents: 42,
  gaps: [suppressedGap, visibleGap],
};
assert.strictEqual(cohortGapResponse.gaps.length, 2);

const cohortAtomsResponse: CohortAtomsResponse = {
  unitId: 'u1111111-0000-0000-0000-000000000001',
  academicYear: 3,
  totalAttempts: 150,
  atoms: [
    {
      atomId: 'a1',
      atomTitle: 'B-Trees',
      unitId: 'u1',
      unitTitle: 'Storage Engines',
      suppressed: false,
      failCount: 22,
      failureRate: 0.147,
    },
    {
      atomId: 'a2',
      atomTitle: 'Write-Ahead Log',
      unitId: 'u1',
      unitTitle: 'Storage Engines',
      suppressed: true,
      failCount: null,
      failureRate: null,
    },
  ],
};
assert.strictEqual(cohortAtomsResponse.atoms.length, 2);

const studentListResponse: StudentListResponse = {
  totalCount: 1,
  students: [
    {
      userId: 's-001',
      email: 'student@ci.suez.edu.eg',
      academicYear: 3,
      readinessScore: 78.5,
    },
  ],
};
assert.strictEqual(studentListResponse.students.length, 1);
console.log('✓ Advisor Privacy Suppression & response DTOs verified.');

// 18. Request-level Client & Mock Adapter Tests (Findings 1, 5, 6, 11, 14)

// 18a. Supported No-Content Routes (Finding 1 & 6)
const logoutResponse = await apiClient.post('/api/auth/logout');
assert.strictEqual(logoutResponse.status, 204, 'POST /api/auth/logout must return 204');
assert.strictEqual(logoutResponse.data, undefined, '204 response must not have body');

const examPauseDelResponse = await apiClient.delete('/api/game/exam-pause');
assert.strictEqual(examPauseDelResponse.status, 204, 'DELETE /api/game/exam-pause must return 204');
assert.strictEqual(examPauseDelResponse.data, undefined);

// 18b. Unsupported Routes Rejected in Mock Mode (Finding 1)
await assert.rejects(
  async () => {
    await apiClient.delete('/api/game/unsupported-endpoint');
  },
  (err: unknown) => {
    assert.ok(err instanceof ApiClientError);
    assert.strictEqual(err.status, 404);
    assert.strictEqual(err.code, 'MOCK_NOT_FOUND');
    return true;
  },
  'Unsupported DELETE route in mock mode must be rejected with 404 MOCK_NOT_FOUND'
);

await assert.rejects(
  async () => {
    await apiClient.get('/api/unsupported-get-route');
  },
  (err: unknown) => {
    assert.ok(err instanceof ApiClientError);
    assert.strictEqual(err.status, 404);
    assert.strictEqual(err.code, 'MOCK_NOT_FOUND');
    return true;
  },
  'Unsupported GET route in mock mode must be rejected with 404 MOCK_NOT_FOUND'
);

// Retired daily-goal endpoint must be rejected (Finding 3)
await assert.rejects(
  async () => {
    await apiClient.put('/api/game/daily-goal', { dailyGoalMinutes: 45 });
  },
  (err: unknown) => {
    assert.ok(err instanceof ApiClientError);
    assert.strictEqual(err.status, 404);
    assert.strictEqual(err.code, 'MOCK_NOT_FOUND');
    return true;
  },
  'Retired PUT /api/game/daily-goal must be rejected in mock mode'
);

// Mock mode control verification (Finding 1)
setUseMockData(false);
assert.strictEqual(isUseMockData(), false);
setUseMockData(true);
assert.strictEqual(isUseMockData(), true);

// 18c. Dedicated Registration Mock & 201 Created (Finding 7)
const registerResponse = await apiClient.post<RegisterResponse>('/api/auth/register', {
  email: 'newstudent@ci.suez.edu.eg',
  password: 'SecurePassword123!',
  academicYear: 1,
});
assert.strictEqual(registerResponse.status, 201, 'POST /api/auth/register must return 201 Created');
assert.strictEqual(registerResponse.data.userId, 'd3b07384-d113-404d-b0a8-b6159670eb82');

// 18d. Login Mock returning 200 OK without refreshToken (Finding 4 & 6)
const loginResponse = await apiClient.post<AuthResponse>('/api/auth/login', {
  email: 'student@ci.suez.edu.eg',
  password: 'SecurePassword123!',
});
assert.strictEqual(loginResponse.status, 200, 'POST /api/auth/login must return 200 OK');
assert.ok(loginResponse.data.accessToken);

// 18e. The path and unit can be browsed before the SQL lesson bundle is built.
const originalFetch = globalThis.fetch;
const unitDetailPath = `/api/path/units/${mockUnitDetail.unitId}`;
const lessonRequest = { kind: 'lesson', atomId: mockUnitDetail.atoms[0].atomId };
const publishedUrl = '/content/v1/units/sql-fundamentals.deadbeef.json';
globalThis.fetch = async (url) => {
  assert.strictEqual(url, '/content/v1/manifest.json');
  return Response.json({ 'sql-fundamentals': publishedUrl });
};
const pathResponse = await apiClient.get<PathResponse>('/api/path');
assert.strictEqual(pathResponse.data.stages[0].units[0].bundleUrl, publishedUrl);
for (const stage of pathResponse.data.stages) {
  for (const unit of stage.units) {
    assert.ok(typeof unit.bundleUrl === 'string', `Expected a bundle URL for ${unit.slug}`);
    assert.match(unit.bundleUrl, bundleUrlRegex);
  }
}
const detailResponse = await apiClient.get<PathUnitDetail>(unitDetailPath);
assert.strictEqual(detailResponse.data.bundleUrl, publishedUrl);
const lessonResponse = await apiClient.post<CreateLessonSessionResponse>('/api/lessons', lessonRequest);
assert.strictEqual(lessonResponse.status, 201, 'POST /api/lessons must return 201 Created');
assert.strictEqual(lessonResponse.data.bundleUrl, publishedUrl);
const unavailableManifests = [
  () => new Response(null, { status: 404 }),
  () => Promise.reject(new TypeError('Failed to fetch')),
  () => new Response('<html>SPA fallback</html>', { headers: { 'Content-Type': 'text/html' } }),
  () => new Response('{', { headers: { 'Content-Type': 'application/json' } }),
  () => Response.json({}),
  () => Response.json({ 'sql-fundamentals': 'https://example.org/lesson.json' }),
];
for (const manifestResponse of unavailableManifests) {
  globalThis.fetch = async () => manifestResponse();

  const pathWithoutBundle = await apiClient.get<PathResponse>('/api/path');
  const unitWithoutBundle = await apiClient.get<PathUnitDetail>(unitDetailPath);
  assert.strictEqual(pathWithoutBundle.status, 200);
  assert.strictEqual(unitWithoutBundle.status, 200);
  assert.strictEqual(pathWithoutBundle.data.stages[0].units[0].unitId, mockUnitDetail.unitId);
  assert.deepStrictEqual(unitWithoutBundle.data.atoms, mockUnitDetail.atoms);
  assert.ok(!Object.hasOwn(pathWithoutBundle.data.stages[0].units[0], 'bundleUrl'));
  assert.ok(!Object.hasOwn(unitWithoutBundle.data, 'bundleUrl'));

  await assert.rejects(apiClient.post('/api/lessons', lessonRequest), (error) =>
    error instanceof ApiClientError &&
    error.status === 503 &&
    error.code === 'CONTENT_UNAVAILABLE' &&
    error.message.includes('python tools/content-factory/cli.py build')
  );
}
for (const kind of ['checkpoint', 'test_out']) {
  await assert.rejects(apiClient.post('/api/lessons', { kind, unitId: mockUnitDetail.unitId }),
    (error) => error instanceof ApiClientError && error.code === 'MOCK_NOT_FOUND');
}
globalThis.fetch = originalFetch;
assert.strictEqual(lessonResponse.data.contentVersion, 1);

// 18f. Deprecated Legacy Route returns 410 Gone
await assert.rejects(
  async () => {
    await apiClient.get('/api/roadmap');
  },
  (err: unknown) => {
    assert.ok(err instanceof ApiClientError);
    assert.strictEqual(err.status, 410);
    assert.strictEqual(err.code, 'ENDPOINT_DEPRECATED');
    return true;
  },
  'GET /api/roadmap must reject with 410 ENDPOINT_DEPRECATED'
);

// 18g. Convenience Helper api.get
const metaViaHelper = await api.get<SystemMetaResponse>('/api/meta');
assert.strictEqual(metaViaHelper.contractVersion, '2.1.0');

// 18h. ProblemDetails Error Parsing Fallback when code is missing (Finding 5)
try {
  // @ts-expect-error accessing response interceptor handler for unit test verification
  const responseErrorHandler = apiClient.interceptors.response.handlers[0]?.rejected;
  if (responseErrorHandler) {
    await responseErrorHandler({
      response: {
        status: 502,
        data: {
          type: 'https://masar.app/errors/bad-gateway',
          title: 'Bad Gateway',
          status: 502,
          detail: 'Reverse proxy upstream error',
        },
      },
      message: 'Request failed with status code 502',
    });
  }
  assert.fail('Should have thrown ApiClientError for 502');
} catch (err: unknown) {
  assert.ok(err instanceof ApiClientError);
  assert.strictEqual(err.status, 502);
  assert.strictEqual(err.code, 'HTTP_502', 'Missing custom code must fall back to HTTP_<status>');
  assert.strictEqual(err.message, 'Reverse proxy upstream error');
}

console.log('✓ Request-level API client, status codes, and mock adapter handling verified.');

const searchedSkills = await api.get<PagedResult<SkillDto>>(
  '/api/skills?search=React&page=1&pageSize=100'
);
assert.ok(searchedSkills.items.some((skill) => skill.canonicalName === 'React'));
assert.strictEqual(searchedSkills.page, 1);
assert.strictEqual(searchedSkills.pageSize, 100);
assert.strictEqual(searchedSkills.hasNextPage, false);

const accountDeleteResponse = await apiClient.delete('/api/auth/account', {
  data: { password: 'SecurePassword123!' },
});
assert.strictEqual(accountDeleteResponse.status, 202);

const assessmentAttempt = await api.post<AssessmentAttempt>('/api/assessments');
assert.strictEqual(assessmentAttempt.status, 'in_progress');
assert.strictEqual(assessmentAttempt.questions.length, 22);
assert.strictEqual(assessmentAttempt.answers.length, 0);

const savedAssessmentAnswers = await api.put<SaveAssessmentAnswersResult>(
  `/api/assessments/${assessmentAttempt.attemptId}/answers`,
  {
    answers: [
      { questionId: assessmentAttempt.questions[0].id, value: 4 },
      { questionId: assessmentAttempt.questions[1].id, value: 3 },
    ],
  }
);
assert.strictEqual(savedAssessmentAnswers.answeredCount, 2);
assert.strictEqual(savedAssessmentAnswers.questionCount, 22);
assert.strictEqual(savedAssessmentAnswers.answers.length, 2);

console.log('✓ Full-catalogue search and account deletion contract mocks verified.');

// Auth helpers, mock routes, and single-flight 401 refresh lifecycle
assert.strictEqual(isAuthEndpoint('/api/auth/login'), true);
assert.strictEqual(isAuthEndpoint('/api/auth/refresh'), true);
assert.strictEqual(isAuthEndpoint('https://api.masar.megahed.tech/api/auth/logout'), true);
assert.strictEqual(isAuthEndpoint('/API/AUTH/LOGIN'), true);
assert.strictEqual(isAuthEndpoint('/api/auth/password'), false);
assert.strictEqual(isAuthEndpoint('/api/profile'), false);
assert.strictEqual(isAuthEndpoint('/api/authors'), false);
assert.strictEqual(apiClient.defaults.withCredentials, true);
assert.ok((apiClient.defaults.timeout ?? 0) >= 30000, 'apiClient timeout must cover ~30s cold starts');

const fieldErr = new ApiClientError(
  400,
  'VALIDATION_FAILED',
  'Invalid input',
  [
    { field: 'Email', message: 'Invalid email.' },
    { field: 'Password', message: 'Too short.' },
  ],
  'corr-123'
);
assert.deepStrictEqual(getFieldErrors(fieldErr), {
  email: 'Invalid email.',
  password: 'Too short.',
});
assert.strictEqual(getCorrelationId(fieldErr), 'corr-123');
assert.strictEqual(getSafeReturnPath('/profile?tab=skills'), '/profile?tab=skills');
assert.strictEqual(getSafeReturnPath({ pathname: '/profile', search: '?x=1' }), '/profile?x=1');
assert.strictEqual(getSafeReturnPath('https://evil.example/phish'), '/path');
assert.strictEqual(getSafeReturnPath('//evil.example/phish'), '/path');
assert.strictEqual(getSafeReturnPath('/'), '/path');
assert.strictEqual(getSafeReturnPath('/?ref=landing'), '/path');
assert.strictEqual(getSafeReturnPath('/login'), '/path');
assert.ok(validateNewPassword('a'.repeat(7)), '7-char password must fail');
assert.strictEqual(validateNewPassword('a'.repeat(72)), null, '72 ASCII bytes must pass');
assert.ok(validateNewPassword('a'.repeat(73)), '73 ASCII bytes must fail');
assert.strictEqual(validateNewPassword('م'.repeat(36)), null, '36 Arabic chars (72 UTF-8 bytes) must pass');
assert.ok(validateNewPassword('م'.repeat(37)), '37 Arabic chars (74 UTF-8 bytes) must fail');
assert.strictEqual(getSafeReturnPath('/register'), '/path');
assert.strictEqual(getSafeReturnPath('/login/'), '/path');
assert.strictEqual(getSafeReturnPath('/LOGIN'), '/path');
assert.strictEqual(getSafeReturnPath('/register/'), '/path');
assert.strictEqual(getSafeReturnPath('/REGISTER?x=1'), '/path');
assert.strictEqual(getSafeReturnPath('/\t/evil.example'), '/path');
assert.strictEqual(getSafeReturnPath('/\n/evil.example'), '/path');
assert.strictEqual(getSafeReturnPath('/\r/evil.example'), '/path');
assert.strictEqual(getSafeReturnPath('/\u0000/evil.example'), '/path');
assert.strictEqual(getSafeReturnPath('/profile?tab=skills#top'), '/profile?tab=skills#top');

const mixedValidationErr = new ApiClientError(400, 'VALIDATION_FAILED', 'One or more fields are invalid.', [
  { field: 'Email', message: 'Invalid email.' },
  { field: '$.academicYear', message: 'Invalid JSON value.' },
  { field: 'request', message: 'Body is required.' },
]);
assert.deepStrictEqual(splitFieldErrors(mixedValidationErr, ['email', 'password', 'academicyear']), {
  fieldErrors: { email: 'Invalid email.' },
  unmatchedMessages: ['Invalid JSON value.', 'Body is required.'],
});

const resendRes = await apiClient.post('/api/auth/resend-verification', { email: 'a@suez.edu.eg' });
assert.strictEqual(resendRes.status, 202);
const forgotRes = await apiClient.post('/api/auth/forgot-password', { email: 'a@suez.edu.eg' });
assert.strictEqual(forgotRes.status, 202);
const verifyRes = await apiClient.post('/api/auth/verify-email', { token: 'tok' });
assert.strictEqual(verifyRes.status, 204);
const resetRes = await apiClient.post('/api/auth/reset-password', { token: 'tok', newPassword: 'newpassword123' });
assert.strictEqual(resetRes.status, 204);

// Single-flight 401 refresh: 2 concurrent 401s must call /api/auth/refresh only once and retry
const savedAdapter = apiClient.defaults.adapter;
setUseMockData(false);
let refreshCalls = 0;
let profileCalls = 0;
let authFailedCount = 0;
setAuthFailureHandler(() => { authFailedCount += 1; });
try {
  setAccessToken('expired-token');
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/refresh') {
      refreshCalls += 1;
      assert.strictEqual(config.headers?.['X-Masar-Client'], 'web');
      await new Promise((r) => setTimeout(r, 10));
      return {
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
        data: { accessToken: 'fresh-token', expiresIn: 900, role: 'student' },
      };
    }
    if (config.url === '/api/profile' || config.url === '/api/profile/skills') {
      profileCalls += 1;
      const authHeader =
        typeof config.headers?.get === 'function'
          ? config.headers.get('Authorization')
          : config.headers?.Authorization;
      if (authHeader !== 'Bearer fresh-token') {
        throw Object.assign(new Error('Request failed with status code 401'), {
          config,
          response: { status: 401, data: {}, headers: {}, config },
        });
      }
      return { status: 200, statusText: 'OK', headers: {}, config, data: { ok: true } };
    }
    throw Object.assign(new Error('Request failed with status code 401'), {
      config,
      response: { status: 401, data: { code: 'UNAUTHENTICATED', detail: 'Bad creds.' }, headers: {}, config },
    });
  };

  const [r1, r2] = await Promise.all([
    api.get<{ ok: boolean }>('/api/profile'),
    api.get<{ ok: boolean }>('/api/profile/skills'),
  ]);
  assert.strictEqual(r1.ok, true);
  assert.strictEqual(r2.ok, true);
  assert.strictEqual(refreshCalls, 1, 'Concurrent 401s must share one refresh request');
  assert.strictEqual(profileCalls, 4, 'Both requests must retry once after refresh');
  assert.strictEqual(getAccessToken(), 'fresh-token');

  // 401 on /api/auth/* must NOT trigger refresh
  await assert.rejects(
    () => api.post('/api/auth/login', { email: 'a@suez.edu.eg', password: 'wrong' }),
    (err: unknown) => err instanceof ApiClientError && err.status === 401
  );
  assert.strictEqual(refreshCalls, 1, '401 on /api/auth/login must not trigger refresh');

  // Transient 503 during refresh must NOT clear the active token or trigger auth failure
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/refresh') {
      refreshCalls += 1;
      throw Object.assign(new Error('Request failed with status code 503'), {
        config,
        response: { status: 503, data: { code: 'DEPENDENCY_UNAVAILABLE', detail: 'Waking up.' }, headers: {}, config },
      });
    }
    throw Object.assign(new Error('Request failed with status code 401'), {
      config,
      response: { status: 401, data: {}, headers: {}, config },
    });
  };
  await assert.rejects(
    () => api.get('/api/profile'),
    (err: unknown) => err instanceof ApiClientError && err.status === 503
  );
  assert.strictEqual(refreshCalls, 2, 'Transient refresh error must attempt refresh once');
  assert.strictEqual(getAccessToken(), 'fresh-token', 'Transient 503 must not clear access token');
  assert.strictEqual(authFailedCount, 0, 'Transient 503 must not invoke auth failure handler');

  // Double-401 on retried request must NOT loop refresh calls
  let double401ProfileCalls = 0;
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/refresh') {
      refreshCalls += 1;
      return {
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
        data: { accessToken: 'still-bad-token', expiresIn: 900, role: 'student' },
      };
    }
    double401ProfileCalls += 1;
    throw Object.assign(new Error('Request failed with status code 401'), {
      config,
      response: { status: 401, data: {}, headers: {}, config },
    });
  };
  await assert.rejects(
    () => api.get('/api/profile'),
    (err: unknown) => err instanceof ApiClientError && err.status === 401
  );
  assert.strictEqual(refreshCalls, 3, 'Double 401 must only refresh once');
  assert.strictEqual(double401ProfileCalls, 2, 'Double 401 must retry the original request only once');

  // Refresh 401 failure clears token and triggers auth failure callback
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/refresh') {
      refreshCalls += 1;
    }
    throw Object.assign(new Error('Request failed with status code 401'), {
      config,
      response: { status: 401, data: {}, headers: {}, config },
    });
  };
  await assert.rejects(
    () => api.get('/api/profile'),
    (err: unknown) => err instanceof ApiClientError && err.status === 401
  );
  assert.strictEqual(refreshCalls, 4, 'Failed refresh must increment refreshCalls once');
  assert.strictEqual(getAccessToken(), null);
  assert.strictEqual(authFailedCount, 1);

  // 403 CSRF error on refresh must NOT clear the active token or trigger auth failure
  setAccessToken('active-token-403');
  authFailedCount = 0;
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/refresh') {
      refreshCalls += 1;
      throw Object.assign(new Error('Request failed with status code 403'), {
        config,
        response: {
          status: 403,
          data: { code: 'CSRF_VALIDATION_FAILED', detail: 'Origin rejected.' },
          headers: {},
          config,
        },
      });
    }
    throw Object.assign(new Error('Request failed with status code 401'), {
      config,
      response: { status: 401, data: {}, headers: {}, config },
    });
  };
  await assert.rejects(
    () => api.get('/api/profile'),
    (err: unknown) => err instanceof ApiClientError && err.status === 403 && err.code === 'CSRF_VALIDATION_FAILED'
  );
  assert.strictEqual(getAccessToken(), 'active-token-403', '403 on refresh must not clear active token');
  assert.strictEqual(authFailedCount, 0, '403 on refresh must not trigger auth failure handler');

  // Session epoch: stale refresh resolving 200 after invalidation must NOT restore token
  let resolveStaleRefresh!: (value: {
    status: number;
    statusText: string;
    headers: Record<string, string>;
    config: typeof apiClient.defaults;
    data: AuthResponse;
  }) => void;
  let staleRefreshStarted!: () => void;
  const staleRefreshReady = new Promise<void>((resolve) => {
    staleRefreshStarted = resolve;
  });
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/refresh') {
      refreshCalls += 1;
      staleRefreshStarted();
      return new Promise((resolve) => {
        resolveStaleRefresh = resolve as unknown as typeof resolveStaleRefresh;
      });
    }
    throw Object.assign(new Error('Request failed with status code 401'), {
      config,
      response: { status: 401, data: {}, headers: {}, config },
    });
  };
  const staleRefreshPromise = refreshAccessToken();
  await staleRefreshReady;
  invalidateSession();
  setAccessToken(null);
  resolveStaleRefresh({
    status: 200,
    statusText: 'OK',
    headers: {},
    config: apiClient.defaults,
    data: { accessToken: 'zombie-token', expiresIn: 900, role: 'student' },
  });
  await assert.rejects(
    () => staleRefreshPromise,
    (err: unknown) => err instanceof ApiClientError && err.status === 401
  );
  assert.strictEqual(getAccessToken(), null, 'Stale refresh must not resurrect cleared token');

  // Session epoch: stale refresh failing 401 after new session must NOT wipe new session
  let rejectStaleRefresh!: (reason: unknown) => void;
  let staleFailureStarted!: () => void;
  const staleFailureReady = new Promise<void>((resolve) => {
    staleFailureStarted = resolve;
  });
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/refresh') {
      staleFailureStarted();
      return new Promise((_, reject) => {
        rejectStaleRefresh = reject;
      });
    }
    throw Object.assign(new Error('Request failed with status code 401'), {
      config,
      response: { status: 401, data: {}, headers: {}, config },
    });
  };
  const staleFailurePromise = refreshAccessToken();
  await staleFailureReady;
  invalidateSession();
  setAccessToken('new-user-token');
  authFailedCount = 0;
  rejectStaleRefresh({
    config: { url: '/api/auth/refresh' },
    response: { status: 401, data: {}, headers: {}, config: { url: '/api/auth/refresh' } },
  });
  await assert.rejects(
    () => staleFailurePromise,
    (err: unknown) => err instanceof ApiClientError && err.status === 401
  );
  assert.strictEqual(getAccessToken(), 'new-user-token', 'Stale 401 must not wipe new session token');
  assert.strictEqual(authFailedCount, 0, 'Stale 401 must not invoke auth failure handler');

  // Session epoch: in-flight request started before invalidation must NOT trigger refresh on 401
  let refreshAfterSwitch = 0;
  let releaseOldRequest!: () => void;
  let oldRequestStarted!: () => void;
  const oldRequestReady = new Promise<void>((resolve) => {
    oldRequestStarted = resolve;
  });
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/refresh') {
      refreshAfterSwitch += 1;
      return {
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
        data: { accessToken: 'unexpected', expiresIn: 900, role: 'student' },
      };
    }
    oldRequestStarted();
    await new Promise<void>((resolve) => {
      releaseOldRequest = resolve;
    });
    throw Object.assign(new Error('Request failed with status code 401'), {
      config,
      response: { status: 401, data: {}, headers: {}, config },
    });
  };
  const oldRequestPromise = api.get('/api/profile');
  await oldRequestReady;
  invalidateSession();
  setAccessToken('second-user-token');
  releaseOldRequest();
  await assert.rejects(
    () => oldRequestPromise,
    (err: unknown) => err instanceof ApiClientError && err.status === 401
  );
  assert.strictEqual(refreshAfterSwitch, 0, '401 from prior session must not trigger refresh');
  assert.strictEqual(getAccessToken(), 'second-user-token');

  // useAuthStore: logout deduplicates concurrent POST /api/auth/logout and disables return path
  let logoutCalls = 0;
  let releaseLogout!: () => void;
  let logoutStarted!: () => void;
  const logoutReady = new Promise<void>((resolve) => {
    logoutStarted = resolve;
  });
  useAuthStore.getState().setSession({ accessToken: 'session-token', expiresIn: 900, role: 'Student' });
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/logout') {
      logoutCalls += 1;
      assert.strictEqual(config.timeout, 5000, 'Logout request must use bounded 5s timeout');
      logoutStarted();
      await new Promise<void>((resolve) => {
        releaseLogout = resolve;
      });
      return { status: 204, statusText: 'No Content', headers: {}, config, data: undefined };
    }
    throw new Error(`Unexpected request: ${config.url}`);
  };
  const logout1 = useAuthStore.getState().logout();
  const logout2 = useAuthStore.getState().logout();
  assert.strictEqual(useAuthStore.getState().isLoggingOut, true);
  await logoutReady;
  releaseLogout();
  await Promise.all([logout1, logout2]);
  assert.strictEqual(logoutCalls, 1, 'Concurrent logout calls must share one request');
  assert.strictEqual(useAuthStore.getState().status, 'unauthenticated');
  assert.strictEqual(useAuthStore.getState().isLoggingOut, false);
  assert.strictEqual(useAuthStore.getState().preserveReturnPath, false);
  assert.strictEqual(getAccessToken(), null);

  // useAuthStore: setSession during slow logout must survive settlement and allow a fresh logout
  let raceLogoutCalls = 0;
  let releaseFirstRaceLogout!: () => void;
  let firstRaceLogoutStarted!: () => void;
  const firstRaceLogoutReady = new Promise<void>((resolve) => {
    firstRaceLogoutStarted = resolve;
  });
  useAuthStore.getState().setSession({ accessToken: 'old-session', expiresIn: 900, role: 'Student' });
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/logout') {
      raceLogoutCalls += 1;
      if (raceLogoutCalls === 1) {
        firstRaceLogoutStarted();
        await new Promise<void>((resolve) => {
          releaseFirstRaceLogout = resolve;
        });
      }
      return { status: 204, statusText: 'No Content', headers: {}, config, data: undefined };
    }
    throw new Error(`Unexpected request: ${config.url}`);
  };
  const staleLogout = useAuthStore.getState().logout();
  assert.strictEqual(getAccessToken(), null, 'Access token must clear as soon as logout starts');
  await firstRaceLogoutReady;
  useAuthStore.getState().setSession({ accessToken: 'relogin-session', expiresIn: 900, role: 'Student' });
  releaseFirstRaceLogout();
  await staleLogout;
  assert.strictEqual(useAuthStore.getState().status, 'authenticated');
  assert.strictEqual(getAccessToken(), 'relogin-session', 'Settled old logout must not wipe new session');
  await useAuthStore.getState().logout();
  assert.strictEqual(raceLogoutCalls, 2, 'Logout after re-login must send a fresh POST /api/auth/logout');

  // useAuthStore: bootstrap treats 403 CSRF error as error state, not unauthenticated
  useAuthStore.setState({ status: 'checking', role: null, bootstrapError: null, bootstrapCorrelationId: null });
  apiClient.defaults.adapter = async (config) => {
    if (config.url === '/api/auth/refresh') {
      throw Object.assign(new Error('Request failed with status code 403'), {
        config,
        response: {
          status: 403,
          data: { code: 'CSRF_VALIDATION_FAILED', detail: 'Origin rejected.', correlationId: 'corr-csrf' },
          headers: {},
          config,
        },
      });
    }
    throw new Error(`Unexpected request: ${config.url}`);
  };
  await useAuthStore.getState().bootstrap();
  assert.strictEqual(useAuthStore.getState().status, 'error');
  assert.strictEqual(useAuthStore.getState().bootstrapCorrelationId, 'corr-csrf');
} finally {
  apiClient.defaults.adapter = savedAdapter;
  setAccessToken(null);
  setAuthFailureHandler(() => {
    useAuthStore.getState().clearSession({ preserveReturnPath: true });
  });
  setUseMockData(true);
}

console.log('✓ Auth helpers, mock routes, and single-flight 401 refresh lifecycle verified.');

console.log('--- All Contract & Mock Fixture Assertions Passed! ---');
