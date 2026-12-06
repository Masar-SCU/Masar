using Masar.Application.Common.Interfaces;
using MediatR;

namespace Masar.Application.Profile.Queries.GetPreferences;

public record GetConsentQuery(Guid UserId) : IRequest<ConsentPreferencesDto>;

public record GetNotificationPreferencesQuery(Guid UserId) : IRequest<NotificationPreferencesDto>;

public class GetPreferencesQueryHandler(IStudentProfileRepository profiles)
    : IRequestHandler<GetConsentQuery, ConsentPreferencesDto>,
      IRequestHandler<GetNotificationPreferencesQuery, NotificationPreferencesDto>
{
    public async Task<ConsentPreferencesDto> Handle(GetConsentQuery request, CancellationToken ct) =>
        (await profiles.GetOrCreateAsync(request.UserId, ct)).ToConsentDto();

    public async Task<NotificationPreferencesDto> Handle(GetNotificationPreferencesQuery request, CancellationToken ct) =>
        (await profiles.GetOrCreateAsync(request.UserId, ct)).ToNotificationDto();
}
