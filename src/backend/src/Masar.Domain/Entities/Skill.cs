using Masar.Domain.Enums;

namespace Masar.Domain.Entities;

/// <summary>
/// A canonical skill. <see cref="Slug"/> is the stable key used by seed files
/// and tests, so renaming <see cref="CanonicalName"/> never breaks a fixture.
/// </summary>
public class Skill
{
    public const int NameMaxLength = 100;
    public const int SlugMaxLength = 100;
    public const int DescriptionMaxLength = 1000;
    public const int EscoUriMaxLength = 200;
    public const int OnetReferenceMaxLength = 150;

    public int Id { get; private set; }
    public string CanonicalName { get; private set; } = default!;
    public string Slug { get; private set; } = default!;
    public SkillCategory Category { get; private set; }
    public string? Description { get; private set; }
    public short? TypicalLearningHours { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>ESCO v1.2 skill concept URI this skill corresponds to, when there is a close one.</summary>
    public string? EscoUri { get; private set; }

    /// <summary>
    /// The O*NET 29.0 Technology Skills example name (e.g. "PostgreSQL") or
    /// Content Model element ID (e.g. "2.B.3.e") this skill corresponds to.
    /// </summary>
    public string? OnetReference { get; private set; }

    private Skill() { } // EF Core

    public static Skill Create(
        string slug,
        string canonicalName,
        SkillCategory category,
        string? description,
        short? typicalLearningHours,
        string? escoUri = null,
        string? onetReference = null)
    {
        var skill = new Skill { Slug = Required(slug, nameof(slug)).ToLowerInvariant() };
        skill.Update(canonicalName, category, description, typicalLearningHours, escoUri, onetReference);
        return skill;
    }

    /// <summary>Applies catalogue data and reactivates the skill. Returns true if anything changed.</summary>
    public bool Update(
        string canonicalName,
        SkillCategory category,
        string? description,
        short? typicalLearningHours,
        string? escoUri = null,
        string? onetReference = null)
    {
        if (typicalLearningHours is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(typicalLearningHours), "Must be positive.");
        }

        canonicalName = Required(canonicalName, nameof(canonicalName));
        description = Optional(description);
        escoUri = Optional(escoUri);
        onetReference = Optional(onetReference);

        var changed = CanonicalName != canonicalName
            || Category != category
            || Description != description
            || TypicalLearningHours != typicalLearningHours
            || EscoUri != escoUri
            || OnetReference != onetReference
            || !IsActive;

        CanonicalName = canonicalName;
        Category = category;
        Description = description;
        TypicalLearningHours = typicalLearningHours;
        EscoUri = escoUri;
        OnetReference = onetReference;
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

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Required(string value, string paramName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Value is required.", paramName)
            : value.Trim();
}
