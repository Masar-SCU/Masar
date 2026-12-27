using FluentAssertions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using Masar.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Masar.Api.Tests.Integration;

public class UserRepositoryTokenLoadingTests : IDisposable
{
    private readonly MasarApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task UserLookups_LoadOnlyActiveTokens_PlusThePresentedOne()
    {
        var now = _factory.Clock.GetUtcNow();
        var user = User.Register("student@ci.suez.edu.eg", "hash", "verify", now.AddDays(1), now);
        user.IssuePasswordReset("reset", now.AddHours(1));
        user.IssueRefreshToken("expired", TimeSpan.FromDays(7), now.AddDays(-8));
        user.IssueRefreshToken("rotated", TimeSpan.FromDays(7), now.AddDays(-2)).Revoke(now.AddDays(-1), "active");
        user.IssueRefreshToken("logged-out", TimeSpan.FromDays(7), now.AddDays(-2)).Revoke(now.AddDays(-1));
        user.IssueRefreshToken("active", TimeSpan.FromDays(7), now.AddDays(-1));

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<MasarDbContext>();
            context.Users.Add(user);
            await context.SaveChangesAsync();
        }

        (await LoadedTokensAsync(users => users.GetByIdAsync(user.Id))).Should().BeEquivalentTo("active");
        (await LoadedTokensAsync(users => users.GetByPasswordResetTokenHashAsync("reset")))
            .Should().BeEquivalentTo("active");
        (await LoadedTokensAsync(users => users.GetByRefreshTokenHashAsync("rotated")))
            .Should().BeEquivalentTo("rotated", "active");
    }

    // A new scope each time: tokens already tracked by a context would show up regardless of the filter.
    private async Task<IEnumerable<string>> LoadedTokensAsync(Func<IUserRepository, Task<User?>> load)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var user = await load(scope.ServiceProvider.GetRequiredService<IUserRepository>());
        return user!.RefreshTokens.Select(t => t.TokenHash).ToList();
    }
}
