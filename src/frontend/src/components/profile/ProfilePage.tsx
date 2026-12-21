import { useEffect, useMemo, useState } from 'react';
import { useNavigate, useOutletContext } from 'react-router-dom';
import { Bot, Compass, Flame, Star, Trash2, type LucideIcon } from 'lucide-react';
import type {
  GameSummaryResponse,
  GapAnalysisResponse,
  NotificationPreferences,
  ProfileCompleteness,
  ReviewsDueResponse,
  SkillClaim,
  SkillDto,
  StudentProfile,
  UpdateSkillsResponse,
  WeeklyGoalResponse,
} from '../../types/api';
import { api } from '../../lib/api';
import { ProfileSection } from './ProfileSection';
import {
  Button,
  Card,
  CardContent,
  ConfirmationModal,
  Input,
} from '../ui';

const skillLevels = [
  { name: 'None', description: 'I have never used this.' },
  { name: 'Aware', description: 'I know what it is and roughly what it does.' },
  { name: 'Guided', description: 'I have used it following a tutorial or with help.' },
  { name: 'Independent', description: 'I can use it on my own for a coursework-sized task.' },
  { name: 'Proficient', description: 'I can debug problems and explain trade-offs.' },
  { name: 'Advanced', description: 'I can teach it and reason about its internals.' },
];

interface ProfileData {
  profile: StudentProfile;
  completeness: ProfileCompleteness;
  claims: SkillClaim[];
  catalogue: SkillDto[];
  study: GameSummaryResponse;
  reviews: ReviewsDueResponse;
  career: GapAnalysisResponse;
  notifications: NotificationPreferences;
}

interface OutletContext {
  onLogout: () => Promise<void>;
}

function ProfileStat({ label, value, icon: Icon }: {
  label: string;
  value: string;
  icon: LucideIcon;
}) {
  return (
    <div className="flex items-center gap-2 whitespace-nowrap text-xs text-neutral-600">
      <Icon className="h-4 w-4 text-brand-700" aria-hidden="true" />
      <span className="font-semibold text-neutral-900">{value}</span>
      <span>{label}</span>
    </div>
  );
}

function StudyGoalSection({
  profile,
  onGoalChange,
  isSaving,
}: {
  profile: StudentProfile;
  onGoalChange: (hours: number) => void;
  isSaving: boolean;
}) {
  return (
    <ProfileSection title="Weekly Study Goal (hours/week) & Timezone">
      <div className="flex flex-wrap gap-2">
        {[2, 3, 5, 10].map((hours) => (
          <Button
            key={hours}
            size="sm"
            variant={profile.hoursPerWeek === hours ? 'secondary' : 'outline'}
            aria-pressed={profile.hoursPerWeek === hours}
            disabled={isSaving}
            onClick={() => onGoalChange(hours)}
          >
            {hours} hrs{hours === 5 ? ' (≈43m/day)' : ''}
          </Button>
        ))}
      </div>
      <p className="text-xs leading-5 text-neutral-600">
        Timezone: {profile.timezone} <span aria-hidden="true">·</span> Academic Year: {profile.academicYear}
        <span aria-hidden="true"> · </span> Interests: {profile.interests.join(', ')}
      </p>
    </ProfileSection>
  );
}

function SkillClaimsSection({
  claims,
  catalogue,
  onSaveLevel,
}: {
  claims: SkillClaim[];
  catalogue: SkillDto[];
  onSaveLevel: (skillId: number, level: number) => void;
}) {
  const [query, setQuery] = useState('');
  const [activeSkillId, setActiveSkillId] = useState(claims[0]?.skillId ?? 0);
  const [levelBySkill, setLevelBySkill] = useState<Record<number, number>>(
    () => Object.fromEntries(claims.map((claim) => [claim.skillId, claim.effectiveLevel]))
  );
  const activeSkill = catalogue.find((skill) => skill.skillId === activeSkillId)
    ?? claims.find((claim) => claim.skillId === activeSkillId);
  const matches = useMemo(() => {
    const normalizedQuery = query.trim().toLocaleLowerCase();
    if (!normalizedQuery) return [];
    return catalogue
      .filter((skill) =>
        skill.canonicalName.toLocaleLowerCase().includes(normalizedQuery)
        || skill.aliases.some((alias) => alias.toLocaleLowerCase().includes(normalizedQuery))
      )
      .slice(0, 5);
  }, [catalogue, query]);
  const level = levelBySkill[activeSkillId]
    ?? claims.find((claim) => claim.skillId === activeSkillId)?.effectiveLevel
    ?? 0;

  const chooseLevel = (nextLevel: number) => {
    setLevelBySkill((current) => ({ ...current, [activeSkillId]: nextLevel }));
    onSaveLevel(activeSkillId, nextLevel);
  };

  return (
    <ProfileSection title="Skill Claims — 0–5 Written Definitions Always Inline">
      <div className="relative">
        <Input
          type="search"
          aria-label="Search skills or aliases"
          placeholder={'Search skills or aliases (e.g. "Postgres" → PostgreSQL)...'}
          value={query}
          onChange={(event) => setQuery(event.target.value)}
        />
        {matches.length > 0 && (
          <div
            role="listbox"
            aria-label="Matching skills"
            className="absolute inset-x-0 top-full z-10 mt-1 overflow-hidden rounded-xl border border-neutral-200 bg-white shadow-lg"
          >
            {matches.map((skill) => (
              <button
                key={skill.skillId}
                type="button"
                role="option"
                aria-selected={skill.skillId === activeSkillId}
                className="block w-full px-4 py-2 text-left text-sm text-neutral-700 hover:bg-brand-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-brand-600"
                onClick={() => {
                  setActiveSkillId(skill.skillId);
                  setQuery('');
                }}
              >
                {skill.canonicalName}
              </button>
            ))}
          </div>
        )}
      </div>
      {activeSkill && (
        <p className="text-xs text-neutral-600">
          Editing skill claim: <span className="font-semibold text-neutral-900">{activeSkill.canonicalName}</span>
        </p>
      )}
      <div className="space-y-1">
        {skillLevels.map((item, index) => {
          const isSelected = level === index;
          return (
            <button
              key={item.name}
              type="button"
              aria-pressed={isSelected}
              className={`flex w-full flex-wrap items-baseline gap-x-3 gap-y-0.5 rounded-lg border px-3 py-2 text-left text-xs transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-1 ${
                isSelected
                  ? 'border-brand-600 bg-brand-50 text-brand-800'
                  : 'border-neutral-200 bg-white text-neutral-600 hover:border-neutral-300'
              }`}
              onClick={() => chooseLevel(index)}
            >
              <span className="font-bold text-neutral-900">{index} · {item.name}</span>
              <span>{item.description}</span>
            </button>
          );
        })}
      </div>
    </ProfileSection>
  );
}

function PrivacySection({
  profile,
  notifications,
  onProfileChange,
  onNotificationsChange,
  onLogout,
  onDelete,
}: {
  profile: StudentProfile;
  notifications: NotificationPreferences;
  onProfileChange: (field: 'advisorVisibility' | 'researchUse', value: boolean) => void;
  onNotificationsChange: (value: boolean) => void;
  onLogout: () => void;
  onDelete: () => void;
}) {
  const preferences = [
    { label: 'Advisor visibility', checked: Boolean(profile.advisorVisibility), onChange: (value: boolean) => onProfileChange('advisorVisibility', value) },
    { label: 'Research use', checked: Boolean(profile.researchUse), onChange: (value: boolean) => onProfileChange('researchUse', value) },
    { label: 'Streak emails (off by default, OD-4)', checked: notifications.emailStreakReminders, onChange: onNotificationsChange },
  ];

  return (
    <ProfileSection title="Privacy, Opt-in Email & Account">
      <div className="flex flex-wrap gap-x-2 gap-y-2 text-xs text-neutral-600">
        {preferences.map((preference) => (
          <label key={preference.label} className="inline-flex items-center gap-1.5">
            <input
              type="checkbox"
              className="h-3.5 w-3.5 accent-brand-600"
              checked={preference.checked}
              onChange={(event) => preference.onChange(event.target.checked)}
            />
            {preference.label}
          </label>
        ))}
      </div>
      <div className="flex flex-wrap gap-2">
        <Button variant="outline" onClick={onLogout}>Sign Out</Button>
        <Button variant="destructive" leftIcon={<Trash2 className="h-4 w-4" />} onClick={onDelete}>
          Delete Account
        </Button>
      </div>
    </ProfileSection>
  );
}

function WeeklyStudyCard({ study }: { study: GameSummaryResponse }) {
  const progress = Math.min(100, Math.round((study.minutesCompletedThisWeek / (study.hoursPerWeek * 60)) * 100));
  return (
    <ProfileSection title="Weekly study goal">
      <p className="text-xs text-neutral-600">
        {(study.minutesCompletedThisWeek / 60).toFixed(1)} of {study.hoursPerWeek} hours this week
      </p>
      <div
        className="h-2 overflow-hidden rounded-full bg-brand-50"
        role="progressbar"
        aria-label="Weekly study goal progress"
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={progress}
      >
        <div className="h-full rounded-full bg-brand-600" style={{ width: `${progress}%` }} />
      </div>
    </ProfileSection>
  );
}

function ReviewsCard({ reviews }: { reviews: ReviewsDueResponse }) {
  return (
    <ProfileSection title="Reviews due today">
      <p className="text-sm font-bold text-neutral-900">
        {reviews.dueCount} concepts ready to review
      </p>
      <p className="text-xs leading-5 text-neutral-600">A short review helps keep these skills fresh.</p>
      <Button variant="secondary" className="w-full">Review now</Button>
    </ProfileSection>
  );
}

function CareerCard({ readiness, onView }: { readiness: number; onView: () => void }) {
  return (
    <ProfileSection title="Career readiness">
      <p className="text-xs text-neutral-600">{readiness}% · See how your fit is progressing</p>
      <Button variant="primary" className="w-full" onClick={onView}>
        View gap analysis
      </Button>
    </ProfileSection>
  );
}

function AssessmentCard() {
  const [notice, setNotice] = useState('');
  return (
    <ProfileSection title="22-Item Assessment">
      <p className="text-xs leading-5 text-neutral-600">
        Resume saved Likert progress (12 / 22 answered) to rank your best career fit.
      </p>
      <Button
        variant="primary"
        className="w-full"
        onClick={() => setNotice('Assessment resume is not available in this preview yet.')}
      >
        Resume (≤ 2 min)
      </Button>
      {notice && <p role="status" className="text-xs text-neutral-600">{notice}</p>}
    </ProfileSection>
  );
}

function AppearanceSection({
  appearance,
  language,
  onAppearanceChange,
  onLanguageChange,
}: {
  appearance: 'light' | 'dark';
  language: 'English (LTR)' | 'العربية (RTL)';
  onAppearanceChange: (mode: 'light' | 'dark') => void;
  onLanguageChange: (value: 'English (LTR)' | 'العربية (RTL)') => void;
}) {
  return (
    <ProfileSection title="Appearance & Language">
      <div className="flex flex-wrap gap-2 text-xs">
        {(['light', 'dark'] as const).map((mode) => (
          <button
            key={mode}
            type="button"
            aria-pressed={appearance === mode}
            className={`rounded px-1 py-0.5 ${appearance === mode ? 'font-semibold text-brand-700' : 'text-neutral-600'}`}
            onClick={() => onAppearanceChange(mode)}
          >
            {mode === 'light' ? '☀ Light' : '☾ Dark'}
          </button>
        ))}
      </div>
      <div className="flex flex-wrap gap-2 text-xs">
        {(['English (LTR)', 'العربية (RTL)'] as const).map((option) => (
          <button
            key={option}
            type="button"
            aria-pressed={language === option}
            className={`rounded px-1 py-0.5 ${language === option ? 'font-semibold text-brand-700' : 'text-neutral-600'}`}
            onClick={() => onLanguageChange(option)}
          >
            {option}
          </button>
        ))}
      </div>
    </ProfileSection>
  );
}

function ProfileContent({ data, onLogout }: { data: ProfileData; onLogout: () => Promise<void> }) {
  const navigate = useNavigate();
  const [profile, setProfile] = useState(data.profile);
  const [notifications, setNotifications] = useState(data.notifications);
  const [savingGoal, setSavingGoal] = useState(false);
  const [message, setMessage] = useState('');
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [appearance, setAppearance] = useState<'light' | 'dark'>(
    () => localStorage.getItem('masar-theme') === 'dark' ? 'dark' : 'light'
  );
  const [language, setLanguage] = useState<'English (LTR)' | 'العربية (RTL)'>(() =>
    localStorage.getItem('masar-language') === 'العربية (RTL)' ? 'العربية (RTL)' : 'English (LTR)'
  );

  const handleGoalChange = async (hours: number) => {
    setSavingGoal(true);
    setMessage('');
    try {
      const result = await api.put<WeeklyGoalResponse>('/api/game/weekly-goal', { hoursPerWeek: hours });
      setProfile((current) => ({ ...current, hoursPerWeek: result.hoursPerWeek, dailyGoalMinutes: result.dailyGoalMinutes }));
      setMessage('Weekly study goal updated.');
    } catch (error) {
      setMessage(error instanceof Error ? `Could not update study goal: ${error.message}` : 'Could not update study goal.');
    } finally {
      setSavingGoal(false);
    }
  };

  const handlePrivacyChange = (field: 'advisorVisibility' | 'researchUse', value: boolean) => {
    setProfile((current) => ({ ...current, [field]: value }));
  };

  const handleNotificationChange = async (value: boolean) => {
    const next = { ...notifications, emailStreakReminders: value };
    setNotifications(next);
    setMessage('');
    try {
      const saved = await api.put<NotificationPreferences>('/api/profile/notifications', next);
      setNotifications(saved);
    } catch (error) {
      setNotifications(notifications);
      setMessage(error instanceof Error ? `Could not update email preferences: ${error.message}` : 'Could not update email preferences.');
    }
  };

  const handleSkillLevelSave = async (skillId: number, level: number) => {
    const skills = data.claims.map((claim) => ({
      skillId: claim.skillId,
      selfLevel: claim.skillId === skillId ? level : claim.selfLevel,
      ...(claim.evidenceUrl ? { evidenceUrl: claim.evidenceUrl } : {}),
    }));
    if (!skills.some((claim) => claim.skillId === skillId)) {
      skills.push({ skillId, selfLevel: level });
    }
    setMessage('');
    try {
      await api.put<UpdateSkillsResponse>('/api/profile/skills', { skills });
      setMessage('Skill claim updated.');
    } catch (error) {
      setMessage(error instanceof Error ? `Could not update skill claim: ${error.message}` : 'Could not update skill claim.');
    }
  };

  const closeDelete = () => {
    setDeleteOpen(false);
    setMessage('Account deletion is not available in this preview. No account data was changed.');
  };

  const handleAppearanceChange = (mode: 'light' | 'dark') => {
    setAppearance(mode);
    localStorage.setItem('masar-theme', mode);
  };

  const handleLanguageChange = (value: 'English (LTR)' | 'العربية (RTL)') => {
    setLanguage(value);
    localStorage.setItem('masar-language', value);
  };

  return (
    <div
      className={`profile-page min-h-full bg-neutral-background ${appearance === 'dark' ? 'profile-page--dark' : ''}`}
      dir={language === 'العربية (RTL)' ? 'rtl' : 'ltr'}
    >
      <div className="profile-layout mx-auto grid min-h-full max-w-[1440px] grid-cols-1 gap-4 p-4 sm:p-6 lg:grid-cols-[minmax(0,1fr)_250px] lg:gap-6 lg:px-7 lg:py-6 xl:grid-cols-[minmax(0,1fr)_280px]">
        <main className="min-w-0">
          <header className="mb-5 flex items-start justify-between gap-4">
            <div className="min-w-0">
              <h1 className="text-xl font-black leading-tight text-neutral-900 sm:text-2xl">
                Student Profile & Settings
              </h1>
              <p className="mt-1 text-xs font-medium text-severity-moderate-800 sm:text-sm">
                Completeness: {data.completeness.percentage}% — add {data.completeness.missing.length} more skills & courses for sharper gap results
              </p>
            </div>
            <Bot className="mt-1 h-8 w-8 shrink-0 text-brand-700 sm:h-10 sm:w-10" aria-label="Masar assistant" />
          </header>

          <div className="profile-stat-strip mb-4 flex flex-wrap items-center gap-x-3 gap-y-2 rounded-xl border border-neutral-200 bg-white px-3 py-2 lg:hidden">
            <span className="text-xs font-semibold text-neutral-700">Study stats</span>
            <ProfileStat label="career fit" value={`${data.career.readinessScore}%`} icon={Compass} />
            <ProfileStat label="day streak" value={`${data.study.currentStreak}-day`} icon={Flame} />
            <ProfileStat label="XP" value={data.study.totalXp.toLocaleString()} icon={Star} />
          </div>

          <div className="space-y-4">
            <StudyGoalSection profile={profile} onGoalChange={handleGoalChange} isSaving={savingGoal} />
            <SkillClaimsSection
              claims={data.claims}
              catalogue={data.catalogue}
              onSaveLevel={handleSkillLevelSave}
            />
            <PrivacySection
              profile={profile}
              notifications={notifications}
              onProfileChange={handlePrivacyChange}
              onNotificationsChange={handleNotificationChange}
              onLogout={() => void onLogout()}
              onDelete={() => setDeleteOpen(true)}
            />
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-1 xl:hidden">
              <AssessmentCard />
              <AppearanceSection
                appearance={appearance}
                language={language}
                onAppearanceChange={handleAppearanceChange}
                onLanguageChange={handleLanguageChange}
              />
            </div>
          </div>
          {message && <p role="status" className="mt-3 text-xs text-neutral-600">{message}</p>}

          <ConfirmationModal
            isOpen={deleteOpen}
            onClose={() => setDeleteOpen(false)}
            onConfirm={closeDelete}
            variant="destructive"
            title="Delete account"
            description="Account deletion is not available in this preview. No account data will be changed."
            confirmText="Got it"
            cancelText="Cancel"
          />
        </main>

        <aside className="hidden space-y-4 lg:block">
          <Card className="profile-panel rounded-2xl border-2 shadow-none">
            <CardContent className="space-y-3 p-4">
              <h2 className="text-sm font-bold text-neutral-900">Your study stats</h2>
              <div className="flex flex-wrap gap-x-2 gap-y-1 text-[11px] text-neutral-600">
                <span>{data.career.readinessScore}% career fit</span>
                <span aria-hidden="true">·</span>
                <span>{data.study.currentStreak}-day streak</span>
                <span aria-hidden="true">·</span>
                <span>{data.study.totalXp.toLocaleString()} XP</span>
              </div>
            </CardContent>
          </Card>
          <WeeklyStudyCard study={data.study} />
          <ReviewsCard reviews={data.reviews} />
          <CareerCard
            readiness={data.career.readinessScore}
            onView={() => navigate('/gap-analysis')}
          />
          <div className="hidden space-y-4 xl:block">
            <AssessmentCard />
            <AppearanceSection
              appearance={appearance}
              language={language}
              onAppearanceChange={handleAppearanceChange}
              onLanguageChange={handleLanguageChange}
            />
          </div>
        </aside>
      </div>
    </div>
  );
}

export function ProfilePage() {
  const { onLogout } = useOutletContext<OutletContext>();
  const [data, setData] = useState<ProfileData | null>(null);
  const [error, setError] = useState('');
  const [retry, setRetry] = useState(0);

  useEffect(() => {
    let active = true;
    Promise.all([
      api.get<StudentProfile>('/api/profile'),
      api.get<ProfileCompleteness>('/api/profile/completeness'),
      api.get<SkillClaim[]>('/api/profile/skills'),
      api.get<SkillDto[]>('/api/skills'),
      api.get<GameSummaryResponse>('/api/game/summary'),
      api.get<ReviewsDueResponse>('/api/reviews/due'),
      api.get<GapAnalysisResponse>('/api/gap-analysis'),
      api.get<NotificationPreferences>('/api/profile/notifications'),
    ])
      .then(([profile, completeness, claims, catalogue, study, reviews, career, notifications]) => {
        if (active) setData({ profile, completeness, claims, catalogue, study, reviews, career, notifications });
      })
      .catch((cause: unknown) => {
        if (active) setError(cause instanceof Error ? cause.message : 'Unable to load profile settings.');
      });
    return () => {
      active = false;
    };
  }, [retry]);

  if (error) {
    return (
      <div className="mx-auto max-w-xl p-6" role="alert">
        <h1 className="text-lg font-bold text-neutral-900">Profile settings could not be loaded</h1>
        <p className="mt-2 text-sm text-neutral-600">{error}</p>
        <Button
          className="mt-4"
          onClick={() => {
            setError('');
            setData(null);
            setRetry((current) => current + 1);
          }}
        >
          Try again
        </Button>
      </div>
    );
  }
  if (!data) {
    return (
      <div className="mx-auto max-w-xl p-6" role="status" aria-live="polite">
        <p className="text-sm text-neutral-600">Loading profile settings…</p>
      </div>
    );
  }

  return <ProfileContent data={data} onLogout={onLogout} />;
}
