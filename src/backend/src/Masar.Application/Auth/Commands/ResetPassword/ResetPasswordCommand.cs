using FluentValidation;
using MediatR;
using Masar.Application.Auth.Common;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;

namespace Masar.Application.Auth.Commands.ResetPassword;

public record ResetPasswordCommand(string Token, string NewPassword) : IRequest;

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(256);
        RuleFor(x => x.NewPassword).ValidNewPassword();
    }
}

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand>
{
    private readonly IUserRepository _users;
    private readonly IOneTimeTokenService _oneTimeTokens;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _clock;

    public ResetPasswordCommandHandler(
        IUserRepository users,
        IOneTimeTokenService oneTimeTokens,
        IPasswordHasher passwordHasher,
        TimeProvider clock)
    {
        _users = users;
        _oneTimeTokens = oneTimeTokens;
        _passwordHasher = passwordHasher;
        _clock = clock;
    }

    public async Task Handle(ResetPasswordCommand request, CancellationToken ct)
    {
        var tokenHash = _oneTimeTokens.Hash(request.Token);
        var user = await _users.GetByPasswordResetTokenHashAsync(tokenHash, ct);

        var now = _clock.GetUtcNow();

        // Same 404 as verify-email: unknown, expired and already-used tokens
        // are indistinguishable to the caller. Checked before hashing, which
        // is deliberately slow and wasted on a token that cannot be used.
        if (user is null || user.IsDeletionScheduled || !user.CanResetPassword(tokenHash, now))
        {
            throw new NotFoundException("Reset token is invalid or has expired.");
        }

        user.ResetPassword(tokenHash, _passwordHasher.Hash(request.NewPassword), now);
        await _users.SaveChangesAsync(ct);
    }
}
