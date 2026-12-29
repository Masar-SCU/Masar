using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using Masar.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Masar.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly MasarDbContext _context;

    public UserRepository(MasarDbContext context)
    {
        _context = context;
    }

    public void TrackNewRefreshToken(RefreshToken token) => _context.RefreshTokens.Add(token);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _context.Users.Include(u => u.RefreshTokens).FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        _context.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<User?> GetByEmailVerificationTokenHashAsync(
        string tokenHash,
        CancellationToken ct = default
    ) => _context.Users.FirstOrDefaultAsync(u => u.EmailVerificationTokenHash == tokenHash, ct);

    public Task<User?> GetByPasswordResetTokenHashAsync(
        string tokenHash,
        CancellationToken ct = default
    ) =>
        _context
            .Users.Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.PasswordResetTokenHash == tokenHash, ct);

    public Task<User?> GetByRefreshTokenHashAsync(
        string tokenHash,
        CancellationToken ct = default
    ) =>
        _context
            .Users.Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.RefreshTokens.Any(t => t.TokenHash == tokenHash), ct);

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

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation(UserConfiguration.EmailIndex))
        {
            // A parallel registration took the email after the handler's check.
            throw new ConflictException("Unable to complete registration with the details provided.");
        }
    }
}
