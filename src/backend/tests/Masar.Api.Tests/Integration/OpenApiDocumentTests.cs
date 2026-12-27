using System.Net;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace Masar.Api.Tests.Integration;

/// <summary>The TypeScript client is generated from this document, so every route must be in it.</summary>
public class OpenApiDocumentTests : IDisposable
{
    private readonly MasarApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Theory]
    [InlineData("/api/profile", "get", "put")]
    [InlineData("/api/profile/completeness", "get")]
    [InlineData("/api/profile/skills", "get", "put", "patch")]
    [InlineData("/api/profile/skills/{skillId}", "delete")]
    [InlineData("/api/profile/courses", "get", "put", "patch")]
    [InlineData("/api/profile/consent", "get", "put")]
    [InlineData("/api/profile/notifications", "get", "put")]
    [InlineData("/api/skills", "get")]
    [InlineData("/api/courses", "get")]
    [InlineData("/api/assessments", "post")]
    [InlineData("/api/assessments/{id}/answers", "put")]
    public async Task Document_ListsEveryProfileCatalogueAndAssessmentRoute(string path, params string[] methods)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var paths = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("paths");
        paths.TryGetProperty(path, out var operations).Should().BeTrue($"{path} should be documented");
        operations.EnumerateObject().Select(o => o.Name).Should().Contain(methods);
    }

    [Theory]
    [InlineData("/api/profile/skills/{skillId}", "delete", "404")]
    [InlineData("/api/assessments/{id}/answers", "put", "404")]
    [InlineData("/api/assessments/{id}/answers", "put", "409")]
    public async Task Document_DescribesErrorBodies(string path, string method, string status)
    {
        using var client = _factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));

        document.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method)
            .GetProperty("responses").GetProperty(status).GetProperty("content")
            .GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString()
            .Should().Be("#/components/schemas/ProblemEnvelope");
    }
}
