import axios, { type AxiosError, type AxiosResponse, type InternalAxiosRequestConfig } from 'axios';
import type { ApiErrorDetail, ApiErrorEnvelope, AuthResponse, ProblemDetails } from '../types/api.ts';
import { mocks } from '../mocks/index.ts';
import { clearLegacyAuthStorage, isAuthEndpoint } from './auth.ts';

/**
 * Standard RFC 9457 / ProblemDetails-compliant API error thrown by Masar client.
 * Matches envelope specified in docs/07-api-contract.md §2.
 */
export class ApiClientError extends Error {
  public readonly code: string;
  public readonly status: number;
  public readonly details?: Array<{ field?: string; message: string }>;
  public readonly correlationId?: string;
  public readonly problemDetails?: ProblemDetails;
  public readonly envelope?: ApiErrorEnvelope;

  constructor(
    status: number,
    code: string,
    message: string,
    details?: Array<{ field?: string; message: string }>,
    correlationId?: string,
    problemDetails?: ProblemDetails,
    envelope?: ApiErrorEnvelope
  ) {
    super(message);
    this.name = 'ApiClientError';
    this.status = status;
    this.code = code;
    this.details = details;
    this.correlationId = correlationId;
    this.problemDetails = problemDetails;
    this.envelope = envelope;
  }
}

const rawBaseURL =
  (typeof import.meta !== 'undefined' && import.meta.env?.VITE_API_URL) || 'http://localhost:5080';

const baseURL =
  rawBaseURL.startsWith('http://') || rawBaseURL.startsWith('https://')
    ? rawBaseURL
    : `https://${rawBaseURL}`;

// In-memory access token storage (ADR-0010 & v2.1.0 Contract §3 - prevents XSS token theft)
let inMemoryAccessToken: string | null = null;

export function setAccessToken(token: string | null): void {
  inMemoryAccessToken = token;
}

export function getAccessToken(): string | null {
  return inMemoryAccessToken;
}

type RetryableRequestConfig = InternalAxiosRequestConfig & {
  _retried?: boolean;
  _sessionEpoch?: number;
};

let refreshInFlight: Promise<AuthResponse> | null = null;
let authFailureHandler: (() => void) | null = null;
let sessionEpoch = 0;

export function getSessionEpoch(): number {
  return sessionEpoch;
}

export function invalidateSession(): number {
  sessionEpoch += 1;
  refreshInFlight = null;
  return sessionEpoch;
}

export function setAuthFailureHandler(handler: (() => void) | null): void {
  authFailureHandler = handler;
}

export async function refreshAccessToken(): Promise<AuthResponse> {
  if (refreshInFlight) return refreshInFlight;

  const epochAtStart = sessionEpoch;
  const promise = apiClient
    .post<AuthResponse>('/api/auth/refresh', undefined, { _retried: true } as RetryableRequestConfig)
    .then((res) => {
      if (epochAtStart !== sessionEpoch) {
        throw new ApiClientError(401, 'UNAUTHENTICATED', 'Session changed during refresh.');
      }
      setAccessToken(res.data.accessToken);
      return res.data;
    })
    .catch((err) => {
      // Only 401 means invalid/expired refresh cookie; 403 on /api/auth/refresh is CSRF/origin misconfiguration.
      if (epochAtStart === sessionEpoch) {
        const status = err instanceof ApiClientError ? err.status : err?.response?.status;
        if (status === 401) {
          setAccessToken(null);
          clearLegacyAuthStorage();
          authFailureHandler?.();
        }
      }
      throw err;
    })
    .finally(() => {
      if (refreshInFlight === promise) {
        refreshInFlight = null;
      }
    });

  refreshInFlight = promise;
  return promise;
}

// Mock mode toggle:
// In production builds, mocks are disabled by default to prevent serving fixture data.
// In development or test environments, mocks default to enabled unless explicitly disabled.
const globalProcess = (
  globalThis as { process?: { env?: Record<string, string | undefined> } }
).process;

const isProduction =
  (typeof import.meta !== 'undefined' && Boolean(import.meta.env?.PROD)) ||
  globalProcess?.env?.NODE_ENV === 'production';

const rawMockFlag =
  typeof import.meta !== 'undefined' && import.meta.env?.VITE_USE_MOCK_DATA !== undefined
    ? import.meta.env.VITE_USE_MOCK_DATA === 'true'
    : globalProcess?.env?.VITE_USE_MOCK_DATA !== undefined
      ? globalProcess.env.VITE_USE_MOCK_DATA === 'true'
      : undefined;

let mockDataEnabled = rawMockFlag ?? !isProduction;

export function setUseMockData(enable: boolean): void {
  mockDataEnabled = enable;
}

export function isUseMockData(): boolean {
  return mockDataEnabled;
}

export const apiClient = axios.create({
  baseURL,
  withCredentials: true,
  headers: {
    'Content-Type': 'application/json',
    'X-Masar-Client': 'web',
  },
  // Exceeds free-tier Azure Container Apps cold-start wake-up (~30s, ADR-0005).
  timeout: 40000,
});

// =============================================================================
// Mock Adapter for Local Offline / Preview Development
// =============================================================================

export interface MockResolution {
  status: number;
  data?: unknown;
}

async function findPilotBundleUrl(): Promise<string | undefined> {
  const version = mocks.meta.contentVersion;
  const slug = mocks.unitDetail.slug;
  const root = `/content/v${version}`;
  let manifest: unknown;
  try {
    const response = await fetch(`${root}/manifest.json`, { cache: 'no-cache' });
    if (!response.ok || !response.headers.get('content-type')?.includes('application/json')) {
      return undefined;
    }
    manifest = await response.json();
  } catch {
    return undefined;
  }

  const url = manifest && typeof manifest === 'object' && Object.hasOwn(manifest, slug)
    ? (manifest as Record<string, unknown>)[slug]
    : undefined;
  const prefix = `${root}/units/${slug}.`;
  if (typeof url !== 'string' || !url.startsWith(prefix) || !/^[a-f0-9]{8}\.json$/.test(url.slice(prefix.length))) {
    return undefined;
  }
  return url;
}

async function resolveMockResponse(config: InternalAxiosRequestConfig): Promise<MockResolution | undefined> {
  const url = config.url || '';
  const method = (config.method || 'get').toLowerCase();
  const pathname = new URL(url, 'http://localhost').pathname;

  // Deprecated legacy roadmap routes strictly return 410 Gone per contract §8
  if (pathname === '/api/roadmap' || pathname.startsWith('/api/roadmap/')) {
    throw new ApiClientError(
      410,
      'ENDPOINT_DEPRECATED',
      'Legacy roadmap endpoint deprecated in v2.1.0; use /api/path.'
    );
  }

  if (method === 'get') {
    if (pathname === '/api/meta') return { status: 200, data: mocks.meta };
    if (pathname === '/api/health') {
      return { status: 200, data: { status: 'ok', timestamp: new Date().toISOString() } };
    }
    if (pathname === '/api/ready') {
      return {
        status: 200,
        data: { status: 'ready', database: 'ok', aiService: 'ok', contentHost: 'ok' },
      };
    }
    if (pathname === '/api/profile/completeness') return { status: 200, data: mocks.completeness };
    if (pathname === '/api/profile/skills') return { status: 200, data: mocks.skills };
    if (pathname === '/api/profile/projects') return { status: 200, data: mocks.projects };
    if (pathname === '/api/profile/notifications') return { status: 200, data: mocks.notifications };
    if (pathname === '/api/profile/consent') return { status: 200, data: mocks.consent };
    if (pathname === '/api/profile') return { status: 200, data: mocks.profile };
    if (pathname === '/api/skills') {
      const requestUrl = new URL(url, 'http://localhost');
      const search = requestUrl.searchParams.get('search')?.trim().toLocaleLowerCase() ?? '';
      const page = Math.max(1, Number(requestUrl.searchParams.get('page') ?? 1) || 1);
      const requestedPageSize = Number(requestUrl.searchParams.get('pageSize') ?? 20) || 20;
      const pageSize = Math.min(100, Math.max(1, requestedPageSize));
      const items = search
        ? mocks.catalogue.items.filter((skill) =>
            skill.canonicalName.toLocaleLowerCase().includes(search)
            || skill.aliases.some((alias) => alias.toLocaleLowerCase().includes(search))
          )
        : mocks.catalogue.items;
      const start = (page - 1) * pageSize;
      const pagedItems = items.slice(start, start + pageSize);
      return {
        status: 200,
        data: {
          items: pagedItems,
          page,
          pageSize,
          totalCount: items.length,
          hasNextPage: start + pagedItems.length < items.length,
        },
      };
    }
    if (pathname === '/api/careers') return { status: 200, data: mocks.careers };
    if (pathname === '/api/recommendations') return { status: 200, data: mocks.recommendations };
    if (pathname === '/api/gap-analysis') return { status: 200, data: mocks.gapAnalysis };
    if (pathname === '/api/path/preferences') return { status: 200, data: mocks.pathPreferences };
    if (pathname === '/api/path') {
      const path = structuredClone(mocks.path);
      const pilot = path.stages.flatMap((stage) => stage.units)
        .find((unit) => unit.slug === mocks.unitDetail.slug);
      if (pilot) {
        const bundleUrl = await findPilotBundleUrl();
        if (bundleUrl) pilot.bundleUrl = bundleUrl;
      }
      return { status: 200, data: path };
    }
    if (pathname === '/api/game/summary') return { status: 200, data: mocks.gameSummary };
    if (pathname === '/api/reviews/due') return { status: 200, data: mocks.reviewsDue };
    if (pathname === `/api/path/units/${mocks.unitDetail.unitId}`) {
      const bundleUrl = await findPilotBundleUrl();
      return { status: 200, data: bundleUrl ? { ...mocks.unitDetail, bundleUrl } : mocks.unitDetail };
    }
  }

  if (method === 'post') {
    if (pathname === '/api/assessments') {
      return {
        status: 200,
        data: {
          attemptId: '11111111-1111-1111-1111-111111111111',
          status: 'in_progress',
          startedAt: '2026-12-20T10:00:00Z',
          questions: mocks.meta.contentVersion > 0
            ? Array.from({ length: 22 }, (_, index) => ({
                id: index + 1,
                code: `assessment-q-${index + 1}`,
                category: ['interest', 'work_style', 'problem_type', 'career_intent'][index % 4],
                prompt: `Assessment question ${index + 1}`,
                minLabel: 'Strongly disagree',
                maxLabel: 'Strongly agree',
                sequence: index + 1,
              }))
            : [],
          answers: [],
        },
      };
    }
    if (pathname === '/api/auth/login') {
      return { status: 200, data: mocks.auth };
    }
    if (pathname === '/api/auth/register') {
      return { status: 201, data: mocks.register };
    }
    if (pathname === '/api/auth/refresh') {
      return { status: 200, data: mocks.auth };
    }
    if (pathname === '/api/auth/logout') {
      return { status: 204 };
    }
    if (pathname === '/api/auth/verify-email' || pathname === '/api/auth/reset-password') {
      return { status: 204 };
    }
    if (pathname === '/api/auth/resend-verification' || pathname === '/api/auth/forgot-password') {
      return { status: 202 };
    }
    if (pathname.startsWith('/api/assessments/') && pathname.endsWith('/submit')) {
      return { status: 200, data: mocks.recommendations };
    }
    if (pathname === '/api/lessons') {
      const request = typeof config.data === 'string' ? JSON.parse(config.data) : config.data;
      if (!['lesson', 'replay', 'review'].includes(request?.kind)) return undefined;
      if (!mocks.unitDetail.atoms.some((atom) => atom.atomId === request.atomId)) return undefined;
      const bundleUrl = await findPilotBundleUrl();
      if (!bundleUrl) {
        throw new ApiClientError(
          503,
          'CONTENT_UNAVAILABLE',
          'The SQL lesson bundle is unavailable. Run python tools/content-factory/cli.py build from the repository root.'
        );
      }
      return {
        status: 201,
        data: {
          sessionId: 's-mock-session-001',
          kind: request.kind,
          contentVersion: mocks.meta.contentVersion,
          bundleUrl,
          expiresAt: '2026-11-20T00:00:00Z',
        },
      };
    }
    if (pathname.startsWith('/api/lessons/') && pathname.endsWith('/complete')) {
      return {
        status: 200,
        data: {
          sessionId: 's-mock-session-001',
          passed: true,
          accuracy: 1.0,
          xp: { base: 15, bonus: 5, totalAwarded: 20, replayDailyCapReached: false },
          persistedState: 'learned',
          streak: { current: 7, longest: 14, extendedToday: true, freezesAvailable: 2 },
          readiness: { before: 65.0, after: 66.5, delta: 1.5 },
          newlyUnlockedAtoms: [],
          achievements: [],
          feedback: [],
          telemetryFlags: [],
        },
      };
    }
    if (pathname.startsWith('/api/projects/') && pathname.endsWith('/start')) {
      return { status: 201, data: mocks.projects[0] };
    }
    if (pathname === '/api/content-reports') {
      return {
        status: 201,
        data: { reportId: 'cr-mock-001', status: 'pending', createdAt: new Date().toISOString() },
      };
    }
  }

  if (method === 'put') {
    if (/^\/api\/assessments\/[^/]+\/answers$/.test(pathname)) {
      const body = typeof config.data === 'string' ? JSON.parse(config.data) : config.data;
      const answers = Array.isArray(body?.answers)
        ? body.answers.filter((answer: { questionId?: unknown; value?: unknown }) =>
            typeof answer.questionId === 'number'
            && typeof answer.value === 'number'
            && answer.value >= 1
            && answer.value <= 5
          )
        : [];
      return {
        status: 200,
        data: {
          attemptId: pathname.split('/')[3],
          answeredCount: answers.length,
          questionCount: 22,
          answers,
        },
      };
    }
    if (pathname === '/api/profile/skills') {
      const body = typeof config.data === 'string' ? JSON.parse(config.data) : config.data;
      const claims = Array.isArray(body) ? body : [];
      const byId = new Map(mocks.skills.map((claim) => [claim.skillId, claim]));
      const skills = claims.map((claim: { skillId: number; selfLevel: number; evidenceUrl?: string | null }) => {
        const existing = byId.get(claim.skillId);
        return {
          ...(existing ?? {
            skillId: claim.skillId,
            skillName: mocks.catalogue.items.find((skill) => skill.id === claim.skillId)?.canonicalName ?? `Skill ${claim.skillId}`,
            category: 'practice',
            calibratedLevel: null,
            source: 'self',
            evidenceVerified: false,
            updatedAt: new Date().toISOString(),
          }),
          selfLevel: claim.selfLevel,
          evidenceUrl: claim.evidenceUrl ?? existing?.evidenceUrl ?? null,
        };
      });
      return { status: 200, data: { updated: skills.length, skills } };
    }
    if (pathname === '/api/profile/notifications') {
      const body = typeof config.data === 'string' ? JSON.parse(config.data) : config.data;
      return { status: 200, data: body || mocks.notifications };
    }
    if (pathname === '/api/profile/consent') {
      const body = typeof config.data === 'string' ? JSON.parse(config.data) : config.data;
      return { status: 200, data: body || mocks.consent };
    }
    if (pathname === '/api/path/preferences') {
      const body = typeof config.data === 'string' ? JSON.parse(config.data) : config.data;
      return { status: 200, data: body || mocks.pathPreferences };
    }
    if (pathname === '/api/profile') {
      const body = typeof config.data === 'string' ? JSON.parse(config.data) : config.data;
      const merged = body ? { ...mocks.profile, ...body } : mocks.profile;
      return {
        status: 200,
        data: {
          ...merged,
          dailyGoalMinutes: Math.round((Number(merged.hoursPerWeek) * 60) / 7),
        },
      };
    }
  }

  if (method === 'delete') {
    if (pathname === '/api/game/exam-pause') {
      return { status: 204 };
    }
    if (pathname === '/api/auth/account') {
      return { status: 202 };
    }
  }

  return undefined;
}

// Request Interceptor: Auth Token, CSRF Header & Mock Adapter Injection
apiClient.interceptors.request.use(async (config) => {
  const retryConfig = config as RetryableRequestConfig;
  if (retryConfig._sessionEpoch === undefined) {
    retryConfig._sessionEpoch = sessionEpoch;
  }

  // Always attach client identification for CSRF defense on cookie auth
  if (config.headers) {
    config.headers['X-Masar-Client'] = 'web';
  }

  if (mockDataEnabled) {
    try {
      const mockResult = await resolveMockResponse(config);
      if (mockResult) {
        config.adapter = async () => {
          return {
            data: mockResult.data !== undefined ? structuredClone(mockResult.data) : undefined,
            status: mockResult.status,
            statusText: mockResult.status === 204 ? 'No Content (Mock)' : 'OK (Mock)',
            headers: {},
            config,
          };
        };
        return config;
      }

      // Explicitly reject unsupported/unmocked endpoints in mock mode
      config.adapter = async () => {
        const problem: ProblemDetails = {
          type: 'https://masar.app/errors/not-found',
          title: 'Mock Route Not Found',
          status: 404,
          code: 'MOCK_NOT_FOUND',
          detail: `No mock handler registered for ${config.method?.toUpperCase()} ${config.url}`,
          correlationId: 'mock-correlation-id',
        };
        throw {
          response: {
            status: 404,
            data: problem,
            headers: {},
            config,
          },
        };
      };
      return config;
    } catch (err) {
      if (err instanceof ApiClientError) {
        config.adapter = async () => {
          const problem: ProblemDetails = {
            type: 'https://masar.app/errors/' + err.code.toLowerCase().replace(/_/g, '-'),
            title: err.message,
            status: err.status,
            code: err.code,
            detail: err.message,
            correlationId: 'mock-correlation-id',
          };
          throw {
            response: {
              status: err.status,
              data: problem,
              headers: {},
              config,
            },
          };
        };
        return config;
      }
      throw err;
    }
  }

  if (inMemoryAccessToken && config.headers) {
    config.headers.Authorization = `Bearer ${inMemoryAccessToken}`;
  }

  return config;
});

// Response Interceptor: Single-Flight 401 Refresh & RFC 9457 ProblemDetails Unpacking
apiClient.interceptors.response.use(
  (response: AxiosResponse) => response,
  async (error: AxiosError<ProblemDetails | ApiErrorEnvelope>) => {
    const config = error.config as RetryableRequestConfig | undefined;
    const isSameSession =
      config?._sessionEpoch === undefined || config._sessionEpoch === sessionEpoch;
    if (
      error.response?.status === 401 &&
      config &&
      !config._retried &&
      !isAuthEndpoint(config.url) &&
      isSameSession
    ) {
      config._retried = true;
      try {
        const refreshed = await refreshAccessToken();
        if (config.headers) {
          config.headers.Authorization = `Bearer ${refreshed.accessToken}`;
        }
        return await apiClient.request(config);
      } catch (refreshError) {
        if (refreshError instanceof ApiClientError) throw refreshError;
        throw new ApiClientError(401, 'UNAUTHENTICATED', 'Session expired. Please sign in again.');
      }
    }

    if (error.response) {
      const httpStatus = error.response.status || 500;
      const fallbackCode = `HTTP_${httpStatus}`;
      const data = error.response.data as
        | (ProblemDetails & {
            error?: {
              code?: string;
              message?: string;
              details?: ApiErrorDetail[];
              correlationId?: string;
            };
          })
        | undefined;

      if (data && typeof data === 'object') {
        // 1. Standard RFC 9457 ProblemDetails (preserves error even when custom code is absent)
        if (data.code || data.detail || data.title) {
          const code = data.code || fallbackCode;
          const message = data.detail || data.title || error.message || 'An error occurred.';
          throw new ApiClientError(
            data.status || httpStatus,
            code,
            message,
            data.details,
            data.correlationId,
            data as ProblemDetails
          );
        }

        // 2. Legacy { error: { ... } } fallback
        if (data.error) {
          const err = data.error;
          throw new ApiClientError(
            httpStatus,
            err.code || fallbackCode,
            err.message || 'An unexpected error occurred.',
            err.details,
            err.correlationId,
            undefined,
            data as ApiErrorEnvelope
          );
        }
      }

      // 3. HTTP response exists but body lacks ProblemDetails or standard error shape
      throw new ApiClientError(
        httpStatus,
        fallbackCode,
        error.message || `Request failed with status ${httpStatus}`
      );
    }

    // Pure network error (no response received from server)
    throw new ApiClientError(
      0,
      'NETWORK_ERROR',
      error.message || 'Network communication error.'
    );
  }
);

/**
 * Convenience typed API client helpers returning response.data directly.
 */
export const api = {
  get: async <T>(url: string, config?: Parameters<typeof apiClient.get>[1]): Promise<T> => {
    const res = await apiClient.get<T>(url, config);
    return res.data;
  },
  post: async <T>(
    url: string,
    data?: unknown,
    config?: Parameters<typeof apiClient.post>[2]
  ): Promise<T> => {
    const res = await apiClient.post<T>(url, data, config);
    return res.data;
  },
  put: async <T>(
    url: string,
    data?: unknown,
    config?: Parameters<typeof apiClient.put>[2]
  ): Promise<T> => {
    const res = await apiClient.put<T>(url, data, config);
    return res.data;
  },
  delete: async <T>(url: string, config?: Parameters<typeof apiClient.delete>[1]): Promise<T> => {
    const res = await apiClient.delete<T>(url, config);
    return res.data;
  },
};

export default api;
