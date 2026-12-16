using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Masar.Infrastructure.Persistence;
using Masar.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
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
        using var seeded = SeededFrom(factory, SeedDirectory());
        using var client = seeded.CreateClient();

        var skills = await client.GetFromJsonAsync<JsonElement>("/api/skills?pageSize=1");
        skills.GetProperty("totalCount").GetInt32().Should().BeGreaterThan(0);

        var courses = await client.GetFromJsonAsync<JsonElement>("/api/courses");
        courses.ValueKind.Should().Be(JsonValueKind.Array);
        courses.GetArrayLength().Should().BeGreaterThan(0);
    }

    private static WebApplicationFactory<Program> SeededFrom(MasarApiFactory factory, string directory) =>
        factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting(CatalogueStartupSeed.EnabledKey, "true");
            builder.UseSetting(CatalogueStartupSeed.DirectoryKey, directory);
        });

    [Fact]
    public async Task Startup_WithSeedOnStartup_LetsAStudentStartTheAssessment()
    {
        using var factory = new MasarApiFactory();
        using var seeded = SeededFrom(factory, SeedDirectory());
        using var anonymous = seeded.CreateClient();
        const string email = "startup-seed@ci.suez.edu.eg";
        const string password = "student-password";

        (await anonymous.PostAsJsonAsync("/api/auth/register", new { email, password, academicYear = 3 }))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        var token = factory.Emails.Verifications.Last(v => v.To == email).Token;
        (await anonymous.PostAsJsonAsync("/api/auth/verify-email", new { token }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        var login = await anonymous.PostAsJsonAsync("/api/auth/login", new { email, password });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var accessToken = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();

        using var student = seeded.CreateClient();
        student.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var response = await student.PostAsync("/api/assessments", null);

        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        (await response.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("questions").GetArrayLength().Should().Be(22);
    }

    [Fact]
    public void Startup_WithEmptySkillsSnapshot_FailsAndKeepsTheExistingCatalogue()
    {
        using var factory = new MasarApiFactory();
        using var seeded = SeededFrom(factory, SeedDirectory());
        seeded.CreateClient().Dispose();

        (int Active, int Prerequisites, int Relations) Counts()
        {
            using var scope = seeded.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<MasarDbContext>();
            return (db.Skills.Count(s => s.IsActive), db.SkillPrerequisites.Count(), db.SkillRelations.Count());
        }

        var before = Counts();
        before.Active.Should().BeGreaterThan(0);
        before.Prerequisites.Should().BeGreaterThan(0);
        before.Relations.Should().BeGreaterThan(0);

        var emptied = Directory.CreateTempSubdirectory("masar-empty-seed-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(emptied, CatalogueSeed.SkillsFile), """{ "version": "v1", "skills": [] }""");
            foreach (var file in new[] { CatalogueSeed.CoursesFile, CatalogueSeed.AssessmentFile })
            {
                File.Copy(Path.Combine(SeedDirectory(), file), Path.Combine(emptied, file));
            }

            using var restarted = SeededFrom(factory, emptied);
            var act = () => restarted.CreateClient();

            act.Should().Throw<Exception>().Where(ex => ex.ToString().Contains("lists no skills"));
            Counts().Should().Be(before);
        }
        finally
        {
            Directory.Delete(emptied, recursive: true);
        }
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
