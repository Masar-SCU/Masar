using FluentValidation;
using MediatR;
using Masar.Application.Auth.Common;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;

namespace Masar.Application.Auth.Commands.Register;

public record RegisterCommand(string Email, string Password, int AcademicYear)
    : IRequest<RegisterResponse>;

public record RegisterResponse(Guid UserId);

public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).ValidNewPassword();
        RuleFor(x => x.AcademicYear).InclusiveBetween(1, 5);
    }
}

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, RegisterResponse>
{
    private readonly IUserRepository _users;
    private readonly IStudentProfileRepository _profiles;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IOneTimeTokenService _oneTimeTokens;
    private readonly IEmailSender _emailSender;
    private readonly TimeProvider _clock;

    public RegisterCommandHandler(
        IUserRepository users,
        IStudentProfileRepository profiles,
        IPasswordHasher passwordHasher,
        IOneTimeTokenService oneTimeTokens,
        IEmailSender emailSender,
        TimeProvider clock)
    {
        _users = users;
        _profiles = profiles;
        _passwordHasher = passwordHasher;
        _oneTimeTokens = oneTimeTokens;
        _emailSender = emailSender;
        _clock = clock;
    }

    public async Task<RegisterResponse> Handle(RegisterCommand request, CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var existing = await _users.GetByEmailAsync(normalizedEmail, ct);
        if (existing is not null)
        {
            // Same generic shape as login's failure message — existence of
            // an account is not something an unauthenticated caller learns.
            throw new ConflictException("Unable to complete registration with the details provided.");
        }

        var passwordHash = _passwordHasher.Hash(request.Password);
        var verification = _oneTimeTokens.Create();

        var now = _clock.GetUtcNow();
        var user = User.Register(
            normalizedEmail,
            passwordHash,
            verification.Hash,
            now.Add(AuthTokenLifetimes.EmailVerification),
            now);

        await _users.AddAsync(user, ct);

        // The academic year asked for at sign-up lives on the profile; both
        // rows share one DbContext, so they are saved together or not at all.
        _profiles.Add(StudentProfile.Create(user.Id, now, (short)request.AcademicYear));
        await _users.SaveChangesAsync(ct);

        await _emailSender.SendVerificationEmailAsync(user.Email, verification.RawValue, ct);

        return new RegisterResponse(user.Id);
    }
}
