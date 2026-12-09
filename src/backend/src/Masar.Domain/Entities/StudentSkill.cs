using Masar.Domain.Common;
using Masar.Domain.Enums;

namespace Masar.Domain.Entities;

/// <summary>
/// A student's claim about a skill. It seeds assumed atoms; the operational
/// level is derived from atom progress, never read from this row directly.
/// </summary>
public class StudentSkill
{
    public const int EvidenceUrlMaxLength = 2048;

    public Guid Id { get; private set; }
    public Guid ProfileId { get; private set; }
    public int SkillId { get; private set; }
    public short SelfLevel { get; private set; }
    public short? CalibratedLevel { get; private set; }
    public SkillClaimSource Source { get; private set; }
    public string? EvidenceUrl { get; private set; }
    public bool EvidenceVerified { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Backed by something other than the student's word: a placement result
    /// or reviewed evidence. Counts toward profile completeness (§5.1).
    /// </summary>
    public bool IsVerified => CalibratedLevel is not null || EvidenceVerified;

    private StudentSkill() { } // EF Core

    public static StudentSkill Claim(
        Guid profileId,
        int skillId,
        short selfLevel,
        SkillClaimSource source,
        string? evidenceUrl,
        DateTimeOffset now)
    {
        var claim = new StudentSkill { Id = Guid.NewGuid(), ProfileId = profileId, SkillId = skillId };
        claim.Update(selfLevel, source, evidenceUrl, now);
        return claim;
    }

    /// <summary>Re-rates the claim. Changing the evidence link drops its verification.</summary>
    public void Update(short selfLevel, SkillClaimSource source, string? evidenceUrl, DateTimeOffset now)
    {
        evidenceUrl = string.IsNullOrWhiteSpace(evidenceUrl) ? null : evidenceUrl.Trim();
        if (evidenceUrl is not null
            && (evidenceUrl.Length > EvidenceUrlMaxLength
                || !Uri.TryCreate(evidenceUrl, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)))
        {
            throw new ArgumentException("Evidence must be an absolute http(s) URL.", nameof(evidenceUrl));
        }

        if (evidenceUrl != EvidenceUrl)
        {
            EvidenceVerified = false;
        }

        SelfLevel = Proficiency.Ensure(selfLevel, nameof(selfLevel));
        Source = source;
        EvidenceUrl = evidenceUrl;
        UpdatedAt = now;
    }

    public void Calibrate(short level, DateTimeOffset now)
    {
        CalibratedLevel = Proficiency.Ensure(level, nameof(level));
        UpdatedAt = now;
    }

    public void VerifyEvidence(DateTimeOffset now)
    {
        if (EvidenceUrl is null)
        {
            throw new InvalidOperationException("There is no evidence to verify.");
        }

        EvidenceVerified = true;
        UpdatedAt = now;
    }
}
