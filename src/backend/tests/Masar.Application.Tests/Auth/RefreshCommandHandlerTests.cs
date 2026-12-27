using FluentAssertions;
using Masar.Application.Auth.Commands.Refresh;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using NSubstitute;
using Xunit;

namespace Masar.Application.Tests.Auth;

public class RefreshCommandHandlerTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly RefreshCommandHandler _handler;

    public RefreshCommandHandlerTests()
    {
        _handler = new RefreshCommandHandler(_users, _tokens, TestClock.At(TestClock.Now));
    }

    [Fact]
    public async Task Handle_WithAnActiveToken_RotatesItAndIssuesANewOne()
    {
        var user = User.Register("student@example.com", "hash", "verify-token", TestClock.Now.AddDays(1), TestClock.Now);
        var presentedToken = user.IssueRefreshToken("hashed-old-token", TimeSpan.FromDays(14), TestClock.Now);

        _tokens.HashRefreshToken("raw-old-token").Returns("hashed-old-token");
        _users.GetByRefreshTokenHashAsync("hashed-old-token", Arg.Any<CancellationToken>())
            .Returns(user);
        _tokens.GenerateRefreshTokenValue().Returns("raw-new-token");
        _tokens.HashRefreshToken("raw-new-token").Returns("hashed-new-token");
        _tokens.RefreshTokenLifetime.Returns(TimeSpan.FromDays(14));
        _tokens.GenerateAccessToken(user).Returns(new AccessTokenResult("new-jwt", 900));

        var result = await _handler.Handle(
            new RefreshCommand("raw-old-token"), CancellationToken.None);

        result.AccessToken.Should().Be("new-jwt");
        result.RefreshToken.Should().Be("raw-new-token");

        presentedToken.IsActive(TestClock.Now).Should().BeFalse("the old token must be revoked on use");
        presentedToken.ReplacedByTokenHash.Should().Be("hashed-new-token");
        user.RefreshTokens.Should().Contain(t => t.TokenHash == "hashed-new-token" && t.IsActive(TestClock.Now));

        await _users.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithAnUnknownToken_ThrowsUnauthenticated()
    {
        _tokens.HashRefreshToken("garbage").Returns("hashed-garbage");
        _users.GetByRefreshTokenHashAsync("hashed-garbage", Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var act = () => _handler.Handle(new RefreshCommand("garbage"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthenticatedException>();
    }

    [Fact]
    public async Task Handle_WithAnExpiredToken_ThrowsUnauthenticated()
    {
        var user = User.Register("student@example.com", "hash", "verify-token", TestClock.Now.AddDays(1), TestClock.Now);
        user.IssueRefreshToken("hashed-old-token", TimeSpan.FromDays(14), TestClock.Now.AddDays(-14)); // expires exactly now

        _tokens.HashRefreshToken("raw-old-token").Returns("hashed-old-token");
        _users.GetByRefreshTokenHashAsync("hashed-old-token", Arg.Any<CancellationToken>())
            .Returns(user);

        var act = () => _handler.Handle(new RefreshCommand("raw-old-token"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthenticatedException>();
    }

    [Theory]
    [InlineData(10, false)] // still inside the grace window: parallel tabs, not theft
    [InlineData(11, true)]
    public async Task Handle_WithAnAlreadyRotatedToken_RejectsReuseAndEndsThatSessionAfterTheGraceWindow(
        int secondsSinceRotation, bool sessionRevoked)
    {
        var rotatedAt = TestClock.Now.AddSeconds(-secondsSinceRotation);
        var user = User.Register("student@example.com", "hash", "verify-token", TestClock.Now.AddDays(1), TestClock.Now);
        user.IssueRefreshToken("first", TimeSpan.FromDays(14), rotatedAt).Revoke(rotatedAt, "second");
        var live = user.IssueRefreshToken("third", TimeSpan.FromDays(14), rotatedAt);
        var otherDevice = user.IssueRefreshToken("other-device", TimeSpan.FromDays(14), rotatedAt);

        _tokens.HashRefreshToken("raw-first").Returns("first");
        _users.GetByRefreshTokenHashAsync("first", Arg.Any<CancellationToken>()).Returns(user);
        // "second" was rotated too, so the repository does not load it.
        _users.GetRefreshTokenReplacementsAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, string> { ["first"] = "second", ["second"] = "third" });

        // Saved state is what counts: the exception must not skip the save.
        var liveWhenSaved = true;
        _users.When(u => u.SaveChangesAsync(Arg.Any<CancellationToken>()))
            .Do(_ => liveWhenSaved = live.IsActive(TestClock.Now));

        var act = () => _handler.Handle(new RefreshCommand("raw-first"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthenticatedException>();
        liveWhenSaved.Should().Be(!sessionRevoked);
        live.IsActive(TestClock.Now).Should().Be(!sessionRevoked);
        otherDevice.IsActive(TestClock.Now).Should().BeTrue("only the replayed session is compromised");
    }

    [Fact]
    public async Task Handle_WithALoggedOutToken_LeavesOtherSessionsAlone()
    {
        var user = User.Register("student@example.com", "hash", "verify-token", TestClock.Now.AddDays(1), TestClock.Now);
        user.IssueRefreshToken("logged-out", TimeSpan.FromDays(14), TestClock.Now.AddDays(-1))
            .Revoke(TestClock.Now.AddHours(-1));
        var otherDevice = user.IssueRefreshToken("other-device", TimeSpan.FromDays(14), TestClock.Now);

        _tokens.HashRefreshToken("raw-logged-out").Returns("logged-out");
        _users.GetByRefreshTokenHashAsync("logged-out", Arg.Any<CancellationToken>()).Returns(user);

        var act = () => _handler.Handle(new RefreshCommand("raw-logged-out"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthenticatedException>();
        otherDevice.IsActive(TestClock.Now).Should().BeTrue();
        await _users.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
