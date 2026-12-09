using Masar.Application.Common.Interfaces;
using MediatR;

namespace Masar.Application.Courses.Queries.ListCourses;

/// <summary>
/// The faculty course catalogue (docs/07-api-contract.md §6): the ids
/// <c>/api/profile/courses</c> accepts, for the completed-courses input (§5.1).
/// </summary>
public record ListCoursesQuery : IRequest<IReadOnlyList<CourseSummaryDto>>;

/// <summary>A catalogue course. <c>term</c> 3 is the summer term; a null year or term is not yet placed in the plan.</summary>
public sealed record CourseSummaryDto(
    int Id,
    string Code,
    string Title,
    string? TitleAr,
    short CreditHours,
    short? AcademicYear,
    short? Term,
    bool IsElective);

public class ListCoursesQueryHandler(ICatalogueReader catalogue)
    : IRequestHandler<ListCoursesQuery, IReadOnlyList<CourseSummaryDto>>
{
    public async Task<IReadOnlyList<CourseSummaryDto>> Handle(ListCoursesQuery request, CancellationToken ct) =>
        (await catalogue.ListCoursesAsync(ct))
            .Select(c => new CourseSummaryDto(
                c.Id, c.Code, c.Title, c.TitleAr, c.CreditHours, c.AcademicYear, c.Term, c.IsElective))
            .ToList();
}
