using FluentAssertions;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Xunit;

namespace Masar.Domain.Tests.Entities;

public class AssessmentAttemptTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Answer_TwiceForOneQuestion_ReplacesTheScore()
    {
        var attempt = AssessmentAttempt.Start(Guid.NewGuid(), Now);

        attempt.Answer(7, 2, Now);
        attempt.Answer(7, 5, Now.AddMinutes(1));

        attempt.Answers.Should().ContainSingle().Which.LikertScore.Should().Be(5);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Answer_RejectsScoresOutsideOneToFive(short score)
    {
        var attempt = AssessmentAttempt.Start(Guid.NewGuid(), Now);

        var act = () => attempt.Answer(1, score, Now);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Complete_ClosesTheAttemptToFurtherAnswers()
    {
        var attempt = AssessmentAttempt.Start(Guid.NewGuid(), Now);
        attempt.Complete(Now);

        var act = () => attempt.Answer(1, 3, Now);

        attempt.Status.Should().Be(AssessmentAttemptStatus.Completed);
        attempt.CompletedAt.Should().Be(Now);
        act.Should().Throw<InvalidOperationException>();
    }
}
