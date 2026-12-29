using FluentValidation;
using MediatR;
using Masar.Application.Auth.Common;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using ValidationException = Masar.Application.Common.Exceptions.ValidationException;

namespace Masar.Application.Auth.Commands.ChangePassword;

// UserId comes from the caller's access token, never from the body.
public record ChangePasswordCommand(Guid UserId, string CurrentPassword, string NewPassword)
    : IRequest<ChangePasswordResponse>;

/// <summary>
/// Changing the password revokes every session, including the caller's; the
/// fresh refresh token keeps the current browser signed in.
/// </summary>
public record ChangePasswordResponse(string RefreshToken);

public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).ExistingPassword();
        RuleFor(x => x.NewPassword)
            .ValidNewPassword()
            .NotEqual(x => x.CurrentPassword)
            .WithMessage("New password must be different from the current password.");
    }
}

public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand, ChangePasswordResponse>
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly PasswordConfirmationGuard _confirmation;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _clock;

    public ChangePasswordCommandHandler(
        IUserRepository users,
        IPasswordHasher passwordHasher,
        PasswordConfirmationGuard confirmation,
        ITokenService tokenService,
        TimeProvider clock)
    {
        _users = users;
        _passwordHasher = passwordHasher;
        _confirmation = confirmation;
        _tokenService = tokenService;
        _clock = clock;
    }

    public async Task<ChangePasswordResponse> Handle(ChangePasswordCommand request, CancellationToken ct)
    {
        var user = await _users.GetByIdAsync(request.UserId, ct);

        if (user is null || user.IsDeletionScheduled)
        {
            throw new UnauthenticatedException("Session is no longer valid.");
        }

        // A wrong current password is a field error, not a 401: the caller's
        // session is fine, and a 401 would make the client try to refresh.
        if (!_confirmation.Verify(user, request.CurrentPassword))
        {
            throw new ValidationException(
                [new ErrorDetail("currentPassword", "Current password is incorrect.")]);
        }

        var now = _clock.GetUtcNow();
        user.ChangePassword(_passwordHasher.Hash(request.NewPassword), now);

        var rawRefreshToken = _tokenService.GenerateRefreshTokenValue();
        var refreshToken = user.IssueRefreshToken(
            _tokenService.HashRefreshToken(rawRefreshToken),
            _tokenService.RefreshTokenLifetime,
            now);
        _users.TrackNewRefreshToken(refreshToken);

        await _users.SaveChangesAsync(ct);

        return new ChangePasswordResponse(rawRefreshToken);
    }
}
