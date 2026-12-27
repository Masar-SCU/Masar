namespace Masar.Application.Auth.Common;

public static class AuthTokenLifetimes
{
    /// <summary>R-25: verification links stop working after 24 hours.</summary>
    public static readonly TimeSpan EmailVerification = TimeSpan.FromHours(24);

    /// <summary>Reset links are short-lived: they grant a password change without the old password.</summary>
    public static readonly TimeSpan PasswordReset = TimeSpan.FromHours(1);

    /// <summary>
    /// A rotated token replayed within this window is still rejected, but not
    /// treated as theft: two tabs refreshing at once look exactly like that.
    /// </summary>
    public static readonly TimeSpan RefreshReuseGrace = TimeSpan.FromSeconds(10);
}
