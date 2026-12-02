using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Xunit;

namespace Masar.Api.Tests.Integration;

public class RegisterRateLimitTests : IDisposable
{
    private readonly MasarApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Register_AfterTenPerHourFromOneIp_Returns429WithAccurateRetryAfter()
    {
        using var client = _factory.CreateWebClient();

        for (var i = 0; i < 10; i++)
        {
            var ok = await client.PostAsJsonAsync(
                "/api/auth/register", new { email = $"student{i}@ci.suez.edu.eg", password = "password-123", academicYear = 2 });
            ok.StatusCode.Should().Be(HttpStatusCode.Created, $"registration {i + 1} is within the limit");
        }

        var limited = await client.PostAsJsonAsync(
            "/api/auth/register", new { email = "student10@ci.suez.edu.eg", password = "password-123", academicYear = 2 });

        limited.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        _factory.Emails.Verifications.Should().HaveCount(10, "a rejected registration must not send email");

        // The register window is one hour, not the 15 minutes the other
        // policies use, so Retry-After has to come from the limiter.
        var retryAfter = int.Parse(limited.Headers.GetValues("Retry-After").Single());
        retryAfter.Should().BeGreaterThan(900).And.BeLessThanOrEqualTo(3600);
    }

    [Fact]
    public async Task Register_LimitIsSeparateFromEmailDispatchLimit()
    {
        using var client = _factory.CreateWebClient();

        // Exhaust the 3 / 15 min email-dispatch budget...
        for (var i = 0; i < 3; i++)
        {
            await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "nobody@x.com" });
        }
        (await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "nobody@x.com" }))
            .StatusCode.Should().Be(HttpStatusCode.TooManyRequests);

        // ...and registration from the same IP still works.
        var register = await client.PostAsJsonAsync(
            "/api/auth/register", new { email = "fresh@ci.suez.edu.eg", password = "password-123", academicYear = 2 });
        register.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
