namespace Masar.Domain.Services;

/// <summary>
/// The weighted profile-completeness score from docs/05-features-mvp.md §5.1.
/// Each term saturates at its target, so over-filling one part of the
/// profile never hides another part that is still missing.
/// </summary>
public static class ProfileCompleteness
{
    public const int SkillsTarget = 15;
    public const int InterestsTarget = 5;
    public const int CoursesTarget = 8;
    public const int VerifiedSkillsTarget = 5;

    /// <summary>Keys reported in <see cref="Result.Missing"/>, in formula order.</summary>
    public static class Parts
    {
        public const string Skills = "skills";
        public const string Interests = "interests";
        public const string AcademicYear = "academicYear";
        public const string HoursPerWeek = "hoursPerWeek";
        public const string Courses = "courses";
        public const string VerifiedSkills = "verifiedSkills";
    }

    public sealed record Inputs(
        int SkillsRated,
        int Interests,
        bool AcademicYearSet,
        bool HoursPerWeekSet,
        int Courses,
        int VerifiedSkills);

    /// <param name="Score">The exact weighted sum in [0, 1].</param>
    /// <param name="Percentage">The score as a whole percentage, rounded half away from zero.</param>
    /// <param name="Missing">Every part that has not reached its target yet.</param>
    public sealed record Result(decimal Score, int Percentage, IReadOnlyList<string> Missing);

    public static Result Calculate(Inputs inputs)
    {
        // decimal keeps the weights exact: 0.15 + 0.15 is 0.30, not 0.30000000000000004.
        (string Part, decimal Weight, decimal Fill)[] terms =
        [
            (Parts.Skills, 0.20m, Ratio(inputs.SkillsRated, SkillsTarget)),
            (Parts.Interests, 0.15m, Ratio(inputs.Interests, InterestsTarget)),
            (Parts.AcademicYear, 0.15m, inputs.AcademicYearSet ? 1m : 0m),
            (Parts.HoursPerWeek, 0.15m, inputs.HoursPerWeekSet ? 1m : 0m),
            (Parts.Courses, 0.20m, Ratio(inputs.Courses, CoursesTarget)),
            (Parts.VerifiedSkills, 0.15m, Ratio(inputs.VerifiedSkills, VerifiedSkillsTarget)),
        ];

        var score = terms.Sum(t => t.Weight * t.Fill);
        var percentage = (int)Math.Round(score * 100m, MidpointRounding.AwayFromZero);
        var missing = terms.Where(t => t.Fill < 1m).Select(t => t.Part).ToList();

        return new Result(score, percentage, missing);
    }

    private static decimal Ratio(int count, int target) => Math.Clamp((decimal)Math.Max(count, 0) / target, 0m, 1m);
}
