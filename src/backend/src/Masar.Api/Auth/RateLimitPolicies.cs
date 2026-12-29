namespace Masar.Api.Auth;

public static class RateLimitPolicies
{
    /// <summary>5 attempts / 15 min per IP (contract §3).</summary>
    public const string Login = "login";

    /// <summary>
    /// 3 requests / 15 min per IP for endpoints that send email. Protects
    /// inboxes from being flooded and the 300/day free-tier quota (OD-9).
    /// </summary>
    public const string EmailDispatch = "email-dispatch";

    /// <summary>
    /// 10 registrations / hour per IP. Each registration sends a verification
    /// email, so this caps how fast one client can spend the Brevo quota. It is
    /// separate from, and looser than, <see cref="EmailDispatch"/> because many
    /// students on campus Wi-Fi share one public IP and sign up together.
    /// </summary>
    public const string Register = "register";

    /// <summary>
    /// 10 attempts / 15 min per IP for redeeming a reset token. Looser than
    /// <see cref="Login"/> because of shared campus IPs.
    /// </summary>
    public const string PasswordReset = "password-reset";
}
