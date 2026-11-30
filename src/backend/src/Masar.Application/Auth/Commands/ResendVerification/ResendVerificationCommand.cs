using FluentValidation;
using MediatR;
using Masar.Application.Auth.Common;
using Masar.Application.Common.Interfaces;

namespace Masar.Application.Auth.Commands.ResendVerification;

public record ResendVerificationCommand(string Email) : IRequest;

public class ResendVerificationCommandValidator : AbstractValidator<ResendVerificationCommand>
{
    public ResendVerificationCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}

/// <summary>
/// Always completes silently: the caller gets the same 202 whether the
/// address is unknown, already verified, or pending — so the endpoint cannot
/// be used to enumerate accounts (NFR-06).
/// </summary>
public class ResendVerificationCommandHandler : IRequestHandler<ResendVerificationCommand>
{
    private readonly IUserRepository _users;
    private readonly IOneTimeTokenService _oneTimeTokens;
    private readonly IEmailSender _emailSender;
    private readonly TimeProvider _clock;

    public ResendVerificationCommandHandler(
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

    public async Task Handle(ResendVerificationCommand request, CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(normalizedEmail, ct);

        if (user is null || user.EmailConfirmed || user.IsDeletionScheduled)
        {
            return;
        }

        var verification = _oneTimeTokens.Create();
        user.IssueEmailVerification(
            verification.Hash,
            _clock.GetUtcNow().Add(AuthTokenLifetimes.EmailVerification));
        await _users.SaveChangesAsync(ct);

        await _emailSender.SendVerificationEmailAsync(user.Email, verification.RawValue, ct);
    }
}
