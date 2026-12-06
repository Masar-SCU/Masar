using Masar.Application.Common.Exceptions;
using Masar.Application.Common.Interfaces;
using Masar.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Masar.Infrastructure.Persistence.Repositories;

public class StudentProfileRepository(MasarDbContext context, TimeProvider clock) : IStudentProfileRepository
{
    public async Task<StudentProfile> GetOrCreateAsync(Guid userId, CancellationToken ct = default)
    {
        var profile = await context.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == userId, ct);
        if (profile is not null)
        {
            return profile;
        }

        // A token can outlive its account by up to its 15-minute lifetime;
        // never create a profile for a user that is gone or being purged.
        var active = await context.Users.AnyAsync(u => u.Id == userId && u.DeletionScheduledAt == null, ct);
        if (!active)
        {
            throw new UnauthenticatedException("Session is no longer valid.");
        }

        profile = StudentProfile.Create(userId, clock.GetUtcNow());
        context.StudentProfiles.Add(profile);
        try
        {
            await context.SaveChangesAsync(ct);
            return profile;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // A parallel first request created it; use that one.
            context.Entry(profile).State = EntityState.Detached;
            return await context.StudentProfiles.FirstAsync(p => p.UserId == userId, ct);
        }
    }

    public void Add(StudentProfile profile) => context.StudentProfiles.Add(profile);

    public Task<List<StudentInterest>> GetInterestsAsync(Guid profileId, CancellationToken ct = default) =>
        context.StudentInterests.Where(i => i.ProfileId == profileId).ToListAsync(ct);

    public void AddInterest(StudentInterest interest) => context.StudentInterests.Add(interest);

    public void RemoveInterest(StudentInterest interest) => context.StudentInterests.Remove(interest);

    public Task<List<StudentSkill>> GetSkillClaimsAsync(Guid profileId, CancellationToken ct = default) =>
        context.StudentSkills.Where(s => s.ProfileId == profileId).ToListAsync(ct);

    public void AddSkillClaim(StudentSkill claim) => context.StudentSkills.Add(claim);

    public void RemoveSkillClaim(StudentSkill claim) => context.StudentSkills.Remove(claim);

    public Task<List<StudentCourse>> GetCoursesAsync(Guid profileId, CancellationToken ct = default) =>
        context.StudentCourses.Where(c => c.ProfileId == profileId).ToListAsync(ct);

    public void AddCourse(StudentCourse course) => context.StudentCourses.Add(course);

    public void RemoveCourse(StudentCourse course) => context.StudentCourses.Remove(course);

    public async Task<ProfileCounts> CountAsync(Guid profileId, CancellationToken ct = default)
    {
        var skills = context.StudentSkills.Where(s => s.ProfileId == profileId);

        // Sequential on purpose: a DbContext runs one query at a time.
        var skillCount = await skills.CountAsync(ct);
        var verified = await skills.CountAsync(s => s.CalibratedLevel != null || s.EvidenceVerified, ct);
        var interests = await context.StudentInterests.CountAsync(i => i.ProfileId == profileId, ct);
        var courses = await context.StudentCourses.CountAsync(c => c.ProfileId == profileId, ct);

        return new ProfileCounts(skillCount, verified, interests, courses);
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => context.SaveChangesAsync(ct);
}
