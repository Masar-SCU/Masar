using FluentAssertions;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Xunit;

namespace Masar.Domain.Tests.Entities;

public class StudentSkillTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void Claim_RejectsLevelsOutsideZeroToFive(short level)
    {
        var act = () => StudentSkill.Claim(Guid.NewGuid(), 1, level, SkillClaimSource.Self, null, Now);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.com/file")]
    public void Claim_RejectsEvidenceThatIsNotAnHttpUrl(string url)
    {
        var act = () => StudentSkill.Claim(Guid.NewGuid(), 1, 3, SkillClaimSource.Self, url, Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Update_WithNewEvidence_DropsVerification()
    {
        var claim = StudentSkill.Claim(Guid.NewGuid(), 1, 3, SkillClaimSource.Self, "https://github.com/a/one", Now);
        claim.VerifyEvidence(Now);

        claim.Update(3, SkillClaimSource.Self, "https://github.com/a/two", Now);

        claim.EvidenceVerified.Should().BeFalse();
    }

    [Fact]
    public void Update_WithSameEvidence_KeepsVerification()
    {
        var claim = StudentSkill.Claim(Guid.NewGuid(), 1, 3, SkillClaimSource.Self, "https://github.com/a/one", Now);
        claim.VerifyEvidence(Now);

        claim.Update(4, SkillClaimSource.Self, "https://github.com/a/one", Now);

        claim.EvidenceVerified.Should().BeTrue();
        claim.SelfLevel.Should().Be(4);
    }

    [Fact]
    public void IsVerified_OnlyWhenCalibratedOrEvidenceReviewed()
    {
        var selfRated = StudentSkill.Claim(Guid.NewGuid(), 1, 3, SkillClaimSource.Self, "https://github.com/a/b", Now);
        selfRated.IsVerified.Should().BeFalse("a link nobody has reviewed is still only the student's word");

        var calibrated = StudentSkill.Claim(Guid.NewGuid(), 1, 3, SkillClaimSource.Self, null, Now);
        calibrated.Calibrate(2, Now);
        calibrated.IsVerified.Should().BeTrue();

        selfRated.VerifyEvidence(Now);
        selfRated.IsVerified.Should().BeTrue();
    }
}
