using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pgvector;

namespace Masar.Infrastructure.Persistence.Configurations;

internal static class ModelBuilderExtensions
{
    /// <summary>
    /// Stores an enum as its snake_case name ('part_of', 'in_progress') and adds
    /// a CHECK constraint listing exactly those values, so the database rejects
    /// anything the domain cannot represent.
    /// </summary>
    public static PropertyBuilder<TEnum> HasEnumCheck<TEntity, TEnum>(
        this EntityTypeBuilder<TEntity> builder,
        Expression<Func<TEntity, TEnum>> property,
        string table)
        where TEntity : class
        where TEnum : struct, Enum
    {
        var values = Enum.GetValues<TEnum>().ToDictionary(v => v, v => ToSnake(v.ToString()));
        var byName = values.ToDictionary(kv => kv.Value, kv => kv.Key);

        var propertyBuilder = builder.Property(property)
            .HasConversion(v => values[v], s => byName[s])
            .HasMaxLength(values.Values.Max(v => v.Length))
            .IsRequired();

        var column = propertyBuilder.Metadata.Name;
        var allowed = string.Join(", ", values.Values.Select(v => $"'{v}'"));
        builder.ToTable(table, t => t.HasCheckConstraint(
            $"ck_{table}_{ToSnake(column)}",
            $"\"{column}\" IN ({allowed})"));

        return propertyBuilder;
    }

    /// <summary>Adds CHECK (column BETWEEN min AND max).</summary>
    public static void HasRangeCheck<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        string table,
        string column,
        int min,
        int max)
        where TEntity : class =>
        builder.ToTable(table, t => t.HasCheckConstraint(
            $"ck_{table}_{ToSnake(column)}",
            $"\"{column}\" BETWEEN {min} AND {max}"));

    /// <summary>
    /// Adds a stored generated column lower(trim(source)) with a unique index:
    /// the case-insensitive uniqueness rule from F-13. A generated column keeps
    /// the rule in the EF model, which an expression index would not.
    /// </summary>
    public static void HasNormalizedUniqueKey<TEntity>(
        this EntityTypeBuilder<TEntity> builder,
        string sourceColumn,
        string normalizedColumn,
        int maxLength)
        where TEntity : class
    {
        builder.Property<string?>(normalizedColumn)
            .HasMaxLength(maxLength)
            .HasComputedColumnSql($"lower(trim(\"{sourceColumn}\"))", stored: true);
        builder.HasIndex(normalizedColumn).IsUnique();
    }

    /// <summary>
    /// Maps a domain float[] to a pgvector column, keeping the Domain free of
    /// the Pgvector dependency.
    /// </summary>
    public static PropertyBuilder<float[]> HasEmbeddingConversion(
        this PropertyBuilder<float[]> builder,
        int dimensions) =>
        builder
            .HasColumnType($"vector({dimensions})")
            .HasConversion(
                v => new Vector(v),
                v => v.ToArray(),
                new ValueComparer<float[]>(
                    (a, b) => a == b || (a != null && b != null && a.SequenceEqual(b)),
                    v => v.Aggregate(0, (hash, x) => HashCode.Combine(hash, x)),
                    v => v.ToArray()))
            .IsRequired();

    internal static string ToSnake(string name) => JsonNamingPolicy.SnakeCaseLower.ConvertName(name);
}
