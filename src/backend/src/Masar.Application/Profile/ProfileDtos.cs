using Masar.Application.Common.Models;
using Masar.Domain.Entities;

namespace Masar.Application.Profile;

/// <summary>GET/PUT /api/profile. <c>dailyGoalMinutes</c> is derived and read-only.</summary>
public sealed record StudentProfileDto(
    Guid Id,
    int? AcademicYear,
    int HoursPerWeek,
    int DailyGoalMinutes,
    string Timezone,
    string? CareerGoalText,
    IReadOnlyList<string> Interests,
    int OnboardingStep,
    DateTimeOffset? OnboardingCompletedAt,
    DateTimeOffset UpdatedAt);

public sealed record ProfileCompletenessDto(int Percentage, IReadOnlyList<string> Missing);

/// <summary>A rated skill. <c>source</c>: self | placement | course_map.</summary>
public sealed record SkillClaimDto(
    int SkillId,
    string SkillName,
    string Category,
    int SelfLevel,
    int? CalibratedLevel,
    string Source,
    string? EvidenceUrl,
    bool EvidenceVerified,
    DateTimeOffset UpdatedAt);

public sealed record SkillClaimInput(int SkillId, int SelfLevel, string? EvidenceUrl);

public sealed record SaveSkillClaimsResult(int Updated, IReadOnlyList<SkillClaimDto> Skills);

public sealed record CourseRecordDto(
    int CourseId,
    string Code,
    string Title,
    string? TitleAr,
    int CreditHours,
    int? AcademicYear,
    int? Term,
    bool IsElective,
    DateTimeOffset AddedAt);

public sealed record CourseRecordInput(int CourseId);

public sealed record ConsentPreferencesDto(bool AdvisorVisibility, bool ResearchUse);

public sealed record NotificationPreferencesDto(bool EmailStreakReminders, bool EmailWeeklyDigest);

internal static class ProfileMapping
{
    public static StudentProfileDto ToDto(this StudentProfile profile, IEnumerable<string> interests) => new(
        profile.Id,
        profile.AcademicYear,
        profile.HoursPerWeek,
        profile.DailyGoalMinutes,
        profile.Timezone,
        profile.CareerGoalText,
        interests.Order(StringComparer.Ordinal).ToList(),
        profile.OnboardingStep,
        profile.OnboardingCompletedAt,
        profile.UpdatedAt);

    public static SkillClaimDto ToDto(this StudentSkill claim, Skill skill) => new(
        claim.SkillId,
        skill.CanonicalName,
        WireEnum.ToWire(skill.Category),
        claim.SelfLevel,
        claim.CalibratedLevel,
        WireEnum.ToWire(claim.Source),
        claim.EvidenceUrl,
        claim.EvidenceVerified,
        claim.UpdatedAt);

    public static List<SkillClaimDto> ToDtos(this IEnumerable<StudentSkill> claims, IReadOnlyDictionary<int, Skill> skills) =>
        claims
            .Select(c => c.ToDto(skills[c.SkillId]))
            .OrderBy(c => c.SkillName, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static CourseRecordDto ToDto(this StudentCourse record, Course course) => new(
        course.Id,
        course.Code,
        course.Title,
        course.TitleAr,
        course.CreditHours,
        course.AcademicYear,
        course.Term,
        course.IsElective,
        record.CreatedAt);

    public static List<CourseRecordDto> ToDtos(this IEnumerable<StudentCourse> records, IReadOnlyDictionary<int, Course> courses) =>
        records
            .Select(r => r.ToDto(courses[r.CourseId]))
            .OrderBy(c => c.Code, StringComparer.Ordinal)
            .ToList();

    public static ConsentPreferencesDto ToConsentDto(this StudentProfile profile) =>
        new(profile.ConsentAdvisorVisibility, profile.ConsentResearchUse);

    public static NotificationPreferencesDto ToNotificationDto(this StudentProfile profile) =>
        new(profile.EmailStreakReminders, profile.EmailWeeklyDigest);
}
