using FluentValidation;
using Masar.Application.Common.Interfaces;
using MediatR;

namespace Masar.Application.Profile.Commands.UpdatePreferences;

// Both flags are required: a PUT that silently turned an omitted flag off
// (or on) would change consent the student never touched (F-31, OD-4).
public record UpdateConsentCommand(Guid UserId, bool? AdvisorVisibility, bool? ResearchUse)
    : IRequest<ConsentPreferencesDto>;

public record UpdateNotificationPreferencesCommand(Guid UserId, bool? EmailStreakReminders, bool? EmailWeeklyDigest)
    : IRequest<NotificationPreferencesDto>;

public class UpdateConsentCommandValidator : AbstractValidator<UpdateConsentCommand>
{
    public UpdateConsentCommandValidator()
    {
        RuleFor(x => x.AdvisorVisibility).NotNull();
        RuleFor(x => x.ResearchUse).NotNull();
    }
}

public class UpdateNotificationPreferencesCommandValidator : AbstractValidator<UpdateNotificationPreferencesCommand>
{
    public UpdateNotificationPreferencesCommandValidator()
    {
        RuleFor(x => x.EmailStreakReminders).NotNull();
        RuleFor(x => x.EmailWeeklyDigest).NotNull();
    }
}

public class UpdatePreferencesCommandHandler(IStudentProfileRepository profiles, TimeProvider clock)
    : IRequestHandler<UpdateConsentCommand, ConsentPreferencesDto>,
      IRequestHandler<UpdateNotificationPreferencesCommand, NotificationPreferencesDto>
{
    public async Task<ConsentPreferencesDto> Handle(UpdateConsentCommand request, CancellationToken ct)
    {
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        profile.SetConsent(request.AdvisorVisibility!.Value, request.ResearchUse!.Value, clock.GetUtcNow());
        await profiles.SaveChangesAsync(ct);
        return profile.ToConsentDto();
    }

    public async Task<NotificationPreferencesDto> Handle(UpdateNotificationPreferencesCommand request, CancellationToken ct)
    {
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        profile.SetEmailPreferences(
            request.EmailStreakReminders!.Value, request.EmailWeeklyDigest!.Value, clock.GetUtcNow());
        await profiles.SaveChangesAsync(ct);
        return profile.ToNotificationDto();
    }
}
