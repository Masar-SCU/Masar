using FluentAssertions;
using Masar.Application.Auth.Commands.ChangePassword;
using Masar.Application.Auth.Common;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using NSubstitute;
using Xunit;
using ValidationException = Masar.Application.Common.Exceptions.ValidationException;

namespace Masar.Application.Tests.Auth;

public class ChangePasswordCommandHandlerTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly ChangePasswordCommandHandler _handler;
    private readonly User _user;

    public ChangePasswordCommandHandlerTests()
    {
        _user = User.Register("a@b.com", "old-hash", "v", TestClock.Now.AddDays(1), TestClock.Now);
        _users.GetByIdAsync(_user.Id, Arg.Any<CancellationToken>()).Returns(_user);
        _hasher.Verify("current", "old-hash").Returns(true);
        _hasher.Hash("brand-new-pass").Returns("new-hash");
        _tokens.GenerateRefreshTokenValue().Returns("fresh-raw");
        _tokens.HashRefreshToken("fresh-raw").Returns("fresh-hash");
        _tokens.RefreshTokenLifetime.Returns(TimeSpan.FromDays(7));

        var clock = TestClock.At(TestClock.Now);
        _handler = new ChangePasswordCommandHandler(
            _users, _hasher, new PasswordConfirmationGuard(_hasher, clock), _tokens, clock);
    }

    [Fact]
    public async Task Handle_WithCorrectPassword_RevokesOldSessionsAndIssuesFreshOne()
    {
        var oldSession = _user.IssueRefreshToken("old-session", TimeSpan.FromDays(7), TestClock.Now);

        var result = await _handler.Handle(
            new ChangePasswordCommand(_user.Id, "current", "brand-new-pass"), CancellationToken.None);

        result.RefreshToken.Should().Be("fresh-raw");
        _user.PasswordHash.Should().Be("new-hash");
        oldSession.IsActive(TestClock.Now).Should().BeFalse();
        _user.RefreshTokens.Should().ContainSingle(t => t.IsActive(TestClock.Now) && t.TokenHash == "fresh-hash");
        _users.Received(1).TrackNewRefreshToken(Arg.Is<RefreshToken>(t => t.TokenHash == "fresh-hash"));
        await _users.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithWrongCurrentPassword_ThrowsFieldValidationError()
    {
        var act = () => _handler.Handle(
            new ChangePasswordCommand(_user.Id, "wrong", "brand-new-pass"), CancellationToken.None);

        var ex = await act.Should().ThrowAsync<ValidationException>();
        ex.Which.Details.Should().ContainSingle(d => d.Field == "currentPassword");
        _user.PasswordHash.Should().Be("old-hash");
    }

    [Fact]
    public async Task Handle_ForAccountPendingDeletion_ThrowsUnauthenticated()
    {
        _user.ScheduleDeletion(TestClock.Now);

        var act = () => _handler.Handle(
            new ChangePasswordCommand(_user.Id, "current", "brand-new-pass"), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthenticatedException>();
    }

    [Fact]
    public void Validator_RejectsReusingCurrentPassword()
    {
        var result = new ChangePasswordCommandValidator()
            .Validate(new ChangePasswordCommand(Guid.NewGuid(), "same-password", "same-password"));

        result.Errors.Should().ContainSingle(e => e.PropertyName == "NewPassword");
    }
}
