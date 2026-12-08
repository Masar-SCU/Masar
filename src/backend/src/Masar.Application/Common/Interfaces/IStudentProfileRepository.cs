using Masar.Domain.Entities;

namespace Masar.Application.Common.Interfaces;

/// <summary>
/// Student-owned data, always reached through the caller's own user id: no
/// method here takes a profile id the client could have chosen.
/// </summary>
public interface IStudentProfileRepository
{
    /// <summary>
    /// Loads the caller's profile, creating it with the spec defaults on first
    /// use. Throws UnauthenticatedException if the account is gone or is
    /// scheduled for deletion.
    /// </summary>
    Task<StudentProfile> GetOrCreateAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Stages a new profile; it is saved with the rest of the unit of work.</summary>
    void Add(StudentProfile profile);

    Task<List<StudentInterest>> GetInterestsAsync(Guid profileId, CancellationToken ct = default);
    void AddInterest(StudentInterest interest);
    void RemoveInterest(StudentInterest interest);

    Task<List<StudentSkill>> GetSkillClaimsAsync(Guid profileId, CancellationToken ct = default);
    void AddSkillClaim(StudentSkill claim);
    void RemoveSkillClaim(StudentSkill claim);

    Task<List<StudentCourse>> GetCoursesAsync(Guid profileId, CancellationToken ct = default);
    void AddCourse(StudentCourse course);
    void RemoveCourse(StudentCourse course);

    Task<ProfileCounts> CountAsync(Guid profileId, CancellationToken ct = default);

    /// <summary>Commits pending changes. Called once per use case, at the end of the handler.</summary>
    Task SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>Row counts behind the completeness score (docs/05-features-mvp.md §5.1).</summary>
public sealed record ProfileCounts(int Skills, int VerifiedSkills, int Interests, int Courses);
