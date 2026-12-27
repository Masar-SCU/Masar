using FluentAssertions;
using Masar.Domain.Entities;
using Masar.Infrastructure.Persistence;
using Masar.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Masar.Api.Tests.Infrastructure;

/// <summary>
/// Runs on PostgreSQL because the in-memory provider has no ExecuteDelete.
/// The database starts empty, so this also applies every migration from scratch.
/// </summary>
public class RefreshTokenPruningTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    [PostgresFact]
    public async Task DeleteExpired_RemovesOldestFirstInBatches_AndKeepsUnexpiredTokens()
    {
        var connection = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable(PostgresFactAttribute.Variable))
        {
            Database = $"masar_test_{Guid.NewGuid():N}",
            Pooling = false
        };
        var options = new DbContextOptionsBuilder<MasarDbContext>()
            .UseNpgsql(connection.ConnectionString, npgsql => npgsql.UseVector())
            .Options;
        await using var context = new MasarDbContext(options);

        try
        {
            await context.Database.MigrateAsync();

            var user = User.Register("student@ci.suez.edu.eg", "hash", "verify", Now.AddDays(1), Now);
            user.IssueRefreshToken("expired-oldest", TimeSpan.FromDays(7), Now.AddDays(-9));
            user.IssueRefreshToken("expired-revoked", TimeSpan.FromDays(7), Now.AddDays(-8)).Revoke(Now.AddDays(-7), "next");
            user.IssueRefreshToken("expires-now", TimeSpan.FromDays(7), Now.AddDays(-7));
            user.IssueRefreshToken("revoked-unexpired", TimeSpan.FromDays(7), Now.AddDays(-6)).Revoke(Now.AddDays(-5), "active");
            user.IssueRefreshToken("active", TimeSpan.FromDays(7), Now);
            context.Users.Add(user);
            await context.SaveChangesAsync();

            var users = new UserRepository(context, TimeProvider.System);

            (await users.DeleteRefreshTokensExpiredBeforeAsync(Now, batchSize: 2)).Should().Be(2);
            (await HashesAsync(context)).Should().BeEquivalentTo("expires-now", "revoked-unexpired", "active");

            (await users.DeleteRefreshTokensExpiredBeforeAsync(Now, batchSize: 2)).Should().Be(1);
            (await HashesAsync(context)).Should().BeEquivalentTo("revoked-unexpired", "active");
        }
        finally
        {
            await context.Database.EnsureDeletedAsync();
        }
    }

    private static Task<List<string>> HashesAsync(MasarDbContext context) =>
        context.RefreshTokens.AsNoTracking().Select(t => t.TokenHash).ToListAsync();
}
