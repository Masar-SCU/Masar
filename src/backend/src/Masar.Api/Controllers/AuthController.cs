using System.Security.Claims;
using Masar.Api.Auth;
using Masar.Api.Contracts;
using Masar.Application.Auth.Commands.ChangePassword;
using Masar.Application.Auth.Commands.DeleteAccount;
using Masar.Application.Auth.Commands.ForgotPassword;
using Masar.Application.Auth.Commands.Login;
using Masar.Application.Auth.Commands.Logout;
using Masar.Application.Auth.Commands.Refresh;
using Masar.Application.Auth.Commands.Register;
using Masar.Application.Auth.Commands.ResendVerification;
using Masar.Application.Auth.Commands.ResetPassword;
using Masar.Application.Auth.Commands.VerifyEmail;
using Masar.Application.Common.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Masar.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly RefreshTokenCookie _refreshCookie;

    public AuthController(ISender mediator, RefreshTokenCookie refreshCookie)
    {
        _mediator = mediator;
        _refreshCookie = refreshCookie;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Register)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(
            new RegisterCommand(request.Email, request.Password, request.AcademicYear),
            ct
        );

        return StatusCode(StatusCodes.Status201Created, new { userId = result.UserId });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    [ProducesResponseType<AuthTokenResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new LoginCommand(request.Email, request.Password), ct);

        _refreshCookie.Append(Response, result.RefreshToken);
        return Ok(new AuthTokenResponse(result.AccessToken, result.ExpiresIn, result.Role));
    }

    /// <summary>Reads the refresh cookie, rotates it, and returns a new access token.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<AuthTokenResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var rawToken = _refreshCookie.Read(Request);
        if (rawToken is null)
        {
            throw new UnauthenticatedException("Refresh token is invalid or expired.");
        }

        RefreshResponse result;
        try
        {
            result = await _mediator.Send(new RefreshCommand(rawToken), ct);
        }
        catch (UnauthenticatedException)
        {
            // A dead cookie is useless to the browser; drop it so the client
            // stops retrying with it. The error envelope is still written.
            _refreshCookie.Delete(Response);
            throw;
        }

        _refreshCookie.Append(Response, result.RefreshToken);
        return Ok(new AuthTokenResponse(result.AccessToken, result.ExpiresIn, result.Role));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var rawToken = _refreshCookie.Read(Request);
        if (rawToken is not null)
        {
            await _mediator.Send(new LogoutCommand(rawToken), ct);
        }

        _refreshCookie.Delete(Response);
        return NoContent();
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken ct)
    {
        await _mediator.Send(new VerifyEmailCommand(request.Token), ct);
        return NoContent();
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.EmailDispatch)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ResendVerification(ResendVerificationRequest request, CancellationToken ct)
    {
        await _mediator.Send(new ResendVerificationCommand(request.Email), ct);
        return Accepted();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.EmailDispatch)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        await _mediator.Send(new ForgotPasswordCommand(request.Email), ct);
        return Accepted();
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        await _mediator.Send(new ResetPasswordCommand(request.Token, request.NewPassword), ct);

        // Every session was revoked; clear this browser's stale cookie too.
        _refreshCookie.Delete(Response);
        return NoContent();
    }

    [HttpPut("password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(
            new ChangePasswordCommand(CurrentUserId(), request.CurrentPassword, request.NewPassword),
            ct);

        // All other sessions are revoked; this browser gets a fresh one.
        _refreshCookie.Append(Response, result.RefreshToken);
        return NoContent();
    }

    [HttpDelete("account")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> DeleteAccount(
        DeleteAccountRequest request,
        CancellationToken ct
    )
    {
        await _mediator.Send(new DeleteAccountCommand(CurrentUserId(), request.Password), ct);

        _refreshCookie.Delete(Response);
        return Accepted();
    }

    // Identity comes from the caller's own token, never from the body or a
    // route parameter — see the contract note on /api/profile.
    private Guid CurrentUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : throw new UnauthenticatedException("Session is no longer valid.");
}
