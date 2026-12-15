using System.Text.RegularExpressions;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Masar.Domain.Services;

namespace Masar.Infrastructure.Persistence.Seeding;

/// <summary>
/// Checks a snapshot as a whole before anything is written, and reports every
/// problem at once so a broken seed file is fixed in one pass.
/// </summary>
public static partial class CatalogueSeedValidator
{
    /// <summary>Items per section of the canonical questionnaire (docs/05-features-mvp.md §5.3).</summary>
    public static readonly IReadOnlyDictionary<AssessmentCategory, int> QuestionsPerCategory =
        new Dictionary<AssessmentCategory, int>
        {
            [AssessmentCategory.Interest] = 8,
            [AssessmentCategory.WorkStyle] = 4,
            [AssessmentCategory.ProblemType] = 7,
            [AssessmentCategory.CareerIntent] = 3,
        };

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    public static IReadOnlyList<string> Validate(CatalogueSeed seed)
    {
        var errors = new List<string>();
        ValidateSkills(seed.Skills.Skills, errors);
        ValidateCourses(seed.Courses.Courses, errors);
        ValidateQuestions(seed.Assessment.Questions, errors);
        return errors;
    }

    private static void ValidateSkills(IReadOnlyList<SkillSeed> skills, List<string> errors)
    {
        // The seeder deactivates every skill the snapshot omits, so an empty
        // list would wipe the catalogue rather than leave it alone.
        if (skills is null || skills.Count == 0)
        {
            errors.Add("The skills snapshot lists no skills; refusing to deactivate the whole catalogue.");
            return;
        }

        var slugs = new HashSet<string>(StringComparer.Ordinal);
        var names = new Dictionary<string, string>(StringComparer.Ordinal); // normalized name -> slug
        foreach (var skill in skills)
        {
            // JSON can leave "non-nullable" strings null; treat that as invalid.
            var slug = skill.Slug ?? string.Empty;
            if (!SlugPattern().IsMatch(slug))
            {
                errors.Add($"Skill slug '{skill.Slug}' must be lowercase kebab-case.");
            }
            else if (!slugs.Add(slug))
            {
                errors.Add($"Skill slug '{skill.Slug}' is duplicated.");
            }

            CheckLength(errors, $"Skill '{slug}' slug", skill.Slug, Skill.SlugMaxLength);
            CheckLength(errors, $"Skill '{slug}' name", skill.Name, Skill.NameMaxLength);
            CheckLength(errors, $"Skill '{slug}' description", skill.Description, Skill.DescriptionMaxLength);

            if (string.IsNullOrWhiteSpace(skill.Name))
            {
                errors.Add($"Skill '{skill.Slug}' has no name.");
            }
            else if (!names.TryAdd(SkillAlias.Normalize(skill.Name), slug))
            {
                errors.Add($"Skill name '{skill.Name}' is used by more than one skill.");
            }

            if (!SeedEnum<SkillCategory>.TryParse(skill.Category, out _))
            {
                errors.Add($"Skill '{skill.Slug}' category '{skill.Category}' is not one of {SeedEnum<SkillCategory>.Allowed}.");
            }

            if (skill.TypicalLearningHours is <= 0)
            {
                errors.Add($"Skill '{skill.Slug}' typicalLearningHours must be positive.");
            }
        }

        CheckSourceReferences(skills, errors);

        var aliases = new Dictionary<string, string>(StringComparer.Ordinal); // normalized alias -> slug
        var edges = new List<(string Skill, string Prerequisite)>();
        foreach (var skill in skills)
        {
            foreach (var alias in skill.Aliases ?? [])
            {
                var key = SkillAlias.Normalize(alias.Alias ?? string.Empty);
                if (key.Length == 0)
                {
                    errors.Add($"Skill '{skill.Slug}' has an empty alias.");
                    continue;
                }

                CheckLength(errors, $"Alias '{alias.Alias}' of '{skill.Slug}'", alias.Alias, SkillAlias.AliasMaxLength);

                if (!SeedEnum<AliasSource>.TryParse(alias.Source, out var source) || source == AliasSource.Extraction)
                {
                    errors.Add($"Alias '{alias.Alias}' source '{alias.Source}' must be manual, onet or esco.");
                }

                if (names.TryGetValue(key, out var owner))
                {
                    errors.Add(owner == skill.Slug
                        ? $"Alias '{alias.Alias}' repeats the canonical name of '{skill.Slug}'."
                        : $"Alias '{alias.Alias}' of '{skill.Slug}' is the canonical name of '{owner}'.");
                }
                else if (!aliases.TryAdd(key, skill.Slug))
                {
                    errors.Add($"Alias '{alias.Alias}' of '{skill.Slug}' is already an alias of '{aliases[key]}'.");
                }
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var prerequisite in skill.Prerequisites ?? [])
            {
                if (!CheckTarget(skill.Slug, prerequisite.Skill, "prerequisite", slugs, seen, errors))
                {
                    continue;
                }

                if (!SeedEnum<PrerequisiteStrength>.TryParse(prerequisite.Strength, out _))
                {
                    errors.Add($"Prerequisite {skill.Slug} -> {prerequisite.Skill} strength must be hard or soft.");
                }

                if (prerequisite.MinLevel is < 1 or > 5)
                {
                    errors.Add($"Prerequisite {skill.Slug} -> {prerequisite.Skill} minLevel must be between 1 and 5.");
                }

                edges.Add((skill.Slug, prerequisite.Skill));
            }

            seen.Clear();
            foreach (var relation in skill.Relations ?? [])
            {
                if (CheckTarget(skill.Slug, relation.Skill, "relation", slugs, seen, errors)
                    && !SeedEnum<SkillRelationKind>.TryParse(relation.Kind, out _))
                {
                    errors.Add($"Relation {skill.Slug} -> {relation.Skill} kind must be one of {SeedEnum<SkillRelationKind>.Allowed}.");
                }
            }
        }

        // Only meaningful once every edge points at a real, unique skill.
        if (errors.Count == 0)
        {
            var sorted = PrerequisiteGraph.Sort(slugs, edges);
            if (!sorted.IsAcyclic)
            {
                errors.Add($"Prerequisite cycle: {string.Join(" -> ", sorted.Cycle ?? [])}.");
            }
        }
    }

    public const string EscoSkillPrefix = "http://data.europa.eu/esco/skill/";

    /// <summary>
    /// A taxonomy concept maps to at most one skill; two skills claiming the same
    /// ESCO URI or O*NET reference means one of the mappings is wrong.
    /// </summary>
    private static void CheckSourceReferences(IReadOnlyList<SkillSeed> skills, List<string> errors)
    {
        var esco = new Dictionary<string, string>(StringComparer.Ordinal);
        var onet = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var skill in skills)
        {
            if (skill.Esco is { } uri)
            {
                if (!uri.StartsWith(EscoSkillPrefix, StringComparison.Ordinal) || uri.Length > 200)
                {
                    errors.Add($"Skill '{skill.Slug}' esco '{uri}' must be an ESCO skill URI ({EscoSkillPrefix}...).");
                }
                else if (!esco.TryAdd(uri, skill.Slug))
                {
                    errors.Add($"Skill '{skill.Slug}' esco '{uri}' is already mapped to '{esco[uri]}'.");
                }
            }

            if (skill.Onet is { } reference)
            {
                if (string.IsNullOrWhiteSpace(reference) || reference.Length > 150)
                {
                    errors.Add($"Skill '{skill.Slug}' onet reference must be 1-150 characters.");
                }
                else if (!onet.TryAdd(reference.Trim(), skill.Slug))
                {
                    errors.Add($"Skill '{skill.Slug}' onet '{reference}' is already mapped to '{onet[reference.Trim()]}'.");
                }
            }
        }
    }

    // Field checks mirror the domain guards and column lengths, so a bad value is
    // reported with the rest instead of surfacing later as an exception mid-seed.

    private static void CheckRequired(List<string> errors, string what, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{what} is required.");
        }
    }

    private static void CheckLength(List<string> errors, string what, string? value, int maxLength)
    {
        if (value is not null && value.Trim().Length > maxLength)
        {
            errors.Add($"{what} is longer than {maxLength} characters.");
        }
    }

    private static void CheckRange(List<string> errors, string what, int? value, int min, int max)
    {
        if (value is { } v && (v < min || v > max))
        {
            errors.Add($"{what} must be between {min} and {max}, found {v}.");
        }
    }

    private static bool CheckTarget(
        string from, string? to, string what, HashSet<string> slugs, HashSet<string> seen, List<string> errors)
    {
        if (to is null || !slugs.Contains(to))
        {
            errors.Add($"Skill '{from}' {what} '{to}' is not a known skill slug.");
            return false;
        }

        if (to == from)
        {
            errors.Add($"Skill '{from}' lists itself as a {what}.");
            return false;
        }

        if (!seen.Add(to))
        {
            errors.Add($"Skill '{from}' lists {what} '{to}' twice.");
            return false;
        }

        return true;
    }

    private static void ValidateCourses(IReadOnlyList<CourseSeed> courses, List<string> errors)
    {
        var codes = new HashSet<string>(StringComparer.Ordinal);

        // CSD445 and CSD-445 are distinct rows to the database but the same
        // course to a student, so codes must also differ in a letter or digit.
        var bareCodes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var course in courses)
        {
            if (string.IsNullOrWhiteSpace(course.Code))
            {
                errors.Add("A course has no code.");
            }
            else if (!codes.Add(Course.NormalizeCode(course.Code)))
            {
                errors.Add($"Course code '{course.Code}' is duplicated.");
            }
            else if (!bareCodes.TryAdd(BareCode(course.Code), course.Code))
            {
                errors.Add(
                    $"Course codes '{bareCodes[BareCode(course.Code)]}' and '{course.Code}' differ only in punctuation.");
            }
            else
            {
                CheckLength(errors, $"Course '{course.Code}' code", Course.NormalizeCode(course.Code), Course.CodeMaxLength);
            }

            var what = $"Course '{course.Code}'";
            CheckRequired(errors, $"{what} title", course.Title);
            CheckLength(errors, $"{what} title", course.Title, Course.TitleMaxLength);
            CheckLength(errors, $"{what} titleAr", course.TitleAr, Course.TitleMaxLength);
            CheckRange(errors, $"{what} creditHours", course.CreditHours, 0, Course.MaxCreditHours);
            CheckRange(errors, $"{what} academicYear", course.AcademicYear, 1, 5);
            CheckRange(errors, $"{what} term", course.Term, 1, 3);
        }
    }

    private static string BareCode(string code) =>
        string.Concat(code.Where(char.IsLetterOrDigit)).ToUpperInvariant();

    private static void ValidateQuestions(IReadOnlyList<QuestionSeed> questions, List<string> errors)
    {
        var codes = new HashSet<string>(StringComparer.Ordinal);
        var counts = new Dictionary<AssessmentCategory, int>();
        foreach (var question in questions)
        {
            if (string.IsNullOrWhiteSpace(question.Code) || !codes.Add(question.Code.Trim().ToLowerInvariant()))
            {
                errors.Add($"Assessment question code '{question.Code}' is missing or duplicated.");
            }

            var what = $"Question '{question.Code}'";
            CheckLength(errors, $"{what} code", question.Code, AssessmentQuestion.CodeMaxLength);
            CheckRequired(errors, $"{what} prompt", question.Prompt);
            CheckLength(errors, $"{what} prompt", question.Prompt, AssessmentQuestion.PromptMaxLength);
            CheckRequired(errors, $"{what} minLabel", question.MinLabel);
            CheckLength(errors, $"{what} minLabel", question.MinLabel, AssessmentQuestion.LabelMaxLength);
            CheckRequired(errors, $"{what} maxLabel", question.MaxLabel);
            CheckLength(errors, $"{what} maxLabel", question.MaxLabel, AssessmentQuestion.LabelMaxLength);

            if (SeedEnum<AssessmentCategory>.TryParse(question.Category, out var category))
            {
                counts[category] = counts.GetValueOrDefault(category) + 1;
            }
            else
            {
                errors.Add($"Question '{question.Code}' category '{question.Category}' is not one of {SeedEnum<AssessmentCategory>.Allowed}.");
            }
        }

        foreach (var (category, expected) in QuestionsPerCategory)
        {
            var actual = counts.GetValueOrDefault(category);
            if (actual != expected)
            {
                errors.Add($"Assessment needs {expected} {SeedEnum<AssessmentCategory>.Name(category)} questions, found {actual}.");
            }
        }
    }
}
