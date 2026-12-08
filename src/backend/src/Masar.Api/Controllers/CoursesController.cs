using Masar.Api.Caching;
using Masar.Application.Courses.Queries.ListCourses;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.Api.Controllers;

/// <summary>Public faculty course catalogue (docs/07-api-contract.md §6).</summary>
[ApiController]
[Route("api/courses")]
[AllowAnonymous]
public class CoursesController(ISender mediator) : ControllerBase
{
    /// <summary>
    /// Every course, by academic year, term, then code; unplaced electives last.
    /// The ids are the <c>courseId</c>s <c>/api/profile/courses</c> accepts.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    [StrongETag]
    [ProducesResponseType<IReadOnlyList<CourseSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    public async Task<IReadOnlyList<CourseSummaryDto>> List(CancellationToken ct) =>
        await mediator.Send(new ListCoursesQuery(), ct);
}
