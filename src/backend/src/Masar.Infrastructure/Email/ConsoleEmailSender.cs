using Masar.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Masar.Infrastructure.Email;

/// <summary>
/// Dev-only stand-in for real email delivery. Logs the link in Development
/// so local testing works with zero external dependencies, and suppresses
/// token/PII logging everywhere else. Outside Development configure
/// <c>Email:Provider=Brevo</c> instead.
/// </summary>
public class ConsoleEmailSender : IEmailSender
{
    private readonly ILogger<ConsoleEmailSender> _logger;
    private readonly string _appBaseUrl;
    private readonly bool _isDevelopment;

    public ConsoleEmailSender(
        ILogger<ConsoleEmailSender> logger,
        IConfiguration? configuration = null,
        IOptions<EmailOptions>? options = null)
    {
        _logger = logger;
        _appBaseUrl = options?.Value.AppBaseUrl ?? new EmailOptions().AppBaseUrl;
        var envName = configuration?["ASPNETCORE_ENVIRONMENT"]
            ?? configuration?["DOTNET_ENVIRONMENT"]
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        _isDevelopment = string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase);
    }

    public Task SendVerificationEmailAsync(string toEmail, string verificationToken, CancellationToken ct = default)
    {
        Log("Verification", toEmail, EmailTemplates.VerificationLink(_appBaseUrl, verificationToken));
        return Task.CompletedTask;
    }

    public Task SendPasswordResetEmailAsync(string toEmail, string resetToken, CancellationToken ct = default)
    {
        Log("Password reset", toEmail, EmailTemplates.PasswordResetLink(_appBaseUrl, resetToken));
        return Task.CompletedTask;
    }

    private void Log(string kind, string toEmail, string link)
    {
        if (_isDevelopment)
        {
            _logger.LogInformation("[DEV EMAIL] {Kind} link for {Email}: {Link}", kind, toEmail, link);
        }
        else
        {
            _logger.LogWarning(
                "[EMAIL] {Kind} email NOT delivered: no email provider configured (set Email:Provider). " +
                "Token logging is suppressed outside Development.",
                kind);
        }
    }
}
