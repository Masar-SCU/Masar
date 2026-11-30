using FluentAssertions;
using Masar.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Masar.Api.Tests.Middleware;

public class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WhenValidHeaderProvided_EchoesCorrelationId()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = "req_abc-123.45";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        context.Items[CorrelationIdMiddleware.ItemsKey].Should().Be("req_abc-123.45");
        context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString().Should().Be("req_abc-123.45");
    }

    [Theory]
    [InlineData("bad\r\ninjected-header")]
    [InlineData("invalid spaces here")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")] // 65 chars > 64
    public async Task InvokeAsync_WhenInvalidHeaderProvided_ReplacesWithGeneratedGuid(string invalidHeader)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdMiddleware.HeaderName] = invalidHeader;
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        var assigned = context.Items[CorrelationIdMiddleware.ItemsKey]?.ToString();
        assigned.Should().NotBe(invalidHeader);
        Guid.TryParse(assigned, out _).Should().BeTrue();
        context.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString().Should().Be(assigned);
    }
}
