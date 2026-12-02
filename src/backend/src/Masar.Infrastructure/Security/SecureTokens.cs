using System.Security.Cryptography;
using System.Text;

namespace Masar.Infrastructure.Security;

/// <summary>Shared primitives for opaque bearer tokens (refresh, verification, reset).</summary>
internal static class SecureTokens
{
    /// <summary>256 bits of randomness, base64url-encoded so it is safe in URLs and cookies.</summary>
    public static string Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .Replace("=", "");
    }

    /// <summary>
    /// SHA-256, hex-encoded. A plain hash (no salt, no stretching) is enough
    /// because the input already carries 256 bits of entropy.
    /// </summary>
    public static string Hash(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
