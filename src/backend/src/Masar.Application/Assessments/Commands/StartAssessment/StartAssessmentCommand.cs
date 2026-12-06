using System.Net;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Application.Common.Models;
using Masar.Domain.Entities;
using MediatR;

namespace Masar.Application.Assessments.Commands.StartAssessment;

/// <summary>
/// Starts the 22-item career assessment, or resumes the student's
/// in-progress attempt with its saved answers (F-30: closing the browser
/// never loses answers).
/// </summary>
public record StartAssessmentCommand(Guid UserId) : IRequest<StartAssessmentResult>;

/// <param name="Created">False when an in-progress attempt was resumed.</param>
public sealed record StartAssessmentResult(bool Created, AssessmentAttemptDto Attempt);

public class StartAssessmentCommandHandler(
    IStudentProfileRepository profiles,
    IAssessmentRepository attempts,
    ICatalogueReader catalogue,
    TimeProvider clock) : IRequestHandler<StartAssessmentCommand, StartAssessmentResult>
{
    public async Task<StartAssessmentResult> Handle(StartAssessmentCommand request, CancellationToken ct)
    {
        var questions = await catalogue.GetActiveQuestionsAsync(ct);
        if (questions.Count == 0)
        {
            // The catalogue seed has not been loaded: nothing to ask.
            throw new ApiException(
                "DEPENDENCY_UNAVAILABLE",
                "The assessment is not available yet.",
                HttpStatusCode.ServiceUnavailable);
        }

        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        var attempt = await attempts.GetInProgressAsync(profile.Id, ct);
        var created = attempt is null;

        if (attempt is null)
        {
            attempt = AssessmentAttempt.Start(profile.Id, clock.GetUtcNow());
            attempts.Add(attempt);
            try
            {
                await attempts.SaveChangesAsync(ct);
            }
            catch (ConflictException)
            {
                // A parallel request started one first: resume that attempt.
                var winner = await attempts.GetInProgressAsync(profile.Id, ct);
                if (winner is null)
                {
                    throw;
                }

                attempt = winner;
                created = false;
            }
        }

        return new StartAssessmentResult(created, new AssessmentAttemptDto(
            attempt.Id,
            WireEnum.ToWire(attempt.Status),
            attempt.StartedAt,
            questions.Select(q => q.ToDto()).ToList(),
            attempt.AnswerDtos()));
    }
}
