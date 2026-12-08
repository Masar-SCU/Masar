using Masar.Application.Assessments;

namespace Masar.Api.Contracts;

/// <summary>
/// PUT /api/profile. Every field is replaced; <c>dailyGoalMinutes</c> is not
/// accepted because it is derived from <c>hoursPerWeek</c>.
/// </summary>
public record UpdateProfileRequest(
    int? AcademicYear,
    int? HoursPerWeek,
    string? Timezone,
    string? CareerGoalText,
    List<string>? Interests);

public record UpdateConsentRequest(bool? AdvisorVisibility, bool? ResearchUse);

public record UpdateNotificationPreferencesRequest(bool? EmailStreakReminders, bool? EmailWeeklyDigest);

public record SaveAssessmentAnswersRequest(List<AssessmentAnswerInput>? Answers);
