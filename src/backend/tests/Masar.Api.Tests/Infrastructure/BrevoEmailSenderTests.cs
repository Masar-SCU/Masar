using System.Net;
using System.Text.Json;
using FluentAssertions;
using Masar.Infrastructure.Email;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Masar.Api.Tests.Infrastructure;

public class BrevoEmailSenderTests
{
    private sealed class StubHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status);
        }
    }

    private readonly ILogger<BrevoEmailSender> _logger = Substitute.For<ILogger<BrevoEmailSender>>();

    private BrevoEmailSender Create(StubHandler handler) => new(
        new HttpClient(handler) { BaseAddress = new Uri(BrevoEmailSender.BaseAddress) },
        Options.Create(new EmailOptions
        {
            Provider = EmailOptions.BrevoProvider,
            ApiKey = "test-api-key",
            FromAddress = "no-reply@masar.app",
            FromName = "Masar",
            AppBaseUrl = "https://masar.app/",
        }),
        _logger);

    [Fact]
    public async Task SendVerificationEmailAsync_PostsToBrevoWithApiKeyAndLink()
    {
        var handler = new StubHandler(HttpStatusCode.Created);

        await Create(handler).SendVerificationEmailAsync("student@suez.edu.eg", "tok_en-123");

        handler.Request!.Method.Should().Be(HttpMethod.Post);
        handler.Request.RequestUri.Should().Be(new Uri("https://api.brevo.com/v3/smtp/email"));
        handler.Request.Headers.GetValues("api-key").Should().ContainSingle("test-api-key");

        using var json = JsonDocument.Parse(handler.Body!);
        var root = json.RootElement;
        root.GetProperty("sender").GetProperty("email").GetString().Should().Be("no-reply@masar.app");
        root.GetProperty("to")[0].GetProperty("email").GetString().Should().Be("student@suez.edu.eg");
        root.GetProperty("textContent").GetString()
            .Should().Contain("https://masar.app/verify-email?token=tok_en-123");
        root.GetProperty("htmlContent").GetString().Should().Contain("verify-email?token=tok_en-123");
    }

    [Fact]
    public async Task SendPasswordResetEmailAsync_UsesResetLink()
    {
        var handler = new StubHandler(HttpStatusCode.Created);

        await Create(handler).SendPasswordResetEmailAsync("student@suez.edu.eg", "reset-123");

        handler.Body.Should().Contain("https://masar.app/reset-password?token=reset-123");
    }

    [Fact]
    public async Task Send_WhenProviderRejects_DoesNotThrowAndDoesNotLogRecipient()
    {
        var handler = new StubHandler(HttpStatusCode.Unauthorized);

        var act = () => Create(handler).SendVerificationEmailAsync("student@suez.edu.eg", "secret-token");

        await act.Should().NotThrowAsync();
        _logger.Received(1).Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Is<object>(state =>
                !state.ToString()!.Contains("student@suez.edu.eg")
                && !state.ToString()!.Contains("secret-token")),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }
}
