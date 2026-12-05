using Masar.Domain.Enums;

namespace Masar.Domain.Entities;

public class AssessmentAttempt
{
    public const short MinScore = 1;
    public const short MaxScore = 5;

    private readonly List<AssessmentAnswer> _answers = [];

    public Guid Id { get; private set; }
    public Guid ProfileId { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public AssessmentAttemptStatus Status { get; private set; }

    public IReadOnlyCollection<AssessmentAnswer> Answers => _answers.AsReadOnly();

    private AssessmentAttempt() { } // EF Core

    public static AssessmentAttempt Start(Guid profileId, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        ProfileId = profileId,
        StartedAt = now,
        Status = AssessmentAttemptStatus.InProgress,
    };

    /// <summary>Records or replaces the answer to one question; answers save incrementally.</summary>
    public AssessmentAnswer Answer(int questionId, short likertScore, DateTimeOffset now)
    {
        EnsureInProgress();
        if (likertScore is < MinScore or > MaxScore)
        {
            throw new ArgumentOutOfRangeException(
                nameof(likertScore), likertScore, $"Must be between {MinScore} and {MaxScore}.");
        }

        var existing = _answers.FirstOrDefault(a => a.QuestionId == questionId);
        if (existing is not null)
        {
            existing.Change(likertScore, now);
            return existing;
        }

        var answer = AssessmentAnswer.Create(Id, questionId, likertScore, now);
        _answers.Add(answer);
        return answer;
    }

    public void Complete(DateTimeOffset now)
    {
        EnsureInProgress();
        Status = AssessmentAttemptStatus.Completed;
        CompletedAt = now;
    }

    public void Abandon()
    {
        EnsureInProgress();
        Status = AssessmentAttemptStatus.Abandoned;
    }

    private void EnsureInProgress()
    {
        if (Status != AssessmentAttemptStatus.InProgress)
        {
            throw new InvalidOperationException($"The attempt is {Status}, not in progress.");
        }
    }
}
