using Masar.Application.Common.Models;
using Masar.Application.Skills.Queries.SearchSkills;
using Masar.Domain.Entities;
using Masar.Domain.Enums;

namespace Masar.Application.Common.Interfaces;

/// <summary>Read-only access to the shared catalogue: skills, courses and assessment items.</summary>
public interface ICatalogueReader
{
    /// <summary>
    /// Active skills whose canonical name or any alias contains
    /// <paramref name="search"/>, ignoring case. Exact matches come first.
    /// </summary>
    Task<PagedResult<SkillSummaryDto>> SearchSkillsAsync(
        string? search,
        SkillCategory? category,
        int page,
        int pageSize,
        CancellationToken ct = default);

    /// <summary>The skills with these ids, retired ones included.</summary>
    Task<Dictionary<int, Skill>> GetSkillsAsync(IEnumerable<int> ids, CancellationToken ct = default);

    /// <summary>
    /// Every course, by academic year, term, then code. Courses without a year
    /// or term (unplaced electives) come after the placed ones.
    /// </summary>
    Task<List<Course>> ListCoursesAsync(CancellationToken ct = default);

    Task<Dictionary<int, Course>> GetCoursesAsync(IEnumerable<int> ids, CancellationToken ct = default);

    /// <summary>The live questionnaire, in display order.</summary>
    Task<List<AssessmentQuestion>> GetActiveQuestionsAsync(CancellationToken ct = default);
}
