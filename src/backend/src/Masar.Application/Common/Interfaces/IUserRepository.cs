using Masar.Domain.Entities;

namespace Masar.Application.Common.Interfaces;

public interface IUserRepository
{
    /// <summary>Loads the user, with only their active refresh tokens included.</summary>
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<User?> GetByEmailVerificationTokenHashAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>Loads the user with this reset-token hash, with active refresh tokens included so they can be revoked.</summary>
    Task<User?> GetByPasswordResetTokenHashAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>
    /// Loads the user that owns the refresh token with this hash. Includes that
    /// token even when revoked or expired, so reuse can be detected, plus the
    /// user's active tokens.
    /// </summary>
    Task<User?> GetByRefreshTokenHashAsync(string tokenHash, CancellationToken ct = default);

    /// <summary>Maps each of the user's rotated token hashes to the hash that replaced it.</summary>
    Task<IReadOnlyDictionary<string, string>> GetRefreshTokenReplacementsAsync(
        Guid userId, CancellationToken ct = default);

    Task AddAsync(User user, CancellationToken ct = default);

    void TrackNewRefreshToken(RefreshToken token);

    /// <summary>
    /// Permanently deletes every user whose deletion was scheduled at or before
    /// <paramref name="cutoff"/>, along with their dependent rows. Runs
    /// immediately, outside the unit of work. Returns the number of users removed.
    /// </summary>
    Task<int> DeleteUsersScheduledForDeletionBeforeAsync(DateTimeOffset cutoff, CancellationToken ct = default);

    /// <summary>
    /// Permanently deletes up to <paramref name="batchSize"/> refresh tokens that
    /// expired at or before <paramref name="cutoff"/>, oldest first. Runs
    /// immediately, outside the unit of work. Returns the number of tokens removed.
    /// </summary>
    Task<int> DeleteRefreshTokensExpiredBeforeAsync(
        DateTimeOffset cutoff, int batchSize, CancellationToken ct = default);

    /// <summary>Commits pending changes. Called once per use case, at the end of the handler.</summary>
    Task SaveChangesAsync(CancellationToken ct = default);
}
