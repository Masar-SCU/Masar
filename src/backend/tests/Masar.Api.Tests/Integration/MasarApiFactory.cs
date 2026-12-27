using Masar.Application.Common.Interfaces;
using Masar.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Masar.Api.Tests.Integration;

/// <summary>Captures auth emails instead of sending them, so tests can follow the links.</summary>
public sealed class CapturingEmailSender : IEmailSender
{
    public List<(string To, string Token)> Verifications { get; } = [];
    public List<(string To, string Token)> PasswordResets { get; } = [];

    public Task SendVerificationEmailAsync(string toEmail, string verificationToken, CancellationToken ct = default)
    {
        lock (Verifications) Verifications.Add((toEmail, verificationToken));
        return Task.CompletedTask;
    }

    public Task SendPasswordResetEmailAsync(string toEmail, string resetToken, CancellationToken ct = default)
    {
        lock (PasswordResets) PasswordResets.Add((toEmail, resetToken));
        return Task.CompletedTask;
    }
}

/// <summary>The system clock, which tests can move forward.</summary>
public sealed class AdjustableClock : TimeProvider
{
    private TimeSpan _offset;

    public void Advance(TimeSpan by) => _offset += by;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _offset;
}

/// <summary>
/// Hosts the real pipeline (middleware, auth, rate limiting, controllers)
/// over an in-memory database. Each instance gets its own database.
/// </summary>
public sealed class MasarApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"masar-tests-{Guid.NewGuid()}";

    public CapturingEmailSender Emails { get; } = new();
    public AdjustableClock Clock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("AccountPurge:Enabled", "false");
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.UseSetting("Database:SeedOnStartup", "false");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<MasarDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<MasarDbContext>));
            services.AddDbContext<MasarDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    public HttpClient CreateWebClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        client.DefaultRequestHeaders.Add("X-Masar-Client", "web");
        return client;
    }
}
