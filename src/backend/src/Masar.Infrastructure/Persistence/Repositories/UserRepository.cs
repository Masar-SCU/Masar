using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Masar.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly MasarDbContext _context;
    private readonly TimeProvider _clock;

    public UserRepository(MasarDbContext context, TimeProvider clock)
    {
        _context = context;
        _clock = clock;
    }

    public void TrackNewRefreshToken(RefreshToken token) => _context.RefreshTokens.Add(token);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var now = _clock.GetUtcNow();
        return _context
            .Users.Include(u => u.RefreshTokens.Where(t => t.RevokedAt == null && t.ExpiresAt > now))
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        _context.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<User?> GetByEmailVerificationTokenHashAsync(
        string tokenHash,
        CancellationToken ct = default
    ) => _context.Users.FirstOrDefaultAsync(u => u.EmailVerificationTokenHash == tokenHash, ct);

    public Task<User?> GetByPasswordResetTokenHashAsync(
        string tokenHash,
        CancellationToken ct = default
    )
    {
        var now = _clock.GetUtcNow();
        return _context
            .Users.Include(u => u.RefreshTokens.Where(t => t.RevokedAt == null && t.ExpiresAt > now))
            .FirstOrDefaultAsync(u => u.PasswordResetTokenHash == tokenHash, ct);
    }

    public Task<User?> GetByRefreshTokenHashAsync(
        string tokenHash,
        CancellationToken ct = default
    )
    {
        var now = _clock.GetUtcNow();
        return _context
            .Users.Include(u => u.RefreshTokens.Where(t =>
                t.TokenHash == tokenHash || (t.RevokedAt == null && t.ExpiresAt > now)))
            .FirstOrDefaultAsync(u => u.RefreshTokens.Any(t => t.TokenHash == tokenHash), ct);
    }

    public async Task<IReadOnlyDictionary<string, string>> GetRefreshTokenReplacementsAsync(
        Guid userId,
        CancellationToken ct = default
    ) =>
        await _context
            .RefreshTokens.Where(t => t.UserId == userId && t.ReplacedByTokenHash != null)
            .Select(t => new { t.TokenHash, ReplacedBy = t.ReplacedByTokenHash! })
            .ToDictionaryAsync(t => t.TokenHash, t => t.ReplacedBy, ct);

    public async Task AddAsync(User user, CancellationToken ct = default) =>
        await _context.Users.AddAsync(user, ct);

    // Refresh tokens go with the user through the FK's ON DELETE CASCADE.
    // Tables added later that reference users must cascade the same way, or
    // this delete will fail rather than leave a student's data behind.
    public Task<int> DeleteUsersScheduledForDeletionBeforeAsync(
        DateTimeOffset cutoff,
        CancellationToken ct = default
    ) =>
        _context
            .Users.Where(u => u.DeletionScheduledAt != null && u.DeletionScheduledAt <= cutoff)
            .ExecuteDeleteAsync(ct);

    public Task<int> DeleteRefreshTokensExpiredBeforeAsync(
        DateTimeOffset cutoff,
        int batchSize,
        CancellationToken ct = default
    ) =>
        _context
            .RefreshTokens.Where(t => t.ExpiresAt <= cutoff)
            .OrderBy(t => t.ExpiresAt)
            .Take(batchSize)
            .ExecuteDeleteAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => _context.SaveChangesAsync(ct);
}
