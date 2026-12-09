using FluentAssertions;
using Masar.Domain.Entities;
using Xunit;

namespace Masar.Domain.Tests.Entities;

public class StudentProfileTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_UsesSpecDefaultsAndLeavesEveryOptInOff()
    {
        var profile = StudentProfile.Create(Guid.NewGuid(), Now);

        profile.HoursPerWeek.Should().Be(5);
        profile.DailyGoalMinutes.Should().Be(43);
        profile.Timezone.Should().Be("Africa/Cairo");
        profile.OnboardingStep.Should().Be(1);
        profile.OnboardingCompletedAt.Should().BeNull();
        profile.ConsentAdvisorVisibility.Should().BeFalse();
        profile.ConsentResearchUse.Should().BeFalse();
        profile.EmailStreakReminders.Should().BeFalse();
        profile.EmailWeeklyDigest.Should().BeFalse();
    }

    [Theory]
    [InlineData((short)0)]
    [InlineData((short)6)]
    public void Create_RejectsAnAcademicYearOutsideOneToFive(short year)
    {
        var act = () => StudentProfile.Create(Guid.NewGuid(), Now, year);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void UpdateDetails_RejectsHoursOutsideOneToTwenty(short hours)
    {
        var profile = StudentProfile.Create(Guid.NewGuid(), Now);

        var act = () => profile.UpdateDetails(3, hours, "Africa/Cairo", null, Now);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void UpdateDetails_RejectsAcademicYearOutsideOneToFive(short year)
    {
        var profile = StudentProfile.Create(Guid.NewGuid(), Now);

        var act = () => profile.UpdateDetails(year, 5, "Africa/Cairo", null, Now);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void UpdateDetails_RejectsCareerGoalsOverFiveHundredCharacters()
    {
        var profile = StudentProfile.Create(Guid.NewGuid(), Now);

        var act = () => profile.UpdateDetails(3, 5, "Africa/Cairo", new string('x', 501), Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void CompleteOnboarding_KeepsTheFirstCompletionTime()
    {
        var profile = StudentProfile.Create(Guid.NewGuid(), Now);

        profile.CompleteOnboarding(Now);
        profile.CompleteOnboarding(Now.AddDays(1));

        profile.OnboardingStep.Should().Be(5);
        profile.OnboardingCompletedAt.Should().Be(Now);
    }
}
