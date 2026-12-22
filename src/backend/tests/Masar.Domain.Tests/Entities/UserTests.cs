using FluentAssertions;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Xunit;

namespace Masar.Domain.Tests.Entities;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static User NewUser(string verificationHash = "verify-hash") =>
        User.Register("a@b.com", "hash", verificationHash, Now.AddHours(24), Now);

    [Fact]
    public void Register_NormalizesEmailAndSetsDefaults()
    {
        var expiresAt = Now.AddHours(24);
        var user = User.Register("  Student@Example.com  ", "hashed-pw", "verify-hash", expiresAt, Now);

        user.Email.Should().Be("student@example.com");
        user.PasswordHash.Should().Be("hashed-pw");
        user.EmailConfirmed.Should().BeFalse();
        user.Role.Should().Be(UserRole.Student);
        user.EmailVerificationTokenHash.Should().Be("verify-hash");
        user.EmailVerificationExpiresAt.Should().Be(expiresAt);
        user.IsDeletionScheduled.Should().BeFalse();
    }

    [Fact]
    public void ConfirmEmail_WithCorrectUnexpiredToken_ConfirmsAndClearsToken()
    {
        var user = NewUser();

        var result = user.ConfirmEmail("verify-hash", Now);

        result.Should().BeTrue();
        user.EmailConfirmed.Should().BeTrue();
        user.EmailVerificationTokenHash.Should().BeNull();
        user.EmailVerificationExpiresAt.Should().BeNull();
    }

    [Fact]
    public void ConfirmEmail_WithWrongToken_ReturnsFalseAndLeavesStateUnchanged()
    {
        var user = NewUser();

        var result = user.ConfirmEmail("wrong-hash", Now);

        result.Should().BeFalse();
        user.EmailConfirmed.Should().BeFalse();
        user.EmailVerificationTokenHash.Should().Be("verify-hash");
    }

    [Fact]
    public void ConfirmEmail_AfterExpiry_ReturnsFalse()
    {
        var user = NewUser();

        var result = user.ConfirmEmail("verify-hash", Now.AddHours(24));

        result.Should().BeFalse();
        user.EmailConfirmed.Should().BeFalse();
    }

    [Fact]
    public void ConfirmEmail_CalledTwice_IsIdempotent()
    {
        var user = NewUser();
        user.ConfirmEmail("verify-hash", Now);

        var secondCall = user.ConfirmEmail("verify-hash", Now);

        secondCall.Should().BeTrue();
        user.EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public void IssueEmailVerification_ReplacesPreviousToken()
    {
        var user = NewUser("old-hash");

        user.IssueEmailVerification("new-hash", Now.AddHours(48));

        user.ConfirmEmail("old-hash", Now).Should().BeFalse();
        user.ConfirmEmail("new-hash", Now).Should().BeTrue();
    }

    [Fact]
    public void IssueEmailVerification_OnConfirmedUser_DoesNothing()
    {
        var user = NewUser();
        user.ConfirmEmail("verify-hash", Now);

        user.IssueEmailVerification("new-hash", Now.AddHours(24));

        user.EmailVerificationTokenHash.Should().BeNull();
    }

    [Fact]
    public void ResetPassword_WithValidToken_ChangesPasswordAndRevokesSessions()
    {
        var user = NewUser();
        var session = user.IssueRefreshToken("refresh-hash", TimeSpan.FromDays(7), Now);
        user.IssuePasswordReset("reset-hash", Now.AddHours(1));

        var result = user.ResetPassword("reset-hash", "new-password-hash", Now);

        result.Should().BeTrue();
        user.PasswordHash.Should().Be("new-password-hash");
        user.PasswordResetTokenHash.Should().BeNull();
        user.PasswordResetExpiresAt.Should().BeNull();
        session.IsActive(Now).Should().BeFalse();
    }

    [Fact]
    public void ResetPassword_WithExpiredToken_ReturnsFalseAndKeepsPassword()
    {
        var user = NewUser();
        user.IssuePasswordReset("reset-hash", Now.AddHours(1));

        var result = user.ResetPassword("reset-hash", "new-password-hash", Now.AddHours(1));

        result.Should().BeFalse();
        user.PasswordHash.Should().Be("hash");
    }

    [Fact]
    public void ResetPassword_TokenIsSingleUse()
    {
        var user = NewUser();
        user.IssuePasswordReset("reset-hash", Now.AddHours(1));
        user.ResetPassword("reset-hash", "first", Now);

        var secondUse = user.ResetPassword("reset-hash", "second", Now);

        secondUse.Should().BeFalse();
        user.PasswordHash.Should().Be("first");
    }

    [Fact]
    public void ChangePassword_RevokesSessionsAndPendingResetToken()
    {
        var user = NewUser();
        var session = user.IssueRefreshToken("refresh-hash", TimeSpan.FromDays(7), Now);
        user.IssuePasswordReset("reset-hash", Now.AddHours(1));

        user.ChangePassword("new-password-hash", Now);

        user.PasswordHash.Should().Be("new-password-hash");
        user.PasswordResetTokenHash.Should().BeNull();
        session.IsActive(Now).Should().BeFalse();
    }

    [Fact]
    public void IssueRefreshToken_AddsAnActiveTokenToTheCollection()
    {
        var user = NewUser();

        var refreshToken = user.IssueRefreshToken("hash-of-token", TimeSpan.FromDays(14), Now);

        user.RefreshTokens.Should().ContainSingle().Which.Should().BeSameAs(refreshToken);
        refreshToken.IsActive(Now).Should().BeTrue();
        refreshToken.UserId.Should().Be(user.Id);
    }

    [Fact]
    public void ScheduleDeletion_SetsTimestampOnce()
    {
        var user = NewUser();

        user.ScheduleDeletion(Now);
        var firstTimestamp = user.DeletionScheduledAt;
        user.ScheduleDeletion(Now.AddHours(1)); // calling again must not move the timestamp

        user.IsDeletionScheduled.Should().BeTrue();
        user.DeletionScheduledAt.Should().Be(firstTimestamp);
    }
}
