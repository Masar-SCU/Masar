using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using MediatR;

namespace Masar.Application.Profile.Commands.DeleteSkillClaim;

public record DeleteSkillClaimCommand(Guid UserId, int SkillId) : IRequest;

public class DeleteSkillClaimCommandHandler(IStudentProfileRepository profiles)
    : IRequestHandler<DeleteSkillClaimCommand>
{
    public async Task Handle(DeleteSkillClaimCommand request, CancellationToken ct)
    {
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        var claims = await profiles.GetSkillClaimsAsync(profile.Id, ct);
        var claim = claims.FirstOrDefault(c => c.SkillId == request.SkillId)
            ?? throw new NotFoundException("You have not rated this skill.");

        profiles.RemoveSkillClaim(claim);
        await profiles.SaveChangesAsync(ct);
    }
}
