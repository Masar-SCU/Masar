using Masar.Application.Common.Interfaces;
using MediatR;

namespace Masar.Application.Profile.Queries.GetProfile;

// UserId comes from the caller's access token, never from the request.
public record GetProfileQuery(Guid UserId) : IRequest<StudentProfileDto>;

public class GetProfileQueryHandler(IStudentProfileRepository profiles)
    : IRequestHandler<GetProfileQuery, StudentProfileDto>
{
    public async Task<StudentProfileDto> Handle(GetProfileQuery request, CancellationToken ct)
    {
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        var interests = await profiles.GetInterestsAsync(profile.Id, ct);
        return profile.ToDto(interests.Select(i => i.Interest));
    }
}
