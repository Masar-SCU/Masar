using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Masar.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Masar.Api.Tests.Integration;

/// <summary>Database:SeedOnStartup, which Docker Compose turns on for local stacks.</summary>
public class StartupSeedTests
{
    private static string SeedDirectory()
    {
        var directory = CatalogueSeed.FindDirectory(AppContext.BaseDirectory);
        directory.Should().NotBeNull("the repository's seed/ folder should be found above the test binaries");
        return directory!;
    }

    [Fact]
    public async Task Startup_WithSeedOnStartup_ServesCatalogueWithoutManualSeed()
    {
        using var factory = new MasarApiFactory();
        using var seeded = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting(CatalogueStartupSeed.EnabledKey, "true");
            builder.UseSetting(CatalogueStartupSeed.DirectoryKey, SeedDirectory());
        });
        using var client = seeded.CreateClient();

        var skills = await client.GetFromJsonAsync<JsonElement>("/api/skills?pageSize=1");
        skills.GetProperty("totalCount").GetInt32().Should().BeGreaterThan(0);

        var courses = await client.GetFromJsonAsync<JsonElement>("/api/courses");
        courses.ValueKind.Should().Be(JsonValueKind.Array);
        courses.GetArrayLength().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Startup_WithoutSeedOnStartup_LeavesCatalogueEmpty()
    {
        using var factory = new MasarApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/skills?pageSize=1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("totalCount").GetInt32().Should().Be(0);
    }

    [Fact]
    public void Startup_WithSeedOnStartupAndMissingDirectory_FailsWithClearError()
    {
        using var factory = new MasarApiFactory();
        using var misconfigured = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting(CatalogueStartupSeed.EnabledKey, "true");
            builder.UseSetting(CatalogueStartupSeed.DirectoryKey, Path.Combine(Path.GetTempPath(), $"no-seed-{Guid.NewGuid()}"));
        });

        var act = () => misconfigured.CreateClient();

        act.Should().Throw<Exception>()
            .Where(ex => ex.ToString().Contains("Set Database:SeedDirectory to the seed folder"));
    }
}
