using Masar.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Masar.Infrastructure.Email;

/// <summary>
/// Dev-only stand-in for real email delivery. Logs the verification link
/// in Development so local testing works with zero external dependencies,
/// while suppressing token/PII logging in non-Development environments.
/// </summary>
public class ConsoleEmailSender : IEmailSender
{
    private readonly ILogger<ConsoleEmailSender> _logger;
    private readonly bool _isDevelopment;

    public ConsoleEmailSender(
        ILogger<ConsoleEmailSender> logger,
        IConfiguration? configuration = null)
    {
        _logger = logger;
        var envName = configuration?["ASPNETCORE_ENVIRONMENT"]
            ?? configuration?["DOTNET_ENVIRONMENT"]
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        _isDevelopment = string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase);
    }

    public Task SendVerificationEmailAsync(string toEmail, string verificationToken, CancellationToken ct = default)
    {
        if (_isDevelopment)
        {
            _logger.LogInformation(
                "[DEV EMAIL] Verification link for {Email}: /verify-email?token={Token}",
                toEmail, verificationToken);
        }
        else
        {
            _logger.LogInformation(
                "[EMAIL] Verification email queued (token logging suppressed outside Development).");
        }

        return Task.CompletedTask;
    }
}
