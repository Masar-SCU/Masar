using FluentAssertions;
using Masar.Domain.Services;
using Xunit;
using static Masar.Domain.Services.ProfileCompleteness;

namespace Masar.Domain.Tests.Services;

/// <summary>docs/05-features-mvp.md §5.1: 0.20·skills + 0.15·interests + 0.15·year + 0.15·hours + 0.20·courses + 0.15·verified.</summary>
public class ProfileCompletenessTests
{
    [Fact]
    public void EmptyProfile_ScoresZero_AndListsEveryPart()
    {
        var result = Calculate(new Inputs(0, 0, false, false, 0, 0));

        result.Score.Should().Be(0m);
        result.Percentage.Should().Be(0);
        result.Missing.Should().Equal(
            Parts.Skills, Parts.Interests, Parts.AcademicYear, Parts.HoursPerWeek, Parts.Courses, Parts.VerifiedSkills);
    }

    [Fact]
    public void CompleteProfile_ScoresExactlyOneHundred_WithNothingMissing()
    {
        var result = Calculate(new Inputs(15, 5, true, true, 8, 5));

        result.Score.Should().Be(1m);
        result.Percentage.Should().Be(100);
        result.Missing.Should().BeEmpty();
    }

    [Fact]
    public void EachTerm_SaturatesAtItsTarget()
    {
        var result = Calculate(new Inputs(40, 8, true, true, 30, 12));

        result.Score.Should().Be(1m);
    }

    [Theory]
    // Only the defaulted weekly goal: 0.15.
    [InlineData(0, 0, false, true, 0, 0, 15)]
    // Typical mid-onboarding student: 0.20·6/15 + 0.15·3/5 + 0.15 + 0.15 + 0.20·2/8 + 0 = 0.08 + 0.09 + 0.30 + 0.05 = 52 %.
    [InlineData(6, 3, true, true, 2, 0, 52)]
    // 0.20·15/15 + 0.15·5/5 + 0.15 + 0.15 + 0 + 0.15·1/5 = 0.65 + 0.03 = 68 %.
    [InlineData(15, 5, true, true, 0, 1, 68)]
    // 0.20·1/15 = 0.01333… rounds to 1 %.
    [InlineData(1, 0, false, false, 0, 0, 1)]
    public void PartialProfiles_MatchTheWorkedFormula(
        int skills, int interests, bool year, bool hours, int courses, int verified, int expected)
    {
        Calculate(new Inputs(skills, interests, year, hours, courses, verified)).Percentage.Should().Be(expected);
    }

    [Fact]
    public void HalfPercent_RoundsAwayFromZero()
    {
        // 0.20·5/8 = 0.125, 0.15·1/5 = 0.03 → 0.155 = 15.5 % → 16 %.
        var result = Calculate(new Inputs(0, 0, false, false, 5, 1));

        result.Score.Should().Be(0.155m);
        result.Percentage.Should().Be(16);
    }

    [Fact]
    public void PartiallyFilledParts_StayInMissing()
    {
        var result = Calculate(new Inputs(14, 5, true, true, 8, 4));

        result.Missing.Should().Equal(Parts.Skills, Parts.VerifiedSkills);
    }

    [Fact]
    public void NegativeCounts_AreTreatedAsZero()
    {
        Calculate(new Inputs(-3, -1, false, false, -2, -5)).Score.Should().Be(0m);
    }
}
