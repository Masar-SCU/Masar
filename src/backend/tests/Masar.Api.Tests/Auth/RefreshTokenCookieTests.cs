using FluentAssertions;
using Masar.Api.Auth;
using Masar.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Masar.Api.Tests.Auth;

public class RefreshTokenCookieTests
{
    private static RefreshTokenCookie Create(SameSiteMode sameSite = SameSiteMode.Lax, bool secure = true)
    {
        var tokens = Substitute.For<ITokenService>();
        tokens.RefreshTokenLifetime.Returns(TimeSpan.FromDays(7));
        return new RefreshTokenCookie(
            Options.Create(new RefreshCookieOptions { SameSite = sameSite, Secure = secure }),
            tokens);
    }

    [Fact]
    public void Append_WritesHttpOnlySecureCookieScopedToAuthPath()
    {
        var context = new DefaultHttpContext();

        Create(SameSiteMode.None).Append(context.Response, "raw-token");

        var header = context.Response.Headers.SetCookie.ToString().ToLowerInvariant();
        header.Should().Contain("refreshtoken=raw-token")
            .And.Contain("httponly")
            .And.Contain("secure")
            .And.Contain("samesite=none")
            .And.Contain("path=/api/auth")
            .And.Contain($"max-age={(int)TimeSpan.FromDays(7).TotalSeconds}");
    }

    [Fact]
    public void Delete_ExpiresCookieOnSamePath()
    {
        var context = new DefaultHttpContext();

        Create().Delete(context.Response);

        var header = context.Response.Headers.SetCookie.ToString().ToLowerInvariant();
        header.Should().Contain("refreshtoken=;").And.Contain("expires=thu, 01 jan 1970").And.Contain("path=/api/auth");
    }

    [Fact]
    public void Read_ReturnsNullWhenCookieMissing()
    {
        Create().Read(new DefaultHttpContext().Request).Should().BeNull();
    }

    [Fact]
    public void Constructor_RejectsSameSiteNoneWithoutSecure()
    {
        var act = () => Create(SameSiteMode.None, secure: false);

        act.Should().Throw<InvalidOperationException>();
    }
}
