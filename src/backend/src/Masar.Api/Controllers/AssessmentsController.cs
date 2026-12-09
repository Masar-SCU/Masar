using Masar.Api.Auth;
using Masar.Api.Contracts;
using Masar.Application.Assessments;
using Masar.Application.Assessments.Commands.SaveAssessmentAnswers;
using Masar.Application.Assessments.Commands.StartAssessment;
using Masar.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Masar.Api.Controllers;

/// <summary>The 22-item career assessment (docs/07-api-contract.md §7).</summary>
[ApiController]
[Route("api/assessments")]
[Authorize(Roles = nameof(UserRole.Student))]
public class AssessmentsController(ISender mediator) : ControllerBase
{
    /// <summary>
    /// Starts an attempt (201), or resumes the caller's in-progress one with
    /// its saved answers (200).
    /// </summary>
    [HttpPost]
    [ProducesResponseType<AssessmentAttemptDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<AssessmentAttemptDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Start(CancellationToken ct)
    {
        var result = await mediator.Send(new StartAssessmentCommand(User.GetUserId()), ct);
        return result.Created
            ? StatusCode(StatusCodes.Status201Created, result.Attempt)
            : Ok(result.Attempt);
    }

    /// <summary>Saves answers incrementally. Another student's attempt is a 404.</summary>
    [HttpPut("{id:guid}/answers")]
    [ProducesResponseType<SaveAssessmentAnswersResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<SaveAssessmentAnswersResult> SaveAnswers(
        Guid id,
        SaveAssessmentAnswersRequest request,
        CancellationToken ct) =>
        await mediator.Send(new SaveAssessmentAnswersCommand(User.GetUserId(), id, request.Answers), ct);
}
