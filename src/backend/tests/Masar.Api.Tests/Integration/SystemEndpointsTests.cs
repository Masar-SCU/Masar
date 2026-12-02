using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace Masar.Api.Tests.Integration;

public class SystemEndpointsTests : IClassFixture<MasarApiFactory>
{
    private readonly HttpClient _client;

    public SystemEndpointsTests(MasarApiFactory factory)
    {
        _client = factory.CreateWebClient();
    }

    [Fact]
    public async Task Meta_ReturnsVersionHandshake()
    {
        var response = await _client.GetAsync("/api/meta");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("contractVersion").GetString().Should().Be("2.1.0");
        body.GetProperty("contentVersion").GetInt32().Should().Be(1);
        body.GetProperty("algorithmVersion").GetString().Should().NotBeNullOrEmpty();
        body.GetProperty("demoMode").GetBoolean().Should().BeFalse();
    }

    [Theory]
    [InlineData("GET", "/api/roadmap")]
    [InlineData("POST", "/api/roadmap/regenerate")]
    [InlineData("PATCH", "/api/roadmap/items/42")]
    public async Task LegacyRoadmap_Returns410WithSuccessorLink(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Gone);
        response.Headers.GetValues("Link").Should().ContainSingle("</api/path>; rel=\"successor-version\"");
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("code").GetString().Should().Be("ENDPOINT_DEPRECATED");
        body.GetProperty("status").GetInt32().Should().Be(410);
    }
}
