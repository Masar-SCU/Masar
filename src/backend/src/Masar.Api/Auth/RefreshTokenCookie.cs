using Masar.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace Masar.Api.Auth;

public class RefreshCookieOptions
{
    public const string SectionName = "Auth:RefreshCookie";

    public string Name { get; set; } = "refreshToken";

    /// <summary>
    /// Contract §1 default is Lax. Hosts where the SPA and API are cross-site
    /// (e.g. separate *.azurecontainerapps.io apps, R-26) must use None, which
    /// browsers only accept together with Secure.
    /// </summary>
    public SameSiteMode SameSite { get; set; } = SameSiteMode.Lax;

    public bool Secure { get; set; } = true;
}

/// <summary>
/// Reads and writes the HttpOnly refresh-token cookie (contract §1, §4). The
/// cookie is scoped to /api/auth so it only travels on auth calls, and is
/// never readable from JavaScript.
/// </summary>
public class RefreshTokenCookie
{
    public const string CookiePath = "/api/auth";

    private readonly RefreshCookieOptions _options;
    private readonly ITokenService _tokenService;

    public RefreshTokenCookie(IOptions<RefreshCookieOptions> options, ITokenService tokenService)
    {
        _options = options.Value;
        _tokenService = tokenService;

        if (_options.SameSite == SameSiteMode.None && !_options.Secure)
        {
            throw new InvalidOperationException(
                "Auth:RefreshCookie:SameSite=None requires Auth:RefreshCookie:Secure=true; browsers reject it otherwise.");
        }
    }

    public string Name => _options.Name;

    public void Append(HttpResponse response, string rawRefreshToken) =>
        response.Cookies.Append(_options.Name, rawRefreshToken, BuildOptions(_tokenService.RefreshTokenLifetime));

    public string? Read(HttpRequest request) =>
        request.Cookies.TryGetValue(_options.Name, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;

    // Deletion only works when Path/SameSite/Secure match the original cookie.
    public void Delete(HttpResponse response) =>
        response.Cookies.Delete(_options.Name, BuildOptions(maxAge: null));

    private CookieOptions BuildOptions(TimeSpan? maxAge) => new()
    {
        HttpOnly = true,
        Secure = _options.Secure,
        SameSite = _options.SameSite,
        Path = CookiePath,
        MaxAge = maxAge,
        IsEssential = true,
    };
}
