using Masar.Application.Common.Interfaces;
using Masar.Application.Common.Models;
using Masar.Application.Skills.Queries.SearchSkills;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Masar.Infrastructure.Persistence.Repositories;

public class CatalogueReader(MasarDbContext context) : ICatalogueReader
{
    public async Task<PagedResult<SkillSummaryDto>> SearchSkillsAsync(
        string? search,
        SkillCategory? category,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var skills = context.Skills.AsNoTracking().Where(s => s.IsActive);
        var aliases = context.SkillAliases.AsNoTracking();

        if (category is { } wanted)
        {
            skills = skills.Where(s => s.Category == wanted);
        }

        IOrderedQueryable<Skill> ordered;
        if (search is null)
        {
            ordered = skills.OrderBy(s => s.CanonicalName);
        }
        else
        {
            // lower() on both sides: the same rule as the lower(trim()) unique keys.
            var term = search.Trim().ToLowerInvariant();
            skills = skills.Where(s =>
                s.CanonicalName.ToLower().Contains(term)
                || aliases.Any(a => a.SkillId == s.Id && a.Alias.ToLower().Contains(term)));

            // Exact name or alias first, then prefixes, then other substrings.
            ordered = skills
                .OrderBy(s =>
                    s.CanonicalName.ToLower() == term || aliases.Any(a => a.SkillId == s.Id && a.Alias.ToLower() == term)
                        ? 0
                        : s.CanonicalName.ToLower().StartsWith(term) ? 1 : 2)
                .ThenBy(s => s.CanonicalName);
        }

        var total = await skills.CountAsync(ct);
        var items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        var ids = items.Select(s => s.Id).ToList();
        var aliasesBySkill = (await aliases.Where(a => ids.Contains(a.SkillId)).ToListAsync(ct))
            .ToLookup(a => a.SkillId, a => a.Alias);

        var dtos = items
            .Select(s => new SkillSummaryDto(
                s.Id,
                s.Slug,
                s.CanonicalName,
                WireEnum.ToWire(s.Category),
                s.Description,
                s.TypicalLearningHours,
                aliasesBySkill[s.Id].Order(StringComparer.OrdinalIgnoreCase).ToList()))
            .ToList();

        return new PagedResult<SkillSummaryDto>(dtos, page, pageSize, total);
    }

    public async Task<Dictionary<int, Skill>> GetSkillsAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var wanted = ids.Distinct().ToList();
        return await context.Skills.AsNoTracking().Where(s => wanted.Contains(s.Id)).ToDictionaryAsync(s => s.Id, ct);
    }

    // Sorted here, not in SQL: the order must not depend on the database's
    // collation (en_US ignores the hyphen in "CSD-445"; ordinal does not) or
    // on where the provider puts nulls. The catalogue is a few dozen rows.
    public async Task<List<Course>> ListCoursesAsync(CancellationToken ct = default) =>
        (await context.Courses.AsNoTracking().ToListAsync(ct))
            .OrderBy(c => c.AcademicYear is null)
            .ThenBy(c => c.AcademicYear)
            .ThenBy(c => c.Term is null)
            .ThenBy(c => c.Term)
            .ThenBy(c => CourseCodeSortKey(c.Code), StringComparer.Ordinal)
            .ThenBy(c => c.Code, StringComparer.Ordinal)
            .ToList();

    /// <summary>The code without punctuation, so "CSD-445" sorts between CSD444 and CSD447.</summary>
    internal static string CourseCodeSortKey(string code) => string.Concat(code.Where(char.IsLetterOrDigit));

    public async Task<Dictionary<int, Course>> GetCoursesAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var wanted = ids.Distinct().ToList();
        return await context.Courses.AsNoTracking().Where(c => wanted.Contains(c.Id)).ToDictionaryAsync(c => c.Id, ct);
    }

    public Task<List<AssessmentQuestion>> GetActiveQuestionsAsync(CancellationToken ct = default) =>
        context.AssessmentQuestions.AsNoTracking().Where(q => q.IsActive).OrderBy(q => q.Sequence).ToListAsync(ct);
}
