using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Masar.Infrastructure.Persistence;
using Masar.Infrastructure.Persistence.Seeding;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Masar.Api.Tests.Integration;

/// <summary>
/// One API host per test class instance, with the committed catalogue
/// snapshot (seed/*.v1.json) loaded, and helpers to sign students in.
/// </summary>
public abstract class StudentApiTestBase : IAsyncLifetime
{
    protected const string Password = "student-password";

    protected MasarApiFactory Factory { get; } = new();
    protected HttpClient Anonymous { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        Anonymous = Factory.CreateWebClient();

        var directory = CatalogueSeed.FindDirectory(AppContext.BaseDirectory);
        directory.Should().NotBeNull("the repository's seed/ folder should be found above the test binaries");
        var seed = await CatalogueSeed.LoadAsync(directory!);

        await using var scope = Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<CatalogueSeeder>().SeedAsync(seed);
    }

    public Task DisposeAsync()
    {
        Anonymous.Dispose();
        Factory.Dispose();
        return Task.CompletedTask;
    }

    /// <summary>Registers, verifies and logs in a student; the client sends their access token.</summary>
    protected async Task<HttpClient> SignInStudentAsync(string email)
    {
        var register = await Anonymous.PostAsJsonAsync(
            "/api/auth/register", new { email, password = Password, academicYear = 3 });
        register.StatusCode.Should().Be(HttpStatusCode.Created);

        var token = Factory.Emails.Verifications.Last(v => v.To == email).Token;
        (await Anonymous.PostAsJsonAsync("/api/auth/verify-email", new { token }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        var login = await Anonymous.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var accessToken = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();

        var client = Factory.CreateWebClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    protected async Task<T> QueryDbAsync<T>(Func<MasarDbContext, T> query)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return query(scope.ServiceProvider.GetRequiredService<MasarDbContext>());
    }

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(expected, body);
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    protected static IEnumerable<string?> ErrorFields(JsonElement problem) =>
        problem.GetProperty("details").EnumerateArray().Select(d => d.GetProperty("field").GetString());
}
