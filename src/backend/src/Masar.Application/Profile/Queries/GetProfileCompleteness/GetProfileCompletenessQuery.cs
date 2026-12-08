using Masar.Application.Common.Interfaces;
using Masar.Domain.Services;
using MediatR;

namespace Masar.Application.Profile.Queries.GetProfileCompleteness;

public record GetProfileCompletenessQuery(Guid UserId) : IRequest<ProfileCompletenessDto>;

public class GetProfileCompletenessQueryHandler(IStudentProfileRepository profiles)
    : IRequestHandler<GetProfileCompletenessQuery, ProfileCompletenessDto>
{
    public async Task<ProfileCompletenessDto> Handle(GetProfileCompletenessQuery request, CancellationToken ct)
    {
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        var counts = await profiles.CountAsync(profile.Id, ct);

        var result = ProfileCompleteness.Calculate(new ProfileCompleteness.Inputs(
            SkillsRated: counts.Skills,
            Interests: counts.Interests,
            AcademicYearSet: profile.AcademicYear is not null,
            // hours_per_week is NOT NULL with the spec default of 5, so a
            // weekly goal always exists; the student can only change it.
            HoursPerWeekSet: true,
            Courses: counts.Courses,
            VerifiedSkills: counts.VerifiedSkills));

        return new ProfileCompletenessDto(result.Percentage, result.Missing);
    }
}
