using FluentValidation;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using MediatR;
using ValidationException = Masar.Application.Common.Exceptions.ValidationException;

namespace Masar.Application.Assessments.Commands.SaveAssessmentAnswers;

/// <summary>
/// Saves some or all answers of an in-progress attempt; answering a question
/// again replaces the earlier answer. Someone else's attempt is a 404.
/// </summary>
public record SaveAssessmentAnswersCommand(
    Guid UserId,
    Guid AttemptId,
    IReadOnlyList<AssessmentAnswerInput>? Answers) : IRequest<SaveAssessmentAnswersResult>;

public sealed record SaveAssessmentAnswersResult(
    Guid AttemptId,
    int AnsweredCount,
    int QuestionCount,
    IReadOnlyList<AssessmentAnswerDto> Answers);

public class SaveAssessmentAnswersCommandValidator : AbstractValidator<SaveAssessmentAnswersCommand>
{
    public const int MaxAnswers = 50;

    public SaveAssessmentAnswersCommandValidator()
    {
        RuleFor(x => x.Answers)
            .NotEmpty()
            .Must(answers => answers!.Count <= MaxAnswers)
            .WithMessage($"At most {MaxAnswers} answers per request.")
            .Must(answers => answers!.Where(a => a is not null).Select(a => a.QuestionId).Distinct().Count()
                == answers!.Count(a => a is not null))
            .WithMessage("Each question may be answered only once per request.");

        RuleForEach(x => x.Answers).NotNull().ChildRules(answer =>
        {
            answer.RuleFor(a => a.QuestionId).GreaterThan(0);
            answer.RuleFor(a => a.Value).InclusiveBetween(AssessmentAttempt.MinScore, AssessmentAttempt.MaxScore);
        });
    }
}

public class SaveAssessmentAnswersCommandHandler(
    IStudentProfileRepository profiles,
    IAssessmentRepository attempts,
    ICatalogueReader catalogue,
    TimeProvider clock) : IRequestHandler<SaveAssessmentAnswersCommand, SaveAssessmentAnswersResult>
{
    public async Task<SaveAssessmentAnswersResult> Handle(SaveAssessmentAnswersCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        var attempt = await attempts.GetOwnedAsync(request.AttemptId, profile.Id, ct)
            ?? throw new NotFoundException("Assessment not found.");

        if (attempt.Status != AssessmentAttemptStatus.InProgress)
        {
            throw new ConflictException("This assessment is no longer in progress.");
        }

        var questionIds = (await catalogue.GetActiveQuestionsAsync(ct)).Select(q => q.Id).ToHashSet();
        var answers = request.Answers!;
        var unknown = answers
            .Select((answer, index) => (answer, index))
            .Where(x => !questionIds.Contains(x.answer.QuestionId))
            .Select(x => new ErrorDetail($"answers[{x.index}].questionId", "Unknown question."))
            .ToList();
        if (unknown.Count > 0)
        {
            throw new ValidationException(unknown);
        }

        foreach (var input in answers)
        {
            var isNew = attempt.Answers.All(a => a.QuestionId != input.QuestionId);
            var answer = attempt.Answer(input.QuestionId, (short)input.Value, now);
            if (isNew)
            {
                attempts.TrackNewAnswer(answer);
            }
        }

        await attempts.SaveChangesAsync(ct);

        var saved = attempt.AnswerDtos();
        return new SaveAssessmentAnswersResult(attempt.Id, saved.Count, questionIds.Count, saved);
    }
}
