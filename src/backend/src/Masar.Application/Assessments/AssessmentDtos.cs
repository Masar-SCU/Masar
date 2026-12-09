using Masar.Application.Common.Models;
using Masar.Domain.Entities;

namespace Masar.Application.Assessments;

/// <summary>An attempt with everything needed to render or resume it.</summary>
public sealed record AssessmentAttemptDto(
    Guid AttemptId,
    string Status,
    DateTimeOffset StartedAt,
    IReadOnlyList<AssessmentQuestionDto> Questions,
    IReadOnlyList<AssessmentAnswerDto> Answers);

/// <summary>A Likert item. <c>category</c>: interest | work_style | problem_type | career_intent.</summary>
public sealed record AssessmentQuestionDto(
    int Id,
    string Code,
    string Category,
    string Prompt,
    string MinLabel,
    string MaxLabel,
    int Sequence);

/// <summary>A saved answer; <c>value</c> is the Likert score 1–5.</summary>
public sealed record AssessmentAnswerDto(int QuestionId, int Value);

public sealed record AssessmentAnswerInput(int QuestionId, int Value);

internal static class AssessmentMapping
{
    public static AssessmentQuestionDto ToDto(this AssessmentQuestion question) => new(
        question.Id,
        question.Code,
        WireEnum.ToWire(question.Category),
        question.Prompt,
        question.MinLabel,
        question.MaxLabel,
        question.Sequence);

    public static List<AssessmentAnswerDto> AnswerDtos(this AssessmentAttempt attempt) =>
        attempt.Answers
            .OrderBy(a => a.QuestionId)
            .Select(a => new AssessmentAnswerDto(a.QuestionId, a.LikertScore))
            .ToList();
}
