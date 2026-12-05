using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Masar.Infrastructure.Persistence.Seeding;

/// <summary>
/// <c>dotnet run --project src/backend/src/Masar.Api -- seed [--dir path]</c>.
/// Loads the frozen catalogue snapshot into the configured database. Safe to
/// re-run; the database schema must already be migrated.
/// </summary>
public static class CatalogueSeedCommand
{
    public const string Name = "seed";

    public static async Task<int> RunAsync(IServiceProvider services, string[] args, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(CatalogueSeedCommand));

        var dirIndex = Array.IndexOf(args, "--dir");
        var directory = dirIndex >= 0 && dirIndex + 1 < args.Length
            ? args[dirIndex + 1]
            : CatalogueSeed.FindDirectory(Directory.GetCurrentDirectory());

        if (directory is null || !File.Exists(Path.Combine(directory, CatalogueSeed.SkillsFile)))
        {
            // dotnet run starts in the project folder, so a relative --dir rarely means what it seems.
            logger.LogError(
                "No {File} found in {Directory}. Pass an absolute --dir <path-to-seed>, or omit it to search upwards.",
                CatalogueSeed.SkillsFile,
                directory is null ? Directory.GetCurrentDirectory() : Path.GetFullPath(directory));
            return 2;
        }

        try
        {
            var seed = await CatalogueSeed.LoadAsync(directory, ct);
            var seeder = scope.ServiceProvider.GetRequiredService<CatalogueSeeder>();
            var report = await seeder.SeedAsync(seed, ct);
            logger.LogInformation(
                report.NoChanges ? "Catalogue already matches {Directory}." : "Catalogue seeded from {Directory}.",
                directory);
            return 0;
        }
        // ArgumentException: a domain guard the validator does not mirror yet.
        // Either way the transaction rolls back, so nothing was written.
        catch (Exception ex) when (ex is InvalidDataException or System.Text.Json.JsonException or ArgumentException)
        {
            logger.LogError("{Message}", ex.Message);
            return 1;
        }
    }
}
