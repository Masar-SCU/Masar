using Masar.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Masar.Infrastructure.Persistence.Configurations;

// Everything under a student cascades from users: the account purge deletes
// users in bulk and must take their data with them (see UserRepository).

public class StudentProfileConfiguration : IEntityTypeConfiguration<StudentProfile>
{
    public const string Table = "student_profiles";

    public void Configure(EntityTypeBuilder<StudentProfile> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(p => p.Id);

        builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<StudentProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(p => p.UserId).IsUnique();

        builder.HasRangeCheck(Table, nameof(StudentProfile.AcademicYear), 1, 5);

        builder.Property(p => p.HoursPerWeek).HasDefaultValue(StudentProfile.DefaultHoursPerWeek);
        builder.HasRangeCheck(
            Table, nameof(StudentProfile.HoursPerWeek), StudentProfile.MinHoursPerWeek, StudentProfile.MaxHoursPerWeek);

        builder.Property(p => p.Timezone)
            .HasMaxLength(StudentProfile.TimezoneMaxLength)
            .HasDefaultValue(StudentProfile.DefaultTimezone)
            .IsRequired();

        builder.Property(p => p.CareerGoalText).HasMaxLength(StudentProfile.CareerGoalMaxLength);

        builder.Property(p => p.OnboardingStep).HasDefaultValue((short)1);
        builder.HasRangeCheck(Table, nameof(StudentProfile.OnboardingStep), 1, StudentProfile.OnboardingSteps);

        builder.Property(p => p.ConsentAdvisorVisibility).HasDefaultValue(false);
        builder.Property(p => p.ConsentResearchUse).HasDefaultValue(false);
        builder.Property(p => p.EmailStreakReminders).HasDefaultValue(false);
        builder.Property(p => p.EmailWeeklyDigest).HasDefaultValue(false);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();

        builder.Ignore(p => p.DailyGoalMinutes);
    }
}

public class StudentSkillConfiguration : IEntityTypeConfiguration<StudentSkill>
{
    public const string Table = "student_skills";

    public void Configure(EntityTypeBuilder<StudentSkill> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(s => s.Id);

        builder.HasRangeCheck(Table, nameof(StudentSkill.SelfLevel), 0, 5);
        builder.HasRangeCheck(Table, nameof(StudentSkill.CalibratedLevel), 0, 5);
        builder.HasEnumCheck(s => s.Source, Table);

        builder.Property(s => s.EvidenceUrl).HasMaxLength(StudentSkill.EvidenceUrlMaxLength);
        builder.Property(s => s.EvidenceVerified).HasDefaultValue(false);
        builder.Property(s => s.UpdatedAt).IsRequired();
        builder.Ignore(s => s.IsVerified);

        builder.HasOne<StudentProfile>()
            .WithMany()
            .HasForeignKey(s => s.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Skill>()
            .WithMany()
            .HasForeignKey(s => s.SkillId)
            .OnDelete(DeleteBehavior.Restrict);

        // Leads with ProfileId, so it also serves ix_student_skill_profile.
        builder.HasIndex(s => new { s.ProfileId, s.SkillId }).IsUnique();
        builder.HasIndex(s => s.SkillId);
    }
}

public class StudentInterestConfiguration : IEntityTypeConfiguration<StudentInterest>
{
    public void Configure(EntityTypeBuilder<StudentInterest> builder)
    {
        builder.ToTable("student_interests");
        builder.HasKey(i => new { i.ProfileId, i.Interest });
        builder.Property(i => i.Interest).HasMaxLength(StudentInterest.CodeMaxLength);
        builder.Property(i => i.CreatedAt).IsRequired();

        builder.HasOne<StudentProfile>()
            .WithMany()
            .HasForeignKey(i => i.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public const string Table = "courses";

    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).UseIdentityAlwaysColumn();

        builder.Property(c => c.Code).HasMaxLength(Course.CodeMaxLength).IsRequired();
        builder.HasNormalizedUniqueKey(nameof(Course.Code), "NormalizedCode", Course.CodeMaxLength);
        builder.Property(c => c.Title).HasMaxLength(Course.TitleMaxLength).IsRequired();
        builder.Property(c => c.TitleAr).HasMaxLength(Course.TitleMaxLength);

        builder.HasRangeCheck(Table, nameof(Course.CreditHours), 0, Course.MaxCreditHours);
        builder.HasRangeCheck(Table, nameof(Course.AcademicYear), 1, 5);
        builder.HasRangeCheck(Table, nameof(Course.Term), 1, 3);
        builder.Property(c => c.IsElective).HasDefaultValue(false);
    }
}

public class StudentCourseConfiguration : IEntityTypeConfiguration<StudentCourse>
{
    public void Configure(EntityTypeBuilder<StudentCourse> builder)
    {
        builder.ToTable("student_courses");
        builder.HasKey(c => new { c.ProfileId, c.CourseId });
        builder.Property(c => c.CreatedAt).IsRequired();

        builder.HasOne<StudentProfile>()
            .WithMany()
            .HasForeignKey(c => c.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(c => c.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => c.CourseId);
    }
}
