using Masar.Domain.Common;

namespace Masar.Domain.Services;

/// <summary>
/// Derived mastery of one skill: integer level L(s) (gap analysis) and continuous level c(s)
/// (readiness). Matches <c>v_effective_level.effective_level</c> / <c>continuous_level</c>.
/// </summary>
public sealed record SkillMastery
{
    public SkillMastery(int level, decimal continuous)
    {
        if (level < Proficiency.Min || level > Proficiency.Max)
            throw new ArgumentOutOfRangeException(nameof(level), level, "Level must be on the 0–5 proficiency scale (D1).");
        if (continuous < level || continuous > Math.Min(Proficiency.Max, level + 1))
            throw new ArgumentOutOfRangeException(nameof(continuous), continuous,
                "Continuous level must satisfy L <= c(s) <= min(5, L + 1).");
        Level = level;
        Continuous = continuous;
    }

    public int Level { get; }
    public decimal Continuous { get; }

    /// <summary>No progress at all (skill absent from the student's progress rows).</summary>
    public static SkillMastery None { get; } = new(0, 0m);
}
