using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Masar.Infrastructure.Security;

public class TokenService : ITokenService
{
    private readonly JwtSettings _settings;

    public TokenService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
    }

    public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(_settings.RefreshTokenTtlDays);

    public AccessTokenResult GenerateAccessToken(User user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddSeconds(_settings.AccessTokenTtlSeconds);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: credentials);

        var raw = new JwtSecurityTokenHandler().WriteToken(token);

        return new AccessTokenResult(raw, _settings.AccessTokenTtlSeconds);
    }

    // The raw value is handed to the client once; only its hash is stored.
    public string GenerateRefreshTokenValue() => SecureTokens.Generate();

    public string HashRefreshToken(string rawToken) => SecureTokens.Hash(rawToken);
}
