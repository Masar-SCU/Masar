using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Masar.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Masar.Infrastructure.Email;

/// <summary>
/// Sends transactional email through Brevo's REST API (OD-9; free tier is
/// 300 emails/day). Failures are logged, not thrown — see <see cref="IEmailSender"/>.
/// Recipient addresses and tokens never appear in logs.
/// </summary>
public class BrevoEmailSender : IEmailSender
{
    public const string BaseAddress = "https://api.brevo.com/";
    private const string SendPath = "v3/smtp/email";

    private readonly HttpClient _http;
    private readonly EmailOptions _options;
    private readonly ILogger<BrevoEmailSender> _logger;

    public BrevoEmailSender(HttpClient http, IOptions<EmailOptions> options, ILogger<BrevoEmailSender> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public Task SendVerificationEmailAsync(string toEmail, string verificationToken, CancellationToken ct = default) =>
        SendAsync(
            toEmail,
            EmailTemplates.Verification(EmailTemplates.VerificationLink(_options.AppBaseUrl, verificationToken)),
            "verification",
            ct);

    public Task SendPasswordResetEmailAsync(string toEmail, string resetToken, CancellationToken ct = default) =>
        SendAsync(
            toEmail,
            EmailTemplates.PasswordReset(EmailTemplates.PasswordResetLink(_options.AppBaseUrl, resetToken)),
            "password-reset",
            ct);

    private async Task SendAsync(string toEmail, EmailMessage message, string kind, CancellationToken ct)
    {
        var payload = new BrevoSendRequest(
            new BrevoContact(_options.FromAddress!, _options.FromName),
            [new BrevoContact(toEmail, null)],
            message.Subject,
            message.HtmlBody,
            message.TextBody);

        using var request = new HttpRequestMessage(HttpMethod.Post, SendPath)
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("api-key", _options.ApiKey);
        request.Headers.Add("accept", "application/json");

        try
        {
            using var response = await _http.SendAsync(request, ct);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Brevo rejected {Kind} email with HTTP {StatusCode}.",
                    kind, (int)response.StatusCode);
                return;
            }

            _logger.LogInformation("Sent {Kind} email via Brevo.", kind);
        }
        catch (Exception ex) when (ex is HttpRequestException
            || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            _logger.LogError(ex, "Brevo request for {Kind} email failed.", kind);
        }
    }

    private sealed record BrevoContact(
        [property: JsonPropertyName("email")] string Email,
        [property: JsonPropertyName("name"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Name);

    private sealed record BrevoSendRequest(
        [property: JsonPropertyName("sender")] BrevoContact Sender,
        [property: JsonPropertyName("to")] IReadOnlyList<BrevoContact> To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("htmlContent")] string HtmlContent,
        [property: JsonPropertyName("textContent")] string TextContent);
}
