namespace Masar.Application.Common.Interfaces;

/// <param name="RawValue">Goes into the email link; never persisted.</param>
/// <param name="Hash">SHA-256 of <paramref name="RawValue"/>; the only form stored.</param>
public record OneTimeToken(string RawValue, string Hash);

/// <summary>
/// High-entropy single-use tokens for email verification and password reset.
/// </summary>
public interface IOneTimeTokenService
{
    OneTimeToken Create();

    string Hash(string rawValue);
}
