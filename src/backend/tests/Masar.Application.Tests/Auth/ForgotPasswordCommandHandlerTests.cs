using FluentAssertions;
using Masar.Application.Auth.Commands.ForgotPassword;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using NSubstitute;
using Xunit;

namespace Masar.Application.Tests.Auth;

public class ForgotPasswordCommandHandlerTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IOneTimeTokenService _oneTimeTokens = Substitute.For<IOneTimeTokenService>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly ForgotPasswordCommandHandler _handler;

    public ForgotPasswordCommandHandlerTests()
    {
        _oneTimeTokens.Create().Returns(new OneTimeToken("reset-raw", "reset-hash"));
        _handler = new ForgotPasswordCommandHandler(
            _users, _oneTimeTokens, _emailSender, TestClock.At(TestClock.Now));
    }

    [Fact]
    public async Task Handle_ForExistingUser_StoresHashWithOneHourExpiryAndEmailsRawToken()
    {
        var user = User.Register("a@b.com", "hash", "v", TestClock.Now.AddHours(24), TestClock.Now);
        _users.GetByEmailAsync("a@b.com", Arg.Any<CancellationToken>()).Returns(user);

        await _handler.Handle(new ForgotPasswordCommand("A@b.com"), CancellationToken.None);

        user.PasswordResetTokenHash.Should().Be("reset-hash");
        user.PasswordResetExpiresAt.Should().Be(TestClock.Now.AddHours(1));
        await _users.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _emailSender.Received(1).SendPasswordResetEmailAsync("a@b.com", "reset-raw", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ForUnknownEmail_CompletesSilently()
    {
        _users.GetByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        await _handler.Handle(new ForgotPasswordCommand("nobody@b.com"), CancellationToken.None);

        await _emailSender.DidNotReceiveWithAnyArgs().SendPasswordResetEmailAsync(default!, default!, default);
        await _users.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ForAccountPendingDeletion_SendsNothing()
    {
        var user = User.Register("a@b.com", "hash", "v", TestClock.Now.AddHours(24), TestClock.Now);
        user.ScheduleDeletion(TestClock.Now);
        _users.GetByEmailAsync("a@b.com", Arg.Any<CancellationToken>()).Returns(user);

        await _handler.Handle(new ForgotPasswordCommand("a@b.com"), CancellationToken.None);

        await _emailSender.DidNotReceiveWithAnyArgs().SendPasswordResetEmailAsync(default!, default!, default);
    }
}
