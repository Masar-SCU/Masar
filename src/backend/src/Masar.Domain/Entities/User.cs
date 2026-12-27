using Masar.Domain.Enums;

namespace Masar.Domain.Entities;

public class User
{
    private readonly List<RefreshToken> _refreshTokens = new();

    public Guid Id { get; private set; }
    public string Email { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public bool EmailConfirmed { get; private set; }
    public UserRole Role { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    // One-time tokens are stored only as SHA-256 hashes with a hard expiry
    // (R-25). The raw value exists only in the email sent to the student.
    public string? EmailVerificationTokenHash { get; private set; }
    public DateTimeOffset? EmailVerificationExpiresAt { get; private set; }
    public string? PasswordResetTokenHash { get; private set; }
    public DateTimeOffset? PasswordResetExpiresAt { get; private set; }

    public DateTimeOffset? DeletionScheduledAt { get; private set; }

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    private User() { } // EF Core

    public static User Register(
        string email,
        string passwordHash,
        string verificationTokenHash,
        DateTimeOffset verificationExpiresAt,
        DateTimeOffset now)
    {
        return new User
        {
            Id = Guid.NewGuid(),
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            EmailConfirmed = false,
            Role = UserRole.Student,
            CreatedAt = now,
            EmailVerificationTokenHash = verificationTokenHash,
            EmailVerificationExpiresAt = verificationExpiresAt
        };
    }

    /// <summary>
    /// Replaces any outstanding verification token. The previous token stops
    /// working immediately, so only the most recent email is ever valid.
    /// </summary>
    public void IssueEmailVerification(string tokenHash, DateTimeOffset expiresAt)
    {
        if (EmailConfirmed)
        {
            return;
        }

        EmailVerificationTokenHash = tokenHash;
        EmailVerificationExpiresAt = expiresAt;
    }

    public bool ConfirmEmail(string tokenHash, DateTimeOffset now)
    {
        if (EmailConfirmed)
        {
            return true; // idempotent — a repeated confirm is not an error
        }

        if (EmailVerificationTokenHash is null
            || EmailVerificationTokenHash != tokenHash
            || EmailVerificationExpiresAt is null
            || EmailVerificationExpiresAt <= now)
        {
            return false;
        }

        EmailConfirmed = true;
        EmailVerificationTokenHash = null;
        EmailVerificationExpiresAt = null;
        return true;
    }

    /// <summary>Replaces any outstanding password-reset token.</summary>
    public void IssuePasswordReset(string tokenHash, DateTimeOffset expiresAt)
    {
        PasswordResetTokenHash = tokenHash;
        PasswordResetExpiresAt = expiresAt;
    }

    /// <summary>
    /// Consumes a password-reset token. On success every refresh token is
    /// revoked, so a stolen session cannot outlive the reset.
    /// </summary>
    public bool ResetPassword(string tokenHash, string newPasswordHash, DateTimeOffset now)
    {
        if (PasswordResetTokenHash is null
            || PasswordResetTokenHash != tokenHash
            || PasswordResetExpiresAt is null
            || PasswordResetExpiresAt <= now)
        {
            return false;
        }

        PasswordHash = newPasswordHash;
        PasswordResetTokenHash = null;
        PasswordResetExpiresAt = null;
        RevokeAllRefreshTokens(now);
        return true;
    }

    /// <summary>
    /// Authenticated password change. Revokes every existing session and
    /// clears any pending reset token, which the old password may have leaked.
    /// </summary>
    public void ChangePassword(string newPasswordHash, DateTimeOffset now)
    {
        PasswordHash = newPasswordHash;
        PasswordResetTokenHash = null;
        PasswordResetExpiresAt = null;
        RevokeAllRefreshTokens(now);
    }

    public RefreshToken IssueRefreshToken(string tokenHash, TimeSpan lifetime, DateTimeOffset now)
    {
        var token = RefreshToken.Create(Id, tokenHash, lifetime, now);
        _refreshTokens.Add(token);
        return token;
    }

    public void RevokeAllRefreshTokens(DateTimeOffset now)
    {
        foreach (var token in _refreshTokens)
        {
            token.Revoke(now);
        }
    }

    /// <summary>
    /// Revokes every loaded token that <paramref name="token"/> was rotated into,
    /// directly or through later rotations.
    /// </summary>
    /// <param name="token">The rotated token that was presented again.</param>
    /// <param name="replacements">This user's rotations: old token hash to new token hash.</param>
    /// <param name="now">The revocation time.</param>
    public void RevokeRefreshTokenDescendants(
        RefreshToken token,
        IReadOnlyDictionary<string, string> replacements,
        DateTimeOffset now)
    {
        var hash = token.ReplacedByTokenHash;
        while (hash is not null)
        {
            _refreshTokens.FirstOrDefault(t => t.TokenHash == hash)?.Revoke(now);
            hash = replacements.GetValueOrDefault(hash);
        }
    }

    public bool IsDeletionScheduled => DeletionScheduledAt is not null;

    public void ScheduleDeletion(DateTimeOffset now)
    {
        DeletionScheduledAt ??= now;
    }
}
