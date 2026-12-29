using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Masar.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Masar.Api.Tests.Integration;

/// <summary>Every error the pipeline produces carries the contract §2 envelope.</summary>
public class ProblemDetailsTests : IDisposable
{
    private readonly MasarApiFactory _factory = new();
    private readonly HttpClient _client;

    public ProblemDetailsTests() => _client = _factory.CreateWebClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Theory]
    [InlineData("GET", "/api/profile", 401, "UNAUTHENTICATED")]
    [InlineData("GET", "/api/no-such-route", 404, "NOT_FOUND")]
    [InlineData("DELETE", "/api/meta", 405, "METHOD_NOT_ALLOWED")]
    public async Task BodilessError_ReturnsEnvelope(string method, string path, int status, string code)
    {
        var response = await _client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path));

        await AssertEnvelopeAsync(response, status, code);
    }

    [Fact]
    public async Task MissingToken_KeepsBareChallengeHeader()
    {
        var response = await _client.GetAsync("/api/profile");

        response.Headers.WwwAuthenticate.ToString().Should().Be("Bearer");
    }

    [Fact]
    public async Task InvalidToken_Returns401AndSaysWhyInChallengeHeader()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-jwt");

        var response = await _client.GetAsync("/api/profile");

        await AssertEnvelopeAsync(response, 401, "UNAUTHENTICATED");
        response.Headers.WwwAuthenticate.ToString().Should().StartWith("Bearer error=\"invalid_token\"");
    }

    [Fact]
    public async Task WrongRole_Returns403()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AdminToken());

        var response = await _client.GetAsync("/api/profile");

        await AssertEnvelopeAsync(response, 403, "FORBIDDEN");
    }

    [Fact]
    public async Task MalformedJson_Returns400WithDetails()
    {
        using var body = new StringContent("{ not json", Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/auth/login", body);

        await AssertEnvelopeAsync(response, 400, "VALIDATION_FAILED", hasDetails: true);
    }

    [Fact]
    public async Task UnsupportedContentType_Returns415()
    {
        using var body = new StringContent("hello", Encoding.UTF8, "text/plain");

        var response = await _client.PostAsync("/api/auth/login", body);

        await AssertEnvelopeAsync(response, 415, "UNSUPPORTED_MEDIA_TYPE");
    }

    [Fact]
    public async Task CsrfRejection_Returns403()
    {
        using var bare = _factory.CreateClient();
        await AssertEnvelopeAsync(
            await bare.PostAsync("/api/auth/refresh", null), 403, "CSRF_VALIDATION_FAILED");

        _client.DefaultRequestHeaders.Add("Origin", "https://evil.example");
        await AssertEnvelopeAsync(
            await _client.PostAsync("/api/auth/refresh", null), 403, "CSRF_VALIDATION_FAILED");
    }

    [Fact]
    public async Task RateLimited_Returns429()
    {
        HttpResponseMessage response = default!;
        for (var i = 0; i < 4; i++)
        {
            response = await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "nobody@x.com" });
        }

        await AssertEnvelopeAsync(response, 429, "RATE_LIMITED");
        response.Headers.RetryAfter.Should().NotBeNull();
    }

    private string AdminToken()
    {
        using var scope = _factory.Services.CreateScope();
        var user = User.Register("admin@x.com", "hash", "token", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
        // No domain method promotes a user yet, so set the role through EF.
        scope.ServiceProvider.GetRequiredService<MasarDbContext>()
            .Entry(user).Property(u => u.Role).CurrentValue = UserRole.Admin;
        return scope.ServiceProvider.GetRequiredService<ITokenService>().GenerateAccessToken(user).Token;
    }

    private static async Task AssertEnvelopeAsync(
        HttpResponseMessage response, int status, string code, bool hasDetails = false)
    {
        ((int)response.StatusCode).Should().Be(status);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("status").GetInt32().Should().Be(status);
        body.GetProperty("code").GetString().Should().Be(code);
        body.GetProperty("title").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("detail").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("correlationId").GetString()
            .Should().Be(response.Headers.GetValues("X-Correlation-Id").Single());
        body.TryGetProperty("details", out _).Should().Be(hasDetails);
    }
}
