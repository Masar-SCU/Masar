using System.Text.Json;
using System.Text.Json.Serialization;

namespace Masar.Infrastructure.Persistence.Seeding;

// Shapes of the frozen v1 snapshot files in /seed. See seed/README.md.

public sealed record SkillsSeedFile(string Version, SeedSources? Sources, IReadOnlyList<SkillSeed> Skills);

/// <summary>Taxonomy releases the mappings were made against (docs/04-data-model.md §9).</summary>
public sealed record SeedSources(string Onet, string Esco);

public sealed record SkillSeed(
    string Slug,
    string Name,
    string Category,
    string? Description,
    short? TypicalLearningHours,
    IReadOnlyList<AliasSeed>? Aliases,
    IReadOnlyList<PrerequisiteSeed>? Prerequisites,
    IReadOnlyList<RelationSeed>? Relations,
    string? Esco = null,
    string? Onet = null);

public sealed record AliasSeed(string Alias, string Source);

/// <summary>The enclosing skill requires <see cref="Skill"/> (a slug).</summary>
public sealed record PrerequisiteSeed(string Skill, string Strength, short? MinLevel);

/// <summary>The enclosing skill relates to <see cref="Skill"/> (a slug).</summary>
public sealed record RelationSeed(string Skill, string Kind);

public sealed record CoursesSeedFile(string Version, IReadOnlyList<CourseSeed> Courses);

public sealed record CourseSeed(
    string Code,
    string Title,
    string? TitleAr,
    short CreditHours,
    short? AcademicYear,
    short? Term,
    bool IsElective);

/// <summary>Questions are shown in file order: the array position is the sequence.</summary>
public sealed record AssessmentSeedFile(string Version, IReadOnlyList<QuestionSeed> Questions);

public sealed record QuestionSeed(string Code, string Category, string Prompt, string MinLabel, string MaxLabel);

public sealed record CatalogueSeed(SkillsSeedFile Skills, CoursesSeedFile Courses, AssessmentSeedFile Assessment)
{
    public const string SkillsFile = "skills.v1.json";
    public const string CoursesFile = "courses.v1.json";
    public const string AssessmentFile = "assessment-questions.v1.json";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    public static async Task<CatalogueSeed> LoadAsync(string directory, CancellationToken ct = default) => new(
        await ReadAsync<SkillsSeedFile>(directory, SkillsFile, ct),
        await ReadAsync<CoursesSeedFile>(directory, CoursesFile, ct),
        await ReadAsync<AssessmentSeedFile>(directory, AssessmentFile, ct));

    /// <summary>
    /// Finds the repository's seed/ folder by walking up from
    /// <paramref name="start"/>, the same way Program.cs finds .env.
    /// </summary>
    public static string? FindDirectory(string start)
    {
        for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "seed");
            if (File.Exists(Path.Combine(candidate, SkillsFile)))
            {
                return candidate;
            }
        }

        return null;
    }

    private static async Task<T> ReadAsync<T>(string directory, string file, CancellationToken ct)
    {
        var path = Path.Combine(directory, file);
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<T>(stream, Json, ct)
            ?? throw new InvalidDataException($"{file} is empty.");
    }
}
