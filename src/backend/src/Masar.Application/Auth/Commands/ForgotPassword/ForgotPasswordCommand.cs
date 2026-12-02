using FluentValidation;
using MediatR;
using Masar.Application.Auth.Common;
using Masar.Application.Common.Interfaces;

namespace Masar.Application.Auth.Commands.ForgotPassword;

public record ForgotPasswordCommand(string Email) : IRequest;

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

/// <summary>
/// Always completes silently so the response never reveals whether the
/// address has an account (NFR-06).
/// </summary>
public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand>
{
    private readonly IUserRepository _users;
    private readonly IOneTimeTokenService _oneTimeTokens;
    private readonly IEmailSender _emailSender;
    private readonly TimeProvider _clock;

    public ForgotPasswordCommandHandler(
        IUserRepository users,
        IOneTimeTokenService oneTimeTokens,
        IEmailSender emailSender,
        TimeProvider clock)
    {
        _users = users;
        _oneTimeTokens = oneTimeTokens;
        _emailSender = emailSender;
        _clock = clock;
    }

    public async Task Handle(ForgotPasswordCommand request, CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(normalizedEmail, ct);

        if (user is null || user.IsDeletionScheduled)
        {
            return;
        }

        var reset = _oneTimeTokens.Create();
        user.IssuePasswordReset(reset.Hash, _clock.GetUtcNow().Add(AuthTokenLifetimes.PasswordReset));
        await _users.SaveChangesAsync(ct);

        await _emailSender.SendPasswordResetEmailAsync(user.Email, reset.RawValue, ct);
    }
}
