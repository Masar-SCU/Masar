namespace Masar.Application.Common.Interfaces;

/// <summary>
/// Sends transactional auth emails. Implementations log delivery failures
/// instead of throwing: the user row is already committed when these run,
/// and a provider outage must not turn registration into a 500 or reveal
/// (through a different status) whether an address has an account. The
/// student can always ask for another email.
/// </summary>
public interface IEmailSender
{
    Task SendVerificationEmailAsync(string toEmail, string verificationToken, CancellationToken ct = default);

    Task SendPasswordResetEmailAsync(string toEmail, string resetToken, CancellationToken ct = default);
}
