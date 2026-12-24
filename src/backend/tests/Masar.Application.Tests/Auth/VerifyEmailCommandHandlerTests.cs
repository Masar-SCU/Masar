using FluentAssertions;
using Masar.Application.Auth.Commands.VerifyEmail;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using NSubstitute;
using Xunit;

namespace Masar.Application.Tests.Auth;

public class VerifyEmailCommandHandlerTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IOneTimeTokenService _oneTimeTokens = Substitute.For<IOneTimeTokenService>();

    public VerifyEmailCommandHandlerTests()
    {
        _oneTimeTokens.Hash("raw-token").Returns("token-hash");
    }

    private VerifyEmailCommandHandler HandlerAt(DateTimeOffset now) =>
        new(_users, _oneTimeTokens, TestClock.At(now));

    [Fact]
    public async Task Handle_LooksUpByHashAndConfirmsUnexpiredToken()
    {
        var user = User.Register("a@b.com", "hash", "token-hash", TestClock.Now.AddHours(24), TestClock.Now);
        _users.GetByEmailVerificationTokenHashAsync("token-hash", Arg.Any<CancellationToken>()).Returns(user);

        await HandlerAt(TestClock.Now).Handle(new VerifyEmailCommand("raw-token"), CancellationToken.None);

        user.EmailConfirmed.Should().BeTrue();
        await _users.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithExpiredToken_ThrowsNotFound()
    {
        var user = User.Register("a@b.com", "hash", "token-hash", TestClock.Now.AddHours(24), TestClock.Now);
        _users.GetByEmailVerificationTokenHashAsync("token-hash", Arg.Any<CancellationToken>()).Returns(user);

        var act = () => HandlerAt(TestClock.Now.AddHours(25))
            .Handle(new VerifyEmailCommand("raw-token"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        user.EmailConfirmed.Should().BeFalse();
        await _users.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ForAccountPendingDeletion_ThrowsNotFoundAndDoesNotConfirm()
    {
        var user = User.Register("a@b.com", "hash", "token-hash", TestClock.Now.AddHours(24), TestClock.Now);
        user.ScheduleDeletion(TestClock.Now);
        _users.GetByEmailVerificationTokenHashAsync("token-hash", Arg.Any<CancellationToken>()).Returns(user);

        var act = () => HandlerAt(TestClock.Now)
            .Handle(new VerifyEmailCommand("raw-token"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        user.EmailConfirmed.Should().BeFalse();
        await _users.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithUnknownToken_ThrowsNotFound()
    {
        _users.GetByEmailVerificationTokenHashAsync("token-hash", Arg.Any<CancellationToken>())
            .Returns((User?)null);

        var act = () => HandlerAt(TestClock.Now)
            .Handle(new VerifyEmailCommand("raw-token"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
