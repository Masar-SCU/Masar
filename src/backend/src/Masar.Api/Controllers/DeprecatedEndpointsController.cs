using Masar.Application.Common.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.Api.Controllers;

/// <summary>
/// Retired v1 phase-based roadmap endpoints (OD-10, contract §8): every
/// method on /api/roadmap and below answers 410 Gone and points at the
/// successor. Anonymous on purpose — the answer reveals nothing.
/// </summary>
[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class DeprecatedEndpointsController : ControllerBase
{
    public const string RoadmapSuccessor = "/api/path";

    [Route("api/roadmap")]
    [Route("api/roadmap/{**rest}")]
    [AcceptVerbs("GET", "POST", "PUT", "PATCH", "DELETE")]
    public IActionResult Roadmap()
    {
        Response.Headers.Link = $"<{RoadmapSuccessor}>; rel=\"successor-version\"";
        throw new GoneException(
            $"The roadmap API has been retired. Use {RoadmapSuccessor} instead.");
    }
}
