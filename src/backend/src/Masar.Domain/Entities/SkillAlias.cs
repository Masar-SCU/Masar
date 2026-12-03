using Masar.Domain.Enums;

namespace Masar.Domain.Entities;

/// <summary>
/// An alternative name for a skill ("Postgres" for PostgreSQL). Aliases are
/// the extraction pipeline's join key, unique case-insensitively.
/// </summary>
public class SkillAlias
{
    public int Id { get; private set; }
    public int SkillId { get; private set; }
    public string Alias { get; private set; } = default!;
    public AliasSource Source { get; private set; }

    private SkillAlias() { } // EF Core

    public static SkillAlias Create(int skillId, string alias, AliasSource source) =>
        string.IsNullOrWhiteSpace(alias)
            ? throw new ArgumentException("Alias is required.", nameof(alias))
            : new SkillAlias { SkillId = skillId, Alias = alias.Trim(), Source = source };

    /// <summary>The key aliases are unique on: matches the database's lower(trim(alias)).</summary>
    public static string Normalize(string alias) => alias.Trim().ToLowerInvariant();
}
