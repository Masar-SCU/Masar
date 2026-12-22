using FluentAssertions;
using Masar.Domain.Entities;
using Xunit;

namespace Masar.Domain.Tests.Entities;

public class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_ProducesAnActiveTokenWithinItsLifetime()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hash", TimeSpan.FromDays(14), Now);

        token.IsActive(Now).Should().BeTrue();
        token.ExpiresAt.Should().BeAfter(Now);
        token.RevokedAt.Should().BeNull();
    }

    [Fact]
    public void IsActive_FalseOncePastExpiry()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hash", TimeSpan.FromSeconds(-1), Now);

        token.IsActive(Now).Should().BeFalse();
    }

    [Fact]
    public void Revoke_MarksInactiveAndRecordsReplacement()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hash", TimeSpan.FromDays(14), Now);

        token.Revoke(Now, "new-hash");

        token.IsActive(Now).Should().BeFalse();
        token.RevokedAt.Should().NotBeNull();
        token.ReplacedByTokenHash.Should().Be("new-hash");
    }

    [Fact]
    public void Revoke_CalledTwice_KeepsTheFirstRevocation()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hash", TimeSpan.FromDays(14), Now);

        token.Revoke(Now, "first-replacement");
        var revokedAtFirstCall = token.RevokedAt;
        token.Revoke(Now.AddSeconds(1), "second-replacement"); // must be a no-op — rotation happens once

        token.RevokedAt.Should().Be(revokedAtFirstCall);
        token.ReplacedByTokenHash.Should().Be("first-replacement");
    }
}
