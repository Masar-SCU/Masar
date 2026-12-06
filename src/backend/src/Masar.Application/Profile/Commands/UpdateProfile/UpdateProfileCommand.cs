using FluentValidation;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using MediatR;

namespace Masar.Application.Profile.Commands.UpdateProfile;

/// <summary>
/// Replaces the editable profile fields and the interest selection.
/// <c>dailyGoalMinutes</c> is not accepted: it is always derived from
/// <c>hoursPerWeek</c>.
/// </summary>
public record UpdateProfileCommand(
    Guid UserId,
    int? AcademicYear,
    int? HoursPerWeek,
    string? Timezone,
    string? CareerGoalText,
    IReadOnlyList<string>? Interests) : IRequest<StudentProfileDto>;

public class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x.AcademicYear).NotNull().InclusiveBetween(1, 5);
        RuleFor(x => x.HoursPerWeek)
            .NotNull()
            .InclusiveBetween(StudentProfile.MinHoursPerWeek, StudentProfile.MaxHoursPerWeek)
            .WithMessage($"Must be between {StudentProfile.MinHoursPerWeek} and {StudentProfile.MaxHoursPerWeek}.");
        RuleFor(x => x.Timezone)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(StudentProfile.TimezoneMaxLength)
            .Must(timezone => BeIanaTimezone(timezone!))
            .WithMessage("Must be an IANA timezone such as Africa/Cairo.");
        RuleFor(x => x.CareerGoalText)
            .Must(text => text is null || text.Trim().Length <= StudentProfile.CareerGoalMaxLength)
            .WithMessage($"Must be at most {StudentProfile.CareerGoalMaxLength} characters.");

        RuleFor(x => x.Interests).NotNull();
        RuleForEach(x => x.Interests)
            .Must(InterestCatalogue.Contains)
            .WithMessage($"Must be one of: {string.Join(", ", InterestCatalogue.Codes)}.");
        RuleFor(x => x.Interests)
            .Must(list => list!.Select(i => i?.Trim().ToLowerInvariant()).Distinct().Count() == list!.Count)
            .When(x => x.Interests is not null)
            .WithMessage("Interests must not repeat.");
    }

    // Windows ids ("Egypt Standard Time") resolve on Linux too; HasIanaId
    // keeps the stored value portable and what the streak engine expects.
    private static bool BeIanaTimezone(string timezone) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(timezone.Trim(), out var zone) && zone.HasIanaId;
}

public class UpdateProfileCommandHandler(IStudentProfileRepository profiles, TimeProvider clock)
    : IRequestHandler<UpdateProfileCommand, StudentProfileDto>
{
    public async Task<StudentProfileDto> Handle(UpdateProfileCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);

        // The validator guarantees every value below is present and in range.
        profile.UpdateDetails(
            (short?)request.AcademicYear,
            (short)request.HoursPerWeek!.Value,
            request.Timezone!,
            request.CareerGoalText,
            now);

        var wanted = request.Interests!.Select(i => i.Trim().ToLowerInvariant()).ToHashSet();
        var current = await profiles.GetInterestsAsync(profile.Id, ct);

        foreach (var interest in current.Where(i => !wanted.Contains(i.Interest)))
        {
            profiles.RemoveInterest(interest);
        }

        foreach (var code in wanted.Except(current.Select(i => i.Interest)))
        {
            profiles.AddInterest(StudentInterest.Create(profile.Id, code, now));
        }

        await profiles.SaveChangesAsync(ct);
        return profile.ToDto(wanted);
    }
}
