using FluentValidation;
using MediatR;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;

namespace Masar.Application.Auth.Commands.VerifyEmail;

public record VerifyEmailCommand(string Token) : IRequest;

public class VerifyEmailCommandValidator : AbstractValidator<VerifyEmailCommand>
{
    public VerifyEmailCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(256);
    }
}

public class VerifyEmailCommandHandler : IRequestHandler<VerifyEmailCommand>
{
    private readonly IUserRepository _users;
    private readonly IOneTimeTokenService _oneTimeTokens;
    private readonly TimeProvider _clock;

    public VerifyEmailCommandHandler(
        IUserRepository users,
        IOneTimeTokenService oneTimeTokens,
        TimeProvider clock)
    {
        _users = users;
        _oneTimeTokens = oneTimeTokens;
        _clock = clock;
    }

    public async Task Handle(VerifyEmailCommand request, CancellationToken ct)
    {
        var tokenHash = _oneTimeTokens.Hash(request.Token);
        var user = await _users.GetByEmailVerificationTokenHashAsync(tokenHash, ct);

        // Same rule as reset-password: a one-time token never acts on an
        // account that is waiting to be purged.
        if (user is null
            || user.IsDeletionScheduled
            || !user.ConfirmEmail(tokenHash, _clock.GetUtcNow()))
        {
            throw new NotFoundException("Verification token is invalid or has expired.");
        }

        await _users.SaveChangesAsync(ct);
    }
}
