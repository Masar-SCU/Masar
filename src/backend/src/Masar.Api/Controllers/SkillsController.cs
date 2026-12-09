using Masar.Api.Caching;
using Masar.Application.Common.Models;
using Masar.Application.Skills.Queries.SearchSkills;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.Api.Controllers;

/// <summary>Public skill catalogue (docs/07-api-contract.md §6).</summary>
[ApiController]
[Route("api/skills")]
[AllowAnonymous]
public class SkillsController(ISender mediator) : ControllerBase
{
    /// <summary>Searches canonical names and aliases, ignoring case: "Postgres" finds PostgreSQL.</summary>
    /// <param name="search">Text to look for in a skill's name or aliases.</param>
    /// <param name="category">language, framework, database, tooling, cloud, practice, theory or soft.</param>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">1–100, default 20.</param>
    /// <param name="ct">Cancellation token.</param>
    [HttpGet]
    [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
    [StrongETag]
    [ProducesResponseType<PagedResult<SkillSummaryDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    public async Task<PagedResult<SkillSummaryDto>> Search(
        [FromQuery] string? search,
        [FromQuery] string? category,
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PagedResult<SkillSummaryDto>.DefaultPageSize) =>
        await mediator.Send(new SearchSkillsQuery(search, category, page, pageSize), ct);
}
