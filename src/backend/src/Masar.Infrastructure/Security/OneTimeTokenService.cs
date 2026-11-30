using Masar.Application.Common.Interfaces;

namespace Masar.Infrastructure.Security;

public class OneTimeTokenService : IOneTimeTokenService
{
    public OneTimeToken Create()
    {
        var raw = SecureTokens.Generate();
        return new OneTimeToken(raw, SecureTokens.Hash(raw));
    }

    public string Hash(string rawValue) => SecureTokens.Hash(rawValue);
}
