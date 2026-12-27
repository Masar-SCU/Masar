using FluentAssertions;
using Masar.Application.Auth.Commands.ResetPassword;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using NSubstitute;
using Xunit;

namespace Masar.Application.Tests.Auth;

public class ResetPasswordCommandHandlerTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IOneTimeTokenService _oneTimeTokens = Substitute.For<IOneTimeTokenService>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly User _user;

    public ResetPasswordCommandHandlerTests()
    {
        _oneTimeTokens.Hash("reset-raw").Returns("reset-hash");
        _hasher.Hash("new-password").Returns("new-password-hash");

        _user = User.Register("a@b.com", "old-hash", "v", TestClock.Now.AddHours(24), TestClock.Now);
        _user.IssuePasswordReset("reset-hash", TestClock.Now.AddHours(1));
        _users.GetByPasswordResetTokenHashAsync("reset-hash", Arg.Any<CancellationToken>()).Returns(_user);
    }

    private ResetPasswordCommandHandler HandlerAt(DateTimeOffset now) =>
        new(_users, _oneTimeTokens, _hasher, TestClock.At(now));

    [Fact]
    public async Task Handle_WithValidToken_UpdatesPasswordAndRevokesSessions()
    {
        var session = _user.IssueRefreshToken("refresh-hash", TimeSpan.FromDays(7), TestClock.Now);

        await HandlerAt(TestClock.Now).Handle(
            new ResetPasswordCommand("reset-raw", "new-password"), CancellationToken.None);

        _user.PasswordHash.Should().Be("new-password-hash");
        session.IsActive(TestClock.Now).Should().BeFalse();
        await _users.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithExpiredToken_ThrowsNotFound()
    {
        var act = () => HandlerAt(TestClock.Now.AddHours(2)).Handle(
            new ResetPasswordCommand("reset-raw", "new-password"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _user.PasswordHash.Should().Be("old-hash");
        _hasher.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_WhenDeletionIsScheduled_ThrowsNotFoundWithoutHashing()
    {
        _user.ScheduleDeletion(TestClock.Now);

        var act = () => HandlerAt(TestClock.Now).Handle(
            new ResetPasswordCommand("reset-raw", "new-password"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _hasher.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_WithUnknownToken_ThrowsNotFound()
    {
        _oneTimeTokens.Hash("bogus").Returns("bogus-hash");

        var act = () => HandlerAt(TestClock.Now).Handle(
            new ResetPasswordCommand("bogus", "new-password"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _hasher.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Fact]
    public void Validator_RejectsShortPassword()
    {
        var result = new ResetPasswordCommandValidator().Validate(new ResetPasswordCommand("t", "short"));

        result.Errors.Should().ContainSingle(e => e.PropertyName == "NewPassword");
    }
}
