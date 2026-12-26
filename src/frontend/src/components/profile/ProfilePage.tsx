import { useEffect, useMemo, useState } from "react";
import { useNavigate, useOutletContext } from "react-router-dom";
import { Compass, Flame, Star, Trash2, type LucideIcon } from "lucide-react";
import type {
  ConsentPreferences,
  GameSummaryResponse,
  GapAnalysisResponse,
  NotificationPreferences,
  PagedResult,
  ProfileCompleteness,
  ReviewsDueResponse,
  SkillClaim,
  SkillClaimInput,
  SkillDto,
  StudentProfile,
  UpdateProfileRequest,
  UpdateSkillsResponse,
  AssessmentAttempt,
} from "../../types/api";
import { api, setAccessToken } from "../../lib/api";
import { AUTH_TOKEN_KEY, LEGACY_AUTH_TOKEN_KEY } from "../../lib/constants";
import { calculateWeeklyProgress } from "../../lib/profile";
import { fetchAllSkillSearchResults } from "../../lib/skillSearch";
import { ProfileSection } from "./ProfileSection";
import {
  Button,
  Card,
  CardContent,
  ConfirmationModal,
  Input,
  Mascot,
  Textarea,
  ThemeToggle,
} from "../ui";

const skillLevels = [
  { name: "None", description: "I have never used this." },
  { name: "Aware", description: "I know what it is and roughly what it does." },
  {
    name: "Guided",
    description: "I have used it following a tutorial or with help.",
  },
  {
    name: "Independent",
    description: "I can use it on my own for a coursework-sized task.",
  },
  {
    name: "Proficient",
    description: "I can debug problems and explain trade-offs.",
  },
  {
    name: "Advanced",
    description: "I can teach it and reason about its internals.",
  },
];

const interestOptions = [
  { value: "web", label: "Web" },
  { value: "mobile", label: "Mobile" },
  { value: "backend", label: "Backend" },
  { value: "data", label: "Data" },
  { value: "ai", label: "AI" },
  { value: "security", label: "Security" },
  { value: "cloud", label: "Cloud" },
  { value: "design", label: "Design" },
] as const;

interface ProfileData {
  profile: StudentProfile;
  completeness: ProfileCompleteness;
  claims: SkillClaim[];
  catalogue: SkillDto[];
  notifications: NotificationPreferences;
  consent: ConsentPreferences;
}

interface OutletContext {
  onLogout: () => Promise<void>;
}

function ProfileStat({
  label,
  value,
  icon: Icon,
}: {
  label: string;
  value: string;
  icon: LucideIcon;
}) {
  return (
    <div className="flex items-center gap-2 whitespace-nowrap text-xs text-neutral-muted">
      <Icon
        className="h-4 w-4 text-brand-700 dark:text-brand-300"
        aria-hidden="true"
      />
      <span className="font-semibold text-neutral-text">{value}</span>
      <span>{label}</span>
    </div>
  );
}

function StudyGoalSection({
  profile,
  onSave,
  isSaving,
}: {
  profile: StudentProfile;
  onSave: (request: UpdateProfileRequest) => void;
  isSaving: boolean;
}) {
  const [academicYear, setAcademicYear] = useState(profile.academicYear ?? 1);
  const [hoursPerWeek, setHoursPerWeek] = useState(profile.hoursPerWeek);
  const [timezone, setTimezone] = useState(profile.timezone);
  const [careerGoalText, setCareerGoalText] = useState(
    profile.careerGoalText ?? "",
  );
  const [interests, setInterests] = useState(profile.interests);

  const toggleInterest = (value: string) => {
    setInterests((current) =>
      current.includes(value)
        ? current.filter((item) => item !== value)
        : [...current, value],
    );
  };

  const saveProfile = (hours = hoursPerWeek) => {
    onSave({
      academicYear,
      hoursPerWeek: hours,
      timezone,
      careerGoalText: careerGoalText.trim() || null,
      interests,
    });
  };

  return (
    <ProfileSection title="Weekly Study Goal & Profile">
      <div className="flex flex-wrap gap-2">
        {[2, 3, 5, 10].map((hours) => (
          <Button
            key={hours}
            size="sm"
            variant={profile.hoursPerWeek === hours ? "secondary" : "outline"}
            aria-pressed={profile.hoursPerWeek === hours}
            disabled={isSaving}
            onClick={() => {
              setHoursPerWeek(hours);
              saveProfile(hours);
            }}
          >
            {hours} hrs
          </Button>
        ))}
      </div>
      <Input
        label="Custom weekly study hours"
        type="number"
        min={1}
        max={20}
        value={hoursPerWeek}
        onChange={(event) =>
          setHoursPerWeek(
            Math.min(20, Math.max(1, Number(event.target.value) || 1)),
          )
        }
      />
      <p className="text-xs leading-5 text-neutral-muted">
        Derived daily goal:{" "}
        <span className="font-semibold text-neutral-text">
          {profile.dailyGoalMinutes} minutes/day
        </span>
      </p>
      <div className="grid gap-3 sm:grid-cols-2">
        <label className="text-xs font-medium text-neutral-muted">
          Academic year
          <select
            className="mt-1 w-full rounded-lg border-2 border-neutral-border bg-neutral-surface px-3 py-2 text-neutral-text"
            value={academicYear}
            onChange={(event) => setAcademicYear(Number(event.target.value))}
          >
            {[1, 2, 3, 4, 5].map((year) => (
              <option key={year} value={year}>
                Year {year}
              </option>
            ))}
          </select>
        </label>
        <Input
          label="Timezone"
          value={timezone}
          onChange={(event) => setTimezone(event.target.value)}
          placeholder="Africa/Cairo"
        />
      </div>
      <Textarea
        label="Career goal"
        value={careerGoalText}
        onChange={(event) => setCareerGoalText(event.target.value)}
        maxLength={500}
      />
      <fieldset>
        <legend className="mb-2 text-xs font-medium text-neutral-muted">
          Interests
        </legend>
        <div className="flex flex-wrap gap-3">
          {interestOptions.map((option) => (
            <label
              key={option.value}
              className="inline-flex items-center gap-1.5 text-xs text-neutral-muted"
            >
              <input
                type="checkbox"
                checked={interests.includes(option.value)}
                onChange={() => toggleInterest(option.value)}
              />
              {option.label}
            </label>
          ))}
        </div>
      </fieldset>
      <Button size="sm" onClick={() => saveProfile()} isLoading={isSaving}>
        Save profile
      </Button>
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
  onSaveLevel: (
    skillId: number,
    level: number,
    evidenceUrl: string | null,
  ) => void;
}) {
  const [query, setQuery] = useState("");
  const [searchResults, setSearchResults] = useState<SkillDto[]>(catalogue);
  const [searchResultsQuery, setSearchResultsQuery] = useState("");
  const [activeSkillId, setActiveSkillId] = useState(
    claims[0]?.skillId ?? catalogue[0]?.id ?? 0,
  );
  const [levelBySkill, setLevelBySkill] = useState<Record<number, number>>(() =>
    Object.fromEntries(claims.map((claim) => [claim.skillId, claim.selfLevel])),
  );
  const [evidenceBySkill, setEvidenceBySkill] = useState<
    Record<number, string>
  >(() =>
    Object.fromEntries(
      claims.map((claim) => [claim.skillId, claim.evidenceUrl ?? ""]),
    ),
  );
  const activeSkill =
    catalogue.find((skill) => skill.id === activeSkillId) ??
    claims.find((claim) => claim.skillId === activeSkillId);
  const matches = useMemo(() => {
    const normalizedQuery = query.trim().toLocaleLowerCase();
    if (!normalizedQuery) return catalogue.slice(0, 5);
    if (searchResultsQuery !== normalizedQuery) return [];
    return searchResults.slice(0, 5);
  }, [catalogue, searchResults, searchResultsQuery, query]);

  useEffect(() => {
    const normalizedQuery = query.trim();
    if (!normalizedQuery) {
      return;
    }

    let active = true;
    const timeoutId = window.setTimeout(() => {
      fetchAllSkillSearchResults(
        normalizedQuery,
        (page) =>
          api.get<PagedResult<SkillDto>>(
            `/api/skills?search=${encodeURIComponent(normalizedQuery)}&page=${page}&pageSize=100`,
          ),
        () => active,
      )
        .then((results) => {
          if (active) {
            setSearchResults(results);
            setSearchResultsQuery(normalizedQuery.toLocaleLowerCase());
          }
        })
        .catch(() => {
          if (active) {
            setSearchResults([]);
            setSearchResultsQuery(normalizedQuery.toLocaleLowerCase());
          }
        });
    }, 250);

    return () => {
      active = false;
      window.clearTimeout(timeoutId);
    };
  }, [catalogue, query]);
  const level =
    levelBySkill[activeSkillId] ??
    claims.find((claim) => claim.skillId === activeSkillId)?.selfLevel ??
    0;

  const chooseLevel = (nextLevel: number) => {
    setLevelBySkill((current) => ({ ...current, [activeSkillId]: nextLevel }));
    onSaveLevel(
      activeSkillId,
      nextLevel,
      evidenceBySkill[activeSkillId]?.trim() || null,
    );
  };

  const skillName =
    "skillName" in (activeSkill ?? {})
      ? (activeSkill as SkillClaim).skillName
      : (activeSkill as SkillDto)?.canonicalName;

  return (
    <ProfileSection title="Skill Claims — 0–5 Written Definitions Always Inline">
      <div className="relative">
        <Input
          type="search"
          aria-label="Search skills or aliases"
          placeholder={
            'Search skills or aliases (e.g. "Postgres" → PostgreSQL)...'
          }
          value={query}
          onChange={(event) => {
            setQuery(event.target.value);
            setSearchResultsQuery("");
          }}
        />
        {matches.length > 0 && (
          <div
            role="listbox"
            aria-label="Matching skills"
            className="absolute inset-x-0 top-full z-10 mt-1 overflow-hidden rounded-xl border border-neutral-border bg-neutral-surface shadow-lg"
          >
            {matches.map((skill) => (
              <button
                key={skill.id}
                type="button"
                role="option"
                aria-selected={skill.id === activeSkillId}
                className="block w-full px-4 py-2 text-start text-sm text-neutral-muted hover:bg-neutral-100 hover:text-neutral-text dark:hover:bg-neutral-800 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-brand-600"
                onClick={() => {
                  setActiveSkillId(skill.id);
                  setQuery("");
                }}
              >
                {skill.canonicalName}
              </button>
            ))}
          </div>
        )}
      </div>
      {activeSkill && (
        <p className="text-xs text-neutral-muted">
          Editing skill claim:{" "}
          <span className="font-semibold text-neutral-text">{skillName}</span>
        </p>
      )}
      <div className="space-y-1">
        {skillLevels.map((item, index) => (
          <button
            key={item.name}
            type="button"
            aria-pressed={level === index}
            className={`flex w-full flex-wrap items-baseline gap-x-3 gap-y-0.5 rounded-lg border px-3 py-2 text-start text-xs transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 focus-visible:ring-offset-1 ${
              level === index
                ? "border-brand-600 bg-brand-50 text-brand-800 dark:border-brand-500 dark:bg-brand-950 dark:text-brand-200"
                : "border-neutral-border bg-neutral-surface text-neutral-muted hover:border-neutral-300 dark:hover:border-neutral-600"
            }`}
            onClick={() => chooseLevel(index)}
          >
            <span className="font-bold text-neutral-text">
              {index} · {item.name}
            </span>
            <span>{item.description}</span>
          </button>
        ))}
      </div>
      {activeSkillId > 0 && (
        <Input
          label="Evidence URL (optional)"
          type="url"
          value={evidenceBySkill[activeSkillId] ?? ""}
          onChange={(event) =>
            setEvidenceBySkill((current) => ({
              ...current,
              [activeSkillId]: event.target.value,
            }))
          }
          onBlur={() => {
            const trimmedUrl = evidenceBySkill[activeSkillId]?.trim() || "";
            const savedClaim = claims.find(
              (claim) => claim.skillId === activeSkillId,
            );
            const savedUrl = savedClaim?.evidenceUrl?.trim() ?? "";
            if (
              trimmedUrl !== savedUrl &&
              (savedClaim !== undefined || level > 0)
            ) {
              onSaveLevel(activeSkillId, level, trimmedUrl || null);
            }
          }}
          placeholder="https://github.com/..."
        />
      )}
    </ProfileSection>
  );
}

function PrivacySection({
  consent,
  notifications,
  onConsentChange,
  onNotificationsChange,
  onLogout,
  onDelete,
}: {
  consent: ConsentPreferences;
  notifications: NotificationPreferences;
  onConsentChange: (
    field: "advisorVisibility" | "researchUse",
    value: boolean,
  ) => void;
  onNotificationsChange: (
    field: "emailStreakReminders" | "emailWeeklyDigest",
    value: boolean,
  ) => void;
  onLogout: () => void;
  onDelete: () => void;
}) {
  const preferences = [
    {
      label: "Advisor visibility",
      checked: consent.advisorVisibility,
      onChange: (value: boolean) => onConsentChange("advisorVisibility", value),
    },
    {
      label: "Research use",
      checked: consent.researchUse,
      onChange: (value: boolean) => onConsentChange("researchUse", value),
    },
    {
      label: "Streak emails",
      checked: notifications.emailStreakReminders,
      onChange: (value: boolean) =>
        onNotificationsChange("emailStreakReminders", value),
    },
    {
      label: "Weekly digest emails",
      checked: notifications.emailWeeklyDigest,
      onChange: (value: boolean) =>
        onNotificationsChange("emailWeeklyDigest", value),
    },
  ];
  return (
    <ProfileSection title="Privacy, Opt-in Email & Account">
      <div className="flex flex-wrap gap-x-4 gap-y-2 text-xs text-neutral-muted">
        {preferences.map((preference) => (
          <label
            key={preference.label}
            className="inline-flex items-center gap-1.5"
          >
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
        <Button variant="outline" onClick={onLogout}>
          Sign Out
        </Button>
        <Button
          variant="destructive"
          leftIcon={<Trash2 className="h-4 w-4" />}
          onClick={onDelete}
        >
          Delete Account
        </Button>
      </div>
    </ProfileSection>
  );
}

function WeeklyStudyCard({
  study,
  profile,
}: {
  study: GameSummaryResponse | null;
  profile: StudentProfile;
}) {
  if (!study) return null;
  const progress = calculateWeeklyProgress(
    study.minutesCompletedThisWeek,
    study.hoursPerWeek,
  );
  return (
    <ProfileSection title="Weekly study goal">
      <p className="text-xs text-neutral-muted">
        {(study.minutesCompletedThisWeek / 60).toFixed(1)} of{" "}
        {profile.hoursPerWeek} hours this week
      </p>
      <p className="text-xs text-neutral-muted">
        Daily goal: {profile.dailyGoalMinutes} minutes
      </p>
      <div
        className="h-2 overflow-hidden rounded-full bg-neutral-200 dark:bg-neutral-800"
        role="progressbar"
        aria-label="Weekly study goal progress"
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={progress}
      >
        <div
          className="h-full rounded-full bg-brand-600"
          style={{ width: `${progress}%` }}
        />
      </div>
    </ProfileSection>
  );
}

function ReviewsCard({ reviews }: { reviews: ReviewsDueResponse }) {
  return (
    <ProfileSection title="Reviews due today">
      <p className="text-sm font-bold text-neutral-text">
        {reviews.dueCount} concepts ready to review
      </p>
      <p className="text-xs leading-5 text-neutral-muted">
        Review destination is unavailable until the reviews API is connected.
      </p>
    </ProfileSection>
  );
}

function CareerCard({
  readiness,
  onView,
}: {
  readiness: number;
  onView: () => void;
}) {
  return (
    <ProfileSection title="Career readiness">
      <p className="text-xs text-neutral-muted">
        {readiness}% · See how your fit is progressing
      </p>
      <Button variant="primary" className="w-full" onClick={onView}>
        View gap analysis
      </Button>
    </ProfileSection>
  );
}

function AssessmentCard({
  attempt,
  onStart,
  isStarting,
  error,
}: {
  attempt: AssessmentAttempt | null;
  onStart: () => void;
  isStarting: boolean;
  error: string;
}) {
  const progress =
    attempt?.status === "completed"
      ? attempt.questions.length
      : (attempt?.answers.length ?? 0);

  return (
    <ProfileSection title="Career Assessment">
      {attempt ? (
        <p className="text-sm font-bold text-neutral-text">
          {progress} / {attempt.questions.length} answered
        </p>
      ) : (
        <p className="text-xs leading-5 text-neutral-muted">
          Start a career assessment to explore your strengths and interests.
        </p>
      )}
      <p className="text-xs leading-5 text-neutral-muted">
        {attempt
          ? "Progress is loaded from your saved assessment attempt."
          : "Your progress will be saved as you go."}
      </p>
      {error && (
        <p role="alert" className="text-xs text-error-700 dark:text-error-400">
          {error}
        </p>
      )}
      {attempt?.status !== "completed" && (
        <Button size="sm" onClick={onStart} isLoading={isStarting}>
          {attempt?.status === "in_progress"
            ? "Resume assessment"
            : "Start assessment"}
        </Button>
      )}
    </ProfileSection>
  );
}

function AppearanceSection({
  language,
  onLanguageChange,
}: {
  language: "English (LTR)" | "العربية (RTL)";
  onLanguageChange: (value: "English (LTR)" | "العربية (RTL)") => void;
}) {
  return (
    <ProfileSection title="Appearance & Language">
      <ThemeToggle />
      <div className="flex flex-wrap gap-2 text-xs">
        {(["English (LTR)", "العربية (RTL)"] as const).map((option) => (
          <button
            key={option}
            type="button"
            aria-pressed={language === option}
            className={`rounded px-1 py-0.5 ${language === option ? "font-semibold text-brand-700 dark:text-brand-300" : "text-neutral-muted"}`}
            onClick={() => onLanguageChange(option)}
          >
            {option}
          </button>
        ))}
      </div>
    </ProfileSection>
  );
}

function ProfileContent({
  data,
  onLogout,
}: {
  data: ProfileData;
  onLogout: () => Promise<void>;
}) {
  const navigate = useNavigate();
  const [profile, setProfile] = useState(data.profile);
  const [claims, setClaims] = useState(data.claims);
  const [notifications, setNotifications] = useState(data.notifications);
  const [consent, setConsent] = useState(data.consent);
  const [savingGoal, setSavingGoal] = useState(false);
  const [message, setMessage] = useState("");
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [deletePassword, setDeletePassword] = useState("");
  const [deleteError, setDeleteError] = useState("");
  const [deleting, setDeleting] = useState(false);
  const [language, setLanguage] = useState<"English (LTR)" | "العربية (RTL)">(
    () =>
      localStorage.getItem("masar-language") === "العربية (RTL)"
        ? "العربية (RTL)"
        : "English (LTR)",
  );
  const [optionalStudy, setOptionalStudy] =
    useState<GameSummaryResponse | null>(null);
  const [optionalReviews, setOptionalReviews] =
    useState<ReviewsDueResponse | null>(null);
  const [optionalCareer, setOptionalCareer] =
    useState<GapAnalysisResponse | null>(null);
  const [assessmentAttempt, setAssessmentAttempt] =
    useState<AssessmentAttempt | null>(null);
  const [startingAssessment, setStartingAssessment] = useState(false);
  const [assessmentError, setAssessmentError] = useState("");

  useEffect(() => {
    const isArabic = language === "العربية (RTL)";
    document.documentElement.setAttribute("dir", isArabic ? "rtl" : "ltr");
    document.documentElement.setAttribute("lang", isArabic ? "ar" : "en");
  }, [language]);

  useEffect(() => {
    let active = true;
    api
      .get<GameSummaryResponse>("/api/game/summary")
      .then((value) => {
        if (active) setOptionalStudy(value);
      })
      .catch(() => {
        if (active) setOptionalStudy(null);
      });
    api
      .get<ReviewsDueResponse>("/api/reviews/due")
      .then((value) => {
        if (active) setOptionalReviews(value);
      })
      .catch(() => {
        if (active) setOptionalReviews(null);
      });
    api
      .get<GapAnalysisResponse>("/api/gap-analysis")
      .then((value) => {
        if (active) setOptionalCareer(value);
      })
      .catch(() => {
        if (active) setOptionalCareer(null);
      });
    return () => {
      active = false;
    };
  }, []);

  const handleStartAssessment = async () => {
    setStartingAssessment(true);
    setAssessmentError("");
    try {
      setAssessmentAttempt(
        await api.post<AssessmentAttempt>("/api/assessments"),
      );
    } catch (error) {
      setAssessmentError(
        error instanceof Error
          ? `Could not start the assessment: ${error.message}`
          : "Could not start the assessment.",
      );
    } finally {
      setStartingAssessment(false);
    }
  };

  const saveProfile = async (request: UpdateProfileRequest) => {
    setSavingGoal(true);
    setMessage("");
    try {
      const saved = await api.put<StudentProfile>("/api/profile", request);
      setProfile(saved);
      setMessage("Profile updated.");
    } catch (error) {
      setMessage(
        error instanceof Error
          ? `Could not update profile: ${error.message}`
          : "Could not update profile.",
      );
    } finally {
      setSavingGoal(false);
    }
  };

  const handleConsentChange = async (
    field: "advisorVisibility" | "researchUse",
    value: boolean,
  ) => {
    const previous = consent;
    const next = { ...consent, [field]: value };
    setConsent(next);
    setMessage("");
    try {
      setConsent(
        await api.put<ConsentPreferences>("/api/profile/consent", next),
      );
    } catch (error) {
      setConsent(previous);
      setMessage(
        error instanceof Error
          ? `Could not update privacy settings: ${error.message}`
          : "Could not update privacy settings.",
      );
    }
  };

  const handleNotificationChange = async (
    field: "emailStreakReminders" | "emailWeeklyDigest",
    value: boolean,
  ) => {
    const previous = notifications;
    const next = { ...notifications, [field]: value };
    setNotifications(next);
    setMessage("");
    try {
      setNotifications(
        await api.put<NotificationPreferences>(
          "/api/profile/notifications",
          next,
        ),
      );
    } catch (error) {
      setNotifications(previous);
      setMessage(
        error instanceof Error
          ? `Could not update email preferences: ${error.message}`
          : "Could not update email preferences.",
      );
    }
  };

  const handleSkillLevelSave = async (
    skillId: number,
    level: number,
    evidenceUrl: string | null,
  ) => {
    setMessage("");
    try {
      const latest = claims.map((claim) =>
        claim.skillId === skillId
          ? { skillId, selfLevel: level, evidenceUrl }
          : {
              skillId: claim.skillId,
              selfLevel: claim.selfLevel,
              ...(claim.evidenceUrl ? { evidenceUrl: claim.evidenceUrl } : {}),
            },
      );
      if (!latest.some((claim) => claim.skillId === skillId)) {
        latest.push({ skillId, selfLevel: level, evidenceUrl });
      }
      const result = await api.put<UpdateSkillsResponse>(
        "/api/profile/skills",
        latest as SkillClaimInput[],
      );
      setClaims(result.skills);
      setMessage("Skill claim updated.");
    } catch (error) {
      setMessage(
        error instanceof Error
          ? `Could not update skill claim: ${error.message}`
          : "Could not update skill claim.",
      );
    }
  };

  const handleDeleteAccount = async () => {
    if (!deletePassword) return;
    setDeleting(true);
    setDeleteError("");
    setMessage("");
    try {
      await api.delete("/api/auth/account", {
        data: { password: deletePassword },
      });
      setAccessToken(null);
      localStorage.removeItem(AUTH_TOKEN_KEY);
      localStorage.removeItem(LEGACY_AUTH_TOKEN_KEY);
      navigate("/login");
    } catch (error) {
      setDeleteError(
        error instanceof Error
          ? `Could not delete account: ${error.message}`
          : "Could not delete account.",
      );
    } finally {
      setDeleting(false);
    }
  };

  const handleLanguageChange = (value: "English (LTR)" | "العربية (RTL)") => {
    setLanguage(value);
    localStorage.setItem("masar-language", value);
  };

  const isCompleteWarning = data.completeness.percentage < 60;

  return (
    <div
      className="profile-page min-h-full bg-neutral-background"
      dir={language === "العربية (RTL)" ? "rtl" : "ltr"}
    >
      <div className="profile-layout mx-auto grid min-h-full max-w-[1440px] grid-cols-1 gap-4 p-4 sm:p-6 lg:grid-cols-[minmax(0,1fr)_250px] lg:gap-6 lg:px-7 lg:py-6 xl:grid-cols-[minmax(0,1fr)_280px]">
        <section className="min-w-0">
          <header className="mb-5 flex items-start justify-between gap-4">
            <div className="min-w-0">
              <h1 className="text-xl font-black leading-tight text-neutral-text sm:text-2xl">
                Student Profile & Settings
              </h1>
              <p
                className={`mt-1 text-xs font-medium sm:text-sm ${isCompleteWarning ? "text-severity-moderate-800 dark:text-warning-300" : "text-neutral-muted"}`}
              >
                Completeness: {data.completeness.percentage}% —{" "}
                {data.completeness.missing.length} profile items remaining
              </p>
            </div>
            <Mascot
              pose="normal"
              size={40}
              halo
              className="mt-1 shrink-0"
              decorative
            />
          </header>

          {optionalStudy && (
            <div className="profile-stat-strip mb-4 flex flex-wrap items-center gap-x-3 gap-y-2 rounded-xl border border-neutral-border bg-neutral-surface px-3 py-2 lg:hidden">
              <span className="text-xs font-semibold text-neutral-muted">
                Study stats
              </span>
              {optionalCareer && (
                <ProfileStat
                  label="career fit"
                  value={`${optionalCareer.readinessScore}%`}
                  icon={Compass}
                />
              )}
              <ProfileStat
                label="day streak"
                value={`${optionalStudy.currentStreak}-day`}
                icon={Flame}
              />
              <ProfileStat
                label="XP"
                value={optionalStudy.totalXp.toLocaleString()}
                icon={Star}
              />
            </div>
          )}

          <div className="space-y-4">
            <StudyGoalSection
              profile={profile}
              onSave={saveProfile}
              isSaving={savingGoal}
            />
            <SkillClaimsSection
              claims={claims}
              catalogue={data.catalogue}
              onSaveLevel={handleSkillLevelSave}
            />
            <PrivacySection
              consent={consent}
              notifications={notifications}
              onConsentChange={handleConsentChange}
              onNotificationsChange={handleNotificationChange}
              onLogout={() => void onLogout()}
              onDelete={() => {
                setDeletePassword("");
                setDeleteError("");
                setDeleteOpen(true);
              }}
            />
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-1 xl:hidden">
              <AssessmentCard
                attempt={assessmentAttempt}
                onStart={() => void handleStartAssessment()}
                isStarting={startingAssessment}
                error={assessmentError}
              />
              <AppearanceSection
                language={language}
                onLanguageChange={handleLanguageChange}
              />
            </div>
          </div>
          {message && (
            <p role="status" className="mt-3 text-xs text-neutral-muted">
              {message}
            </p>
          )}

          <ConfirmationModal
            isOpen={deleteOpen}
            onClose={() => {
              if (!deleting) {
                setDeleteOpen(false);
                setDeletePassword("");
                setDeleteError("");
              }
            }}
            onConfirm={() => void handleDeleteAccount()}
            variant="destructive"
            title="Delete account"
            description="This action deletes your account. Enter your password to confirm."
            confirmText="Delete account"
            isLoading={deleting}
            confirmDisabled={!deletePassword || deleting}
          >
            <div className="px-6 pb-2">
              <Input
                label="Password"
                type="password"
                value={deletePassword}
                onChange={(event) => setDeletePassword(event.target.value)}
                autoComplete="current-password"
              />
              {deleteError && (
                <p
                  role="alert"
                  className="mt-2 text-xs text-error-700 dark:text-error-400"
                >
                  {deleteError}
                </p>
              )}
            </div>
          </ConfirmationModal>
        </section>

        <aside className="hidden space-y-4 lg:block">
          {optionalStudy && (
            <Card className="profile-panel rounded-2xl border-2 shadow-none">
              <CardContent className="space-y-3 p-4">
                <h2 className="text-sm font-bold text-neutral-text">
                  Your study stats
                </h2>
                <div className="flex flex-wrap gap-x-2 gap-y-1 text-[11px] text-neutral-muted">
                  {optionalCareer && (
                    <>
                      <span>{optionalCareer.readinessScore}% career fit</span>
                      <span aria-hidden="true">·</span>
                    </>
                  )}
                  <span>{optionalStudy.currentStreak}-day streak</span>
                  <span aria-hidden="true">·</span>
                  <span>{optionalStudy.totalXp.toLocaleString()} XP</span>
                </div>
              </CardContent>
            </Card>
          )}
          <WeeklyStudyCard study={optionalStudy} profile={profile} />
          {optionalReviews && <ReviewsCard reviews={optionalReviews} />}
          {optionalCareer && (
            <CareerCard
              readiness={optionalCareer.readinessScore}
              onView={() => navigate("/gap-analysis")}
            />
          )}
          <div className="hidden space-y-4 xl:block">
            <AssessmentCard
              attempt={assessmentAttempt}
              onStart={() => void handleStartAssessment()}
              isStarting={startingAssessment}
              error={assessmentError}
            />
            <AppearanceSection
              language={language}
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
  const [error, setError] = useState("");
  const [retry, setRetry] = useState(0);

  useEffect(() => {
    let active = true;
    Promise.all([
      api.get<StudentProfile>("/api/profile"),
      api.get<ProfileCompleteness>("/api/profile/completeness"),
      api.get<SkillClaim[]>("/api/profile/skills"),
      api.get<PagedResult<SkillDto>>("/api/skills?page=1&pageSize=100"),
      api.get<NotificationPreferences>("/api/profile/notifications"),
      api.get<ConsentPreferences>("/api/profile/consent"),
    ])
      .then(
        ([
          profile,
          completeness,
          claims,
          catalogue,
          notifications,
          consent,
        ]) => {
          if (active)
            setData({
              profile,
              completeness,
              claims,
              catalogue: catalogue.items,
              notifications,
              consent,
            });
        },
      )
      .catch((cause: unknown) => {
        if (active)
          setError(
            cause instanceof Error
              ? cause.message
              : "Unable to load profile settings.",
          );
      });
    return () => {
      active = false;
    };
  }, [retry]);

  if (error) {
    return (
      <div className="mx-auto max-w-xl p-6" role="alert">
        <h1 className="text-lg font-bold text-neutral-text">
          Profile settings could not be loaded
        </h1>
        <p className="mt-2 text-sm text-neutral-muted">{error}</p>
        <Button
          className="mt-4"
          onClick={() => {
            setError("");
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
        <p className="text-sm text-neutral-muted">Loading profile settings…</p>
      </div>
    );
  }
  return <ProfileContent data={data} onLogout={onLogout} />;
}
