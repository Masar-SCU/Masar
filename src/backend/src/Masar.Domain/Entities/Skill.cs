using Masar.Domain.Enums;

namespace Masar.Domain.Entities;

/// <summary>
/// A canonical skill. <see cref="Slug"/> is the stable key used by seed files
/// and tests, so renaming <see cref="CanonicalName"/> never breaks a fixture.
/// </summary>
public class Skill
{
    public int Id { get; private set; }
    public string CanonicalName { get; private set; } = default!;
    public string Slug { get; private set; } = default!;
    public SkillCategory Category { get; private set; }
    public string? Description { get; private set; }
    public short? TypicalLearningHours { get; private set; }
    public bool IsActive { get; private set; }

    private Skill() { } // EF Core

    public static Skill Create(
        string slug,
        string canonicalName,
        SkillCategory category,
        string? description,
        short? typicalLearningHours)
    {
        var skill = new Skill { Slug = Required(slug, nameof(slug)).ToLowerInvariant() };
        skill.Update(canonicalName, category, description, typicalLearningHours);
        return skill;
    }

    /// <summary>Applies catalogue data and reactivates the skill. Returns true if anything changed.</summary>
    public bool Update(
        string canonicalName,
        SkillCategory category,
        string? description,
        short? typicalLearningHours)
    {
        if (typicalLearningHours is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(typicalLearningHours), "Must be positive.");
        }

        canonicalName = Required(canonicalName, nameof(canonicalName));
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        var changed = CanonicalName != canonicalName
            || Category != category
            || Description != description
            || TypicalLearningHours != typicalLearningHours
            || !IsActive;

        CanonicalName = canonicalName;
        Category = category;
        Description = description;
        TypicalLearningHours = typicalLearningHours;
        IsActive = true;
        return changed;
    }

    /// <summary>
    /// Retires a skill without deleting it: student claims and requirements
    /// that reference it stay intact.
    /// </summary>
    public bool Deactivate()
    {
        if (!IsActive)
        {
            return false;
        }

        IsActive = false;
        return true;
    }

    private static string Required(string value, string paramName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Value is required.", paramName)
            : value.Trim();
}
