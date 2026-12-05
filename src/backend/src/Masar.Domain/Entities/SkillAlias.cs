using Masar.Domain.Enums;

namespace Masar.Domain.Entities;

/// <summary>
/// An alternative name for a skill ("Postgres" for PostgreSQL). Aliases are
/// the extraction pipeline's join key, unique case-insensitively.
/// </summary>
public class SkillAlias
{
    public const int AliasMaxLength = 100;

    public int Id { get; private set; }
    public int SkillId { get; private set; }
    public string Alias { get; private set; } = default!;
    public AliasSource Source { get; private set; }

    private SkillAlias() { } // EF Core

    public static SkillAlias Create(int skillId, string alias, AliasSource source) =>
        string.IsNullOrWhiteSpace(alias)
            ? throw new ArgumentException("Alias is required.", nameof(alias))
            : new SkillAlias { SkillId = skillId, Alias = alias.Trim(), Source = source };

    /// <summary>Changes spelling or source; the normalized key must stay the same.</summary>
    public bool Update(string alias, AliasSource source)
    {
        if (Normalize(alias) != Normalize(Alias))
        {
            throw new ArgumentException("Only casing or spacing may change; add a new alias instead.", nameof(alias));
        }

        alias = alias.Trim();
        var changed = Alias != alias || Source != source;
        Alias = alias;
        Source = source;
        return changed;
    }

    /// <summary>The key aliases are unique on: matches the database's lower(trim(alias)).</summary>
    public static string Normalize(string alias) => alias.Trim().ToLowerInvariant();
}
