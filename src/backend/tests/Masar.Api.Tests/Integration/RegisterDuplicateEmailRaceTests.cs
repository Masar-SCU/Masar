using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Masar.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Masar.Api.Tests.Integration;

/// <summary>
/// The in-memory database enforces no unique indexes, so an interceptor fails
/// the save the way PostgreSQL does when a parallel request inserted first.
/// </summary>
public class RegisterDuplicateEmailRaceTests : IDisposable
{
    private readonly MasarApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("IX_users_Email", HttpStatusCode.Conflict, "CONFLICT")]
    [InlineData("IX_users_EmailVerificationTokenHash", HttpStatusCode.InternalServerError, "INTERNAL_ERROR")]
    public async Task Register_WhenTheSaveViolatesAUniqueIndex_OnlyTheEmailIndexIsAConflict(
        string indexName, HttpStatusCode expectedStatus, string expectedCode)
    {
        using var host = _factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.ConfigureDbContext<MasarDbContext>(options =>
                options.AddInterceptors(new UniqueViolationInterceptor(indexName)))));
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Add("X-Masar-Client", "web");

        var response = await client.PostAsJsonAsync(
            "/api/auth/register", new { email = "raced@ci.suez.edu.eg", password = "password-123", academicYear = 2 });

        response.StatusCode.Should().Be(expectedStatus);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("code").GetString().Should().Be(expectedCode);
        _factory.Emails.Verifications.Should().BeEmpty("a failed registration must not send email");
    }

    private sealed class UniqueViolationInterceptor(string indexName) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            throw new DbUpdateException(
                "Save failed.",
                new PostgresException(
                    "duplicate key value violates unique constraint",
                    "ERROR",
                    "ERROR",
                    PostgresErrorCodes.UniqueViolation,
                    constraintName: indexName));
    }
}
