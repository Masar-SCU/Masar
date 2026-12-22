using FluentAssertions;
using Masar.Application.Auth.Commands.ResendVerification;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using NSubstitute;
using Xunit;

namespace Masar.Application.Tests.Auth;

public class ResendVerificationCommandHandlerTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IOneTimeTokenService _oneTimeTokens = Substitute.For<IOneTimeTokenService>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly ResendVerificationCommandHandler _handler;

    public ResendVerificationCommandHandlerTests()
    {
        _oneTimeTokens.Create().Returns(new OneTimeToken("new-raw", "new-hash"));
        _handler = new ResendVerificationCommandHandler(
            _users, _oneTimeTokens, _emailSender, TestClock.At(TestClock.Now));
    }

    [Fact]
    public async Task Handle_ForPendingUser_ReplacesTokenAndSendsEmail()
    {
        var user = User.Register("a@b.com", "hash", "old-hash", TestClock.Now.AddHours(1), TestClock.Now);
        _users.GetByEmailAsync("a@b.com", Arg.Any<CancellationToken>()).Returns(user);

        await _handler.Handle(new ResendVerificationCommand(" A@B.com "), CancellationToken.None);

        user.EmailVerificationTokenHash.Should().Be("new-hash");
        user.EmailVerificationExpiresAt.Should().Be(TestClock.Now.AddHours(24));
        await _users.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _emailSender.Received(1).SendVerificationEmailAsync("a@b.com", "new-raw", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ForUnknownEmail_CompletesSilently()
    {
        _users.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        await _handler.Handle(new ResendVerificationCommand("nobody@b.com"), CancellationToken.None);

        await _emailSender.DidNotReceiveWithAnyArgs().SendVerificationEmailAsync(default!, default!, default);
    }

    [Fact]
    public async Task Handle_ForConfirmedUser_SendsNothing()
    {
        var user = User.Register("a@b.com", "hash", "old-hash", TestClock.Now.AddHours(1), TestClock.Now);
        user.ConfirmEmail("old-hash", TestClock.Now);
        _users.GetByEmailAsync("a@b.com", Arg.Any<CancellationToken>()).Returns(user);

        await _handler.Handle(new ResendVerificationCommand("a@b.com"), CancellationToken.None);

        await _emailSender.DidNotReceiveWithAnyArgs().SendVerificationEmailAsync(default!, default!, default);
    }
}
