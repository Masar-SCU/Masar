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
}
