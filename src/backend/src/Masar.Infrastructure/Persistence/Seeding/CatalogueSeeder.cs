using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Masar.Infrastructure.Persistence.Seeding;

public sealed record SeedReport(
    int SkillsAdded,
    int SkillsUpdated,
    int SkillsDeactivated,
    int AliasesAdded,
    int AliasesUpdated,
    int AliasesRemoved,
    int PrerequisitesAdded,
    int PrerequisitesUpdated,
    int PrerequisitesRemoved,
    int RelationsAdded,
    int RelationsUpdated,
    int RelationsRemoved,
    int CoursesAdded,
    int CoursesUpdated,
    int QuestionsAdded,
    int QuestionsUpdated,
    int QuestionsDeactivated)
{
    public bool NoChanges => GetType().GetProperties()
        .Where(p => p.PropertyType == typeof(int))
        .All(p => (int)p.GetValue(this)! == 0);
}

/// <summary>
/// Brings the catalogue tables in line with a snapshot. Running it twice
/// changes nothing the second time: rows are matched on slug or code, never
/// inserted blindly. Skills and questions dropped from the snapshot are
/// deactivated rather than deleted, because student data references them.
/// Aliases found at runtime by extraction are left alone.
/// </summary>
public sealed class CatalogueSeeder(MasarDbContext db, ILogger<CatalogueSeeder> logger)
{
    public async Task<SeedReport> SeedAsync(CatalogueSeed seed, CancellationToken ct = default)
    {
        var errors = CatalogueSeedValidator.Validate(seed);
        if (errors.Count > 0)
        {
            throw new InvalidDataException(
                $"Seed snapshot is invalid:{Environment.NewLine}  - " + string.Join($"{Environment.NewLine}  - ", errors));
        }

        // Several SaveChanges calls, one outcome: either the whole snapshot lands or none of it.
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(ct)
            : null;

        var (skillsAdded, skillsUpdated, skillsDeactivated, ids) = await SeedSkillsAsync(seed.Skills.Skills, ct);
        var (aliasesAdded, aliasesUpdated, aliasesRemoved) = await SeedAliasesAsync(seed.Skills.Skills, ids, ct);
        var (prereqAdded, prereqUpdated, prereqRemoved) = await SeedPrerequisitesAsync(seed.Skills.Skills, ids, ct);
        var (relAdded, relUpdated, relRemoved) = await SeedRelationsAsync(seed.Skills.Skills, ids, ct);
        var (coursesAdded, coursesUpdated) = await SeedCoursesAsync(seed.Courses.Courses, ct);
        var (questionsAdded, questionsUpdated, questionsDeactivated) =
            await SeedQuestionsAsync(seed.Assessment.Questions, ct);

        if (transaction is not null)
        {
            await transaction.CommitAsync(ct);
        }

        var report = new SeedReport(
            skillsAdded, skillsUpdated, skillsDeactivated,
            aliasesAdded, aliasesUpdated, aliasesRemoved,
            prereqAdded, prereqUpdated, prereqRemoved,
            relAdded, relUpdated, relRemoved,
            coursesAdded, coursesUpdated,
            questionsAdded, questionsUpdated, questionsDeactivated);

        logger.LogInformation("Catalogue seed applied: {Report}", report);
        return report;
    }

    private async Task<(int Added, int Updated, int Deactivated, Dictionary<string, int> Ids)> SeedSkillsAsync(
        IReadOnlyList<SkillSeed> seeds, CancellationToken ct)
    {
        var existing = await db.Skills.ToDictionaryAsync(s => s.Slug, StringComparer.Ordinal, ct);
        int added = 0, updated = 0, deactivated = 0;

        foreach (var seed in seeds)
        {
            var category = SeedEnum<SkillCategory>.Parse(seed.Category);
            if (existing.Remove(seed.Slug, out var skill))
            {
                updated += skill.Update(
                    seed.Name, category, seed.Description, seed.TypicalLearningHours, seed.Esco, seed.Onet) ? 1 : 0;
            }
            else
            {
                db.Skills.Add(Skill.Create(
                    seed.Slug, seed.Name, category, seed.Description, seed.TypicalLearningHours, seed.Esco, seed.Onet));
                added++;
            }
        }

        deactivated = existing.Values.Count(s => s.Deactivate());
        await db.SaveChangesAsync(ct);

        var ids = await db.Skills.ToDictionaryAsync(s => s.Slug, s => s.Id, StringComparer.Ordinal, ct);
        return (added, updated, deactivated, ids);
    }

    private async Task<(int Added, int Updated, int Removed)> SeedAliasesAsync(
        IReadOnlyList<SkillSeed> seeds, Dictionary<string, int> ids, CancellationToken ct)
    {
        var desired = seeds
            .SelectMany(s => (s.Aliases ?? []).Select(a => (SkillId: ids[s.Slug], a.Alias, Source: SeedEnum<AliasSource>.Parse(a.Source))))
            .ToDictionary(a => SkillAlias.Normalize(a.Alias), StringComparer.Ordinal);

        // A seeded alias outranks one extraction discovered: the extraction row
        // is replaced so the unique key can move to the curated skill.
        var existing = await db.SkillAliases.ToListAsync(ct);
        var keep = new Dictionary<string, SkillAlias>(StringComparer.Ordinal);
        var removed = 0;
        foreach (var alias in existing)
        {
            var key = SkillAlias.Normalize(alias.Alias);
            var wanted = desired.TryGetValue(key, out var target);
            if (wanted && target.SkillId == alias.SkillId)
            {
                keep[key] = alias;
            }
            else if (wanted || alias.Source != AliasSource.Extraction)
            {
                db.SkillAliases.Remove(alias);
                removed++;
            }
        }

        // Deletes go first so a moved alias never collides with itself.
        await db.SaveChangesAsync(ct);

        int added = 0, updated = 0;
        foreach (var (key, alias) in desired)
        {
            if (keep.TryGetValue(key, out var current))
            {
                updated += current.Update(alias.Alias, alias.Source) ? 1 : 0;
            }
            else
            {
                db.SkillAliases.Add(SkillAlias.Create(alias.SkillId, alias.Alias, alias.Source));
                added++;
            }
        }

        await db.SaveChangesAsync(ct);
        return (added, updated, removed);
    }

    private async Task<(int Added, int Updated, int Removed)> SeedPrerequisitesAsync(
        IReadOnlyList<SkillSeed> seeds, Dictionary<string, int> ids, CancellationToken ct)
    {
        var desired = seeds
            .SelectMany(s => (s.Prerequisites ?? []).Select(p => (
                Key: (ids[s.Slug], ids[p.Skill]),
                Strength: SeedEnum<PrerequisiteStrength>.Parse(p.Strength),
                MinLevel: p.MinLevel ?? SkillPrerequisite.DefaultMinLevel)))
            .ToDictionary(p => p.Key);

        var existing = await db.SkillPrerequisites.ToListAsync(ct);
        int added = 0, updated = 0, removed = 0;
        foreach (var edge in existing)
        {
            if (desired.Remove((edge.SkillId, edge.PrerequisiteSkillId), out var wanted))
            {
                updated += edge.Update(wanted.Strength, wanted.MinLevel) ? 1 : 0;
            }
            else
            {
                db.SkillPrerequisites.Remove(edge);
                removed++;
            }
        }

        foreach (var ((skillId, prerequisiteId), strength, minLevel) in desired.Values)
        {
            db.SkillPrerequisites.Add(SkillPrerequisite.Create(skillId, prerequisiteId, strength, minLevel));
            added++;
        }

        await db.SaveChangesAsync(ct);
        return (added, updated, removed);
    }

    private async Task<(int Added, int Updated, int Removed)> SeedRelationsAsync(
        IReadOnlyList<SkillSeed> seeds, Dictionary<string, int> ids, CancellationToken ct)
    {
        var desired = seeds
            .SelectMany(s => (s.Relations ?? []).Select(r => (
                Key: (ids[s.Slug], ids[r.Skill]),
                Kind: SeedEnum<SkillRelationKind>.Parse(r.Kind))))
            .ToDictionary(r => r.Key, r => r.Kind);

        var existing = await db.SkillRelations.ToListAsync(ct);
        int added = 0, updated = 0, removed = 0;
        foreach (var relation in existing)
        {
            if (desired.Remove((relation.SkillId, relation.RelatedSkillId), out var kind))
            {
                if (relation.Kind != kind)
                {
                    relation.ChangeKind(kind);
                    updated++;
                }
            }
            else
            {
                db.SkillRelations.Remove(relation);
                removed++;
            }
        }

        foreach (var ((skillId, relatedId), kind) in desired)
        {
            db.SkillRelations.Add(SkillRelation.Create(skillId, relatedId, kind));
            added++;
        }

        await db.SaveChangesAsync(ct);
        return (added, updated, removed);
    }

    private async Task<(int Added, int Updated)> SeedCoursesAsync(
        IReadOnlyList<CourseSeed> seeds, CancellationToken ct)
    {
        var existing = await db.Courses.ToDictionaryAsync(c => c.Code, StringComparer.Ordinal, ct);
        int added = 0, updated = 0;
        foreach (var seed in seeds)
        {
            if (existing.TryGetValue(Course.NormalizeCode(seed.Code), out var course))
            {
                updated += course.Update(seed.Title, seed.TitleAr, seed.CreditHours, seed.AcademicYear, seed.Term, seed.IsElective) ? 1 : 0;
            }
            else
            {
                db.Courses.Add(Course.Create(
                    seed.Code, seed.Title, seed.TitleAr, seed.CreditHours, seed.AcademicYear, seed.Term, seed.IsElective));
                added++;
            }
        }

        await db.SaveChangesAsync(ct);
        return (added, updated);
    }

    private async Task<(int Added, int Updated, int Deactivated)> SeedQuestionsAsync(
        IReadOnlyList<QuestionSeed> seeds, CancellationToken ct)
    {
        var existing = await db.AssessmentQuestions.ToDictionaryAsync(q => q.Code, StringComparer.Ordinal, ct);
        var wanted = seeds
            .Select((q, i) => (Seed: q, Code: q.Code.Trim().ToLowerInvariant(), Sequence: (short)(i + 1)))
            .ToList();

        // Sequence is unique among active items. Retire every item that is
        // leaving or moving first, so a reorder never collides mid-update.
        var deactivated = 0;
        var wantedCodes = wanted.ToDictionary(w => w.Code, w => w.Sequence, StringComparer.Ordinal);
        foreach (var question in existing.Values)
        {
            var stays = wantedCodes.TryGetValue(question.Code, out var sequence);
            if ((!stays || question.Sequence != sequence) && question.Deactivate() && !stays)
            {
                deactivated++;
            }
        }

        await db.SaveChangesAsync(ct);

        int added = 0, updated = 0;
        foreach (var (seed, code, sequence) in wanted)
        {
            var category = SeedEnum<AssessmentCategory>.Parse(seed.Category);
            if (existing.TryGetValue(code, out var question))
            {
                updated += question.Update(category, seed.Prompt, seed.MinLabel, seed.MaxLabel, sequence) ? 1 : 0;
            }
            else
            {
                db.AssessmentQuestions.Add(AssessmentQuestion.Create(
                    code, category, seed.Prompt, seed.MinLabel, seed.MaxLabel, sequence));
                added++;
            }
        }

        await db.SaveChangesAsync(ct);
        return (added, updated, deactivated);
    }
}
