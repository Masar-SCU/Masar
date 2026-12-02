using MediatR;
using Masar.Application.Accounts.Commands.PurgeDeletedAccounts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Masar.Infrastructure.BackgroundJobs;

public class AccountPurgeOptions
{
    public const string SectionName = "AccountPurge";

    /// <summary>Upper bound keeps the job inside the 30-day retention window (and PeriodicTimer's limit).</summary>
    public static readonly TimeSpan MaxInterval = TimeSpan.FromDays(1);

    public bool Enabled { get; set; } = true;
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(6);

    public bool HasValidInterval => Interval > TimeSpan.Zero && Interval <= MaxInterval;
}

/// <summary>
/// Periodically hard-deletes accounts past the 30-day deletion window (R-27).
/// Runs once shortly after startup and then on a fixed interval, so a
/// scale-to-zero host still purges whenever it wakes. The delete is a single
/// idempotent statement, so overlapping replicas are harmless.
/// </summary>
public class AccountPurgeService : BackgroundService
{
    private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly AccountPurgeOptions _options;
    private readonly ILogger<AccountPurgeService> _logger;

    public AccountPurgeService(
        IServiceScopeFactory scopeFactory,
        IOptions<AccountPurgeOptions> options,
        ILogger<AccountPurgeService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Account purge job is disabled.");
            return;
        }

        try
        {
            await Task.Delay(StartupDelay, stoppingToken);

            using var timer = new PeriodicTimer(_options.Interval);
            do
            {
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutting down.
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var purged = await sender.Send(new PurgeDeletedAccountsCommand(), ct);

            if (purged > 0)
            {
                _logger.LogInformation("Account purge removed {Count} account(s).", purged);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Never let one failed run (e.g. DB asleep) kill the host; the
            // next tick retries.
            _logger.LogError(ex, "Account purge run failed.");
        }
    }
}
