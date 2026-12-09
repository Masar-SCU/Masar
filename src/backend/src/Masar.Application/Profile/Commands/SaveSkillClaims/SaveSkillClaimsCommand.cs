using FluentValidation;
using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Common;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using MediatR;
using ValidationException = Masar.Application.Common.Exceptions.ValidationException;

namespace Masar.Application.Profile.Commands.SaveSkillClaims;

/// <summary>
/// Writes the student's skill ratings. <paramref name="ReplaceAll"/> is the
/// PUT (claims not listed are removed); otherwise it is the PATCH upsert.
/// Students rate skills themselves: a new claim is always <c>self</c>, and
/// re-rating keeps the source a placement or course mapping gave it.
/// </summary>
public record SaveSkillClaimsCommand(Guid UserId, IReadOnlyList<SkillClaimInput>? Claims, bool ReplaceAll)
    : IRequest<SaveSkillClaimsResult>;

public class SaveSkillClaimsCommandValidator : AbstractValidator<SaveSkillClaimsCommand>
{
    public const int MaxClaims = 200;

    public SaveSkillClaimsCommandValidator()
    {
        RuleFor(x => x.Claims)
            .NotNull()
            .Must(claims => claims!.Count <= MaxClaims)
            .WithMessage($"At most {MaxClaims} skills per request.")
            .Must(claims => claims!.Where(c => c is not null).Select(c => c.SkillId).Distinct().Count()
                == claims!.Count(c => c is not null))
            .WithMessage("Each skill may appear only once.");

        RuleForEach(x => x.Claims).NotNull().ChildRules(claim =>
        {
            claim.RuleFor(c => c.SkillId).GreaterThan(0);
            claim.RuleFor(c => c.SelfLevel).InclusiveBetween(Proficiency.Min, Proficiency.Max);
            claim.RuleFor(c => c.EvidenceUrl)
                .MaximumLength(StudentSkill.EvidenceUrlMaxLength)
                .Must(url => BeHttpUrl(url!))
                .When(c => !string.IsNullOrWhiteSpace(c.EvidenceUrl))
                .WithMessage("Must be an absolute http(s) URL.");
        });
    }

    private static bool BeHttpUrl(string url) =>
        Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}

public class SaveSkillClaimsCommandHandler(
    IStudentProfileRepository profiles,
    ICatalogueReader catalogue,
    TimeProvider clock) : IRequestHandler<SaveSkillClaimsCommand, SaveSkillClaimsResult>
{
    public async Task<SaveSkillClaimsResult> Handle(SaveSkillClaimsCommand request, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var inputs = request.Claims!;
        var profile = await profiles.GetOrCreateAsync(request.UserId, ct);
        var existing = (await profiles.GetSkillClaimsAsync(profile.Id, ct)).ToDictionary(c => c.SkillId);
        var skills = await catalogue.GetSkillsAsync(inputs.Select(c => c.SkillId).Concat(existing.Keys), ct);

        // A retired skill may keep the claim it already has, but cannot gain new ones.
        var unknown = inputs
            .Select((input, index) => (input, index))
            .Where(x => !skills.TryGetValue(x.input.SkillId, out var skill)
                || (!skill.IsActive && !existing.ContainsKey(x.input.SkillId)))
            .Select(x => new ErrorDetail($"claims[{x.index}].skillId", "Unknown skill."))
            .ToList();
        if (unknown.Count > 0)
        {
            throw new ValidationException(unknown);
        }

        var updated = 0;
        var result = new Dictionary<int, StudentSkill>(existing);

        foreach (var input in inputs)
        {
            var level = (short)input.SelfLevel;
            if (existing.TryGetValue(input.SkillId, out var claim))
            {
                var before = (claim.SelfLevel, claim.EvidenceUrl);
                claim.Update(level, claim.Source, input.EvidenceUrl, now);
                if (before != (claim.SelfLevel, claim.EvidenceUrl))
                {
                    updated++;
                }
            }
            else
            {
                claim = StudentSkill.Claim(profile.Id, input.SkillId, level, SkillClaimSource.Self, input.EvidenceUrl, now);
                profiles.AddSkillClaim(claim);
                result[input.SkillId] = claim;
                updated++;
            }
        }

        if (request.ReplaceAll)
        {
            var keep = inputs.Select(c => c.SkillId).ToHashSet();
            foreach (var stale in existing.Values.Where(c => !keep.Contains(c.SkillId)))
            {
                profiles.RemoveSkillClaim(stale);
                result.Remove(stale.SkillId);
                updated++;
            }
        }

        await profiles.SaveChangesAsync(ct);
        return new SaveSkillClaimsResult(updated, result.Values.ToDtos(skills));
    }
}
