using System.Security.Claims;
using Masar.Application.Common.Exceptions;

namespace Masar.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The caller's user id, read only from their own access token. Student
    /// data is never addressed by an id taken from the route or the body.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new UnauthenticatedException("Session is no longer valid.");
}
