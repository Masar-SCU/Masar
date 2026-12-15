using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Masar.Infrastructure.Persistence.Seeding;

/// <summary>
/// Opt-in catalogue seeding at API startup, for local Docker Compose stacks
/// where nobody runs <c>dotnet run -- seed</c> by hand. Deployed environments
/// keep seeding as an explicit pipeline step instead.
/// </summary>
public static class CatalogueStartupSeed
{
    public const string EnabledKey = "Database:SeedOnStartup";
    public const string DirectoryKey = "Database:SeedDirectory";

    /// <summary>
    /// Seeds from <paramref name="directory"/>, or from the repository's seed/
    /// folder found above the working directory when none is given. Throws
    /// when no snapshot is found or it is invalid, so a misconfigured stack
    /// fails at startup instead of serving an empty catalogue.
    /// </summary>
    public static async Task RunAsync(IServiceProvider services, string? directory, CancellationToken ct = default)
    {
        var resolved = string.IsNullOrWhiteSpace(directory)
            ? CatalogueSeed.FindDirectory(Directory.GetCurrentDirectory())
            : directory;

        if (resolved is null || !File.Exists(Path.Combine(resolved, CatalogueSeed.SkillsFile)))
        {
            throw new InvalidOperationException(
                $"{EnabledKey} is true but no {CatalogueSeed.SkillsFile} was found in " +
                $"'{resolved ?? Directory.GetCurrentDirectory()}'. Set {DirectoryKey} to the seed folder.");
        }

        await using var scope = services.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(CatalogueStartupSeed));
        logger.LogInformation("Seeding catalogue on startup from {Directory}...", resolved);

        var seed = await CatalogueSeed.LoadAsync(resolved, ct);
        var report = await scope.ServiceProvider.GetRequiredService<CatalogueSeeder>().SeedAsync(seed, ct);
        logger.LogInformation(
            report.NoChanges ? "Catalogue already matches {Directory}." : "Catalogue seeded from {Directory}.",
            resolved);
    }
}
