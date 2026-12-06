using FluentAssertions;
using Masar.Application.Assessments;
using Masar.Application.Assessments.Commands.SaveAssessmentAnswers;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using NSubstitute;
using Xunit;

namespace Masar.Application.Tests.Assessments;

public class SaveAssessmentAnswersCommandHandlerTests
{
    private readonly IStudentProfileRepository _profiles = Substitute.For<IStudentProfileRepository>();
    private readonly IAssessmentRepository _attempts = Substitute.For<IAssessmentRepository>();
    private readonly ICatalogueReader _catalogue = Substitute.For<ICatalogueReader>();
    private readonly StudentProfile _profile = StudentProfile.Create(Guid.NewGuid(), TestClock.Now);
    private readonly AssessmentAttempt _attempt;
    private readonly SaveAssessmentAnswersCommandHandler _handler;

    public SaveAssessmentAnswersCommandHandlerTests()
    {
        _attempt = AssessmentAttempt.Start(_profile.Id, TestClock.Now);
        _profiles.GetOrCreateAsync(_profile.UserId, Arg.Any<CancellationToken>()).Returns(_profile);
        _attempts.GetOwnedAsync(_attempt.Id, _profile.Id, Arg.Any<CancellationToken>()).Returns(_attempt);

        var question = AssessmentQuestion.Create("int-web", AssessmentCategory.Interest, "Web?", "No", "Yes", 1);
        typeof(AssessmentQuestion).GetProperty(nameof(AssessmentQuestion.Id))!.SetValue(question, 7);
        _catalogue.GetActiveQuestionsAsync(Arg.Any<CancellationToken>()).Returns([question]);

        _handler = new SaveAssessmentAnswersCommandHandler(_profiles, _attempts, _catalogue, TestClock.At(TestClock.Now));
    }

    private SaveAssessmentAnswersCommand Command(int value) =>
        new(_profile.UserId, _attempt.Id, [new AssessmentAnswerInput(7, value)]);

    [Fact]
    public async Task Handle_NewAnswer_IsTrackedAsInsert_ButARepeatIsNot()
    {
        await _handler.Handle(Command(3), CancellationToken.None);
        var result = await _handler.Handle(Command(5), CancellationToken.None);

        _attempts.Received(1).TrackNewAnswer(Arg.Is<AssessmentAnswer>(a => a.QuestionId == 7));
        result.Answers.Should().Equal(new AssessmentAnswerDto(7, 5));
        result.AnsweredCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_CompletedAttempt_ThrowsConflictAndSavesNothing()
    {
        _attempt.Complete(TestClock.Now);

        var act = () => _handler.Handle(Command(3), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
        await _attempts.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_AttemptNotOwnedByCaller_ThrowsNotFound()
    {
        var act = () => _handler.Handle(
            new SaveAssessmentAnswersCommand(_profile.UserId, Guid.NewGuid(), [new AssessmentAnswerInput(7, 3)]),
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
