using FluentAssertions;
using Masar.Application.Auth.Commands.Register;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using NSubstitute;
using Xunit;

namespace Masar.Application.Tests.Auth;

public class RegisterCommandHandlerTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IStudentProfileRepository _profiles = Substitute.For<IStudentProfileRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly IOneTimeTokenService _oneTimeTokens = Substitute.For<IOneTimeTokenService>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly RegisterCommandHandler _handler;

    public RegisterCommandHandlerTests()
    {
        _oneTimeTokens.Create().Returns(new OneTimeToken("raw-token", "token-hash"));
        _handler = new RegisterCommandHandler(
            _users, _profiles, _hasher, _oneTimeTokens, _emailSender, TestClock.At(TestClock.Now));
    }

    [Fact]
    public async Task Handle_WithNewEmail_StoresOnlyTokenHashWith24hExpiryAndEmailsRawToken()
    {
        _users.GetByEmailAsync("new@example.com", Arg.Any<CancellationToken>())
            .Returns((User?)null);
        _hasher.Hash("plain-password").Returns("hashed-password");

        var result = await _handler.Handle(
            new RegisterCommand("New@Example.com", "plain-password", 3), CancellationToken.None);

        result.UserId.Should().NotBeEmpty();

        await _users.Received(1).AddAsync(
            Arg.Is<User>(u =>
                u.Email == "new@example.com"
                && u.PasswordHash == "hashed-password"
                && u.EmailVerificationTokenHash == "token-hash"
                && u.EmailVerificationExpiresAt == TestClock.Now.AddHours(24)),
            Arg.Any<CancellationToken>());
        await _users.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _emailSender.Received(1).SendVerificationEmailAsync(
            "new@example.com", "raw-token", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithNewEmail_CreatesTheProfileWithTheGivenAcademicYear()
    {
        _users.GetByEmailAsync("new@example.com", Arg.Any<CancellationToken>()).Returns((User?)null);
        _hasher.Hash("plain-password").Returns("hashed-password");

        var result = await _handler.Handle(
            new RegisterCommand("new@example.com", "plain-password", 4), CancellationToken.None);

        _profiles.Received(1).Add(Arg.Is<StudentProfile>(p => p.UserId == result.UserId && p.AcademicYear == 4));
    }

    [Fact]
    public async Task Handle_WithExistingEmail_ThrowsConflictAndSendsNoEmail()
    {
        var existing = User.Register("taken@example.com", "hash", "token", TestClock.Now.AddDays(1), TestClock.Now);
        _users.GetByEmailAsync("taken@example.com", Arg.Any<CancellationToken>())
            .Returns(existing);

        var act = () => _handler.Handle(
            new RegisterCommand("taken@example.com", "plain-password", 3), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
        await _emailSender.DidNotReceive().SendVerificationEmailAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenSaveHitsAConflict_PropagatesItAndSendsNoEmail()
    {
        _users.GetByEmailAsync("raced@example.com", Arg.Any<CancellationToken>()).Returns((User?)null);
        _hasher.Hash("plain-password").Returns("hashed-password");
        _users.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new ConflictException("raced")));

        var act = () => _handler.Handle(
            new RegisterCommand("raced@example.com", "plain-password", 3), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>().WithMessage("raced");
        await _emailSender.DidNotReceive().SendVerificationEmailAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}
