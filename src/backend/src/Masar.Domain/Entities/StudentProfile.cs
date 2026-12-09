namespace Masar.Domain.Entities;

/// <summary>
/// A student's profile, one per user. Consent and email flags default to
/// false: every one of them is an explicit opt-in (ADR-0009, OD-4).
/// </summary>
public class StudentProfile
{
    public const short MinHoursPerWeek = 1;
    public const short MaxHoursPerWeek = 20;
    public const short DefaultHoursPerWeek = 5;
    public const string DefaultTimezone = "Africa/Cairo";
    public const int TimezoneMaxLength = 64;
    public const int CareerGoalMaxLength = 500;
    public const short OnboardingSteps = 5;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public short? AcademicYear { get; private set; }
    public short HoursPerWeek { get; private set; }
    public string Timezone { get; private set; } = default!;
    public string? CareerGoalText { get; private set; }
    public short OnboardingStep { get; private set; }
    public DateTimeOffset? OnboardingCompletedAt { get; private set; }
    public bool ConsentAdvisorVisibility { get; private set; }
    public bool ConsentResearchUse { get; private set; }
    public bool EmailStreakReminders { get; private set; }
    public bool EmailWeeklyDigest { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Read-only daily goal derived from the weekly commitment.</summary>
    public int DailyGoalMinutes => (int)Math.Round(HoursPerWeek * 60 / 7.0, MidpointRounding.AwayFromZero);

    private StudentProfile() { } // EF Core

    public static StudentProfile Create(Guid userId, DateTimeOffset now, short? academicYear = null)
    {
        if (academicYear is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(academicYear), academicYear, "Must be between 1 and 5.");
        }

        return new StudentProfile
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AcademicYear = academicYear,
            HoursPerWeek = DefaultHoursPerWeek,
            Timezone = DefaultTimezone,
            OnboardingStep = 1,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public void UpdateDetails(
        short? academicYear,
        short hoursPerWeek,
        string timezone,
        string? careerGoalText,
        DateTimeOffset now)
    {
        if (academicYear is < 1 or > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(academicYear), academicYear, "Must be between 1 and 5.");
        }

        if (hoursPerWeek is < MinHoursPerWeek or > MaxHoursPerWeek)
        {
            throw new ArgumentOutOfRangeException(
                nameof(hoursPerWeek), hoursPerWeek, $"Must be between {MinHoursPerWeek} and {MaxHoursPerWeek}.");
        }

        if (string.IsNullOrWhiteSpace(timezone) || timezone.Trim().Length > TimezoneMaxLength)
        {
            throw new ArgumentException("A valid IANA timezone is required.", nameof(timezone));
        }

        careerGoalText = string.IsNullOrWhiteSpace(careerGoalText) ? null : careerGoalText.Trim();
        if (careerGoalText?.Length > CareerGoalMaxLength)
        {
            throw new ArgumentException(
                $"Career goal must be at most {CareerGoalMaxLength} characters.", nameof(careerGoalText));
        }

        AcademicYear = academicYear;
        HoursPerWeek = hoursPerWeek;
        Timezone = timezone.Trim();
        CareerGoalText = careerGoalText;
        UpdatedAt = now;
    }

    public void SetConsent(bool advisorVisibility, bool researchUse, DateTimeOffset now)
    {
        ConsentAdvisorVisibility = advisorVisibility;
        ConsentResearchUse = researchUse;
        UpdatedAt = now;
    }

    public void SetEmailPreferences(bool streakReminders, bool weeklyDigest, DateTimeOffset now)
    {
        EmailStreakReminders = streakReminders;
        EmailWeeklyDigest = weeklyDigest;
        UpdatedAt = now;
    }

    /// <summary>Moves onboarding to <paramref name="step"/>. Step gating is the caller's concern (F-30).</summary>
    public void AdvanceOnboarding(short step, DateTimeOffset now)
    {
        if (step is < 1 or > OnboardingSteps)
        {
            throw new ArgumentOutOfRangeException(nameof(step), step, $"Must be between 1 and {OnboardingSteps}.");
        }

        OnboardingStep = step;
        UpdatedAt = now;
    }

    public void CompleteOnboarding(DateTimeOffset now)
    {
        OnboardingStep = OnboardingSteps;
        OnboardingCompletedAt ??= now;
        UpdatedAt = now;
    }
}
