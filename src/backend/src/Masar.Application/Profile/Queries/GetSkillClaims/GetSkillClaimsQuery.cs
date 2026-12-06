using Masar.Application.Common.Interfaces;
using MediatR;

namespace Masar.Application.Profile.Queries.GetSkillClaims;

public record GetSkillClaimsQuery(Guid UserId) : IRequest<IReadOnlyList<SkillClaimDto>>;

public class GetSkillClaimsQueryHandler(IStudentProfileRepository profiles, ICatalogueReader catalogue)
    : IRequestHandler<GetSkillClaimsQuery, IReadOnlyList<SkillClaimDto>>
{
    public async Task<IReadOnlyList<SkillClaimDto>> Handle(GetSkillClaimsQuery request, CancellationToken ct)
    {
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        var claims = await profiles.GetSkillClaimsAsync(profile.Id, ct);
        var skills = await catalogue.GetSkillsAsync(claims.Select(c => c.SkillId), ct);
        return claims.ToDtos(skills);
    }
}
