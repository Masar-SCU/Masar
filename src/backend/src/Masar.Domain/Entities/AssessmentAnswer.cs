namespace Masar.Domain.Entities;

public class AssessmentAnswer
{
    public Guid Id { get; private set; }
    public Guid AttemptId { get; private set; }
    public int QuestionId { get; private set; }
    public short LikertScore { get; private set; }
    public DateTimeOffset AnsweredAt { get; private set; }

    private AssessmentAnswer() { } // EF Core

    internal static AssessmentAnswer Create(Guid attemptId, int questionId, short likertScore, DateTimeOffset now) =>
        new()
        {
            Id = Guid.NewGuid(),
            AttemptId = attemptId,
            QuestionId = questionId,
            LikertScore = likertScore,
            AnsweredAt = now,
        };

    internal void Change(short likertScore, DateTimeOffset now)
    {
        LikertScore = likertScore;
        AnsweredAt = now;
    }
}
