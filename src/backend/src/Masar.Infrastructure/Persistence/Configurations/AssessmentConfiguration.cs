using Masar.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Masar.Infrastructure.Persistence.Configurations;

public class AssessmentQuestionConfiguration : IEntityTypeConfiguration<AssessmentQuestion>
{
    public const string Table = "assessment_questions";

    public void Configure(EntityTypeBuilder<AssessmentQuestion> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Id).UseIdentityAlwaysColumn();

        builder.Property(q => q.Code).HasMaxLength(AssessmentQuestion.CodeMaxLength).IsRequired();
        builder.HasIndex(q => q.Code).IsUnique();
        builder.HasEnumCheck(q => q.Category, Table);
        builder.Property(q => q.Prompt).HasMaxLength(AssessmentQuestion.PromptMaxLength).IsRequired();
        builder.Property(q => q.MinLabel).HasMaxLength(AssessmentQuestion.LabelMaxLength).IsRequired();
        builder.Property(q => q.MaxLabel).HasMaxLength(AssessmentQuestion.LabelMaxLength).IsRequired();
        builder.Property(q => q.IsActive).HasDefaultValue(true);

        // Display order is unique among live items; retired ones keep theirs.
        builder.HasIndex(q => q.Sequence).IsUnique().HasFilter("\"IsActive\"");
        builder.ToTable(Table, t => t.HasCheckConstraint("ck_assessment_questions_sequence", "\"Sequence\" > 0"));
    }
}

public class AssessmentAttemptConfiguration : IEntityTypeConfiguration<AssessmentAttempt>
{
    public const string Table = "assessment_attempts";
    public const string OneInProgressIndex = "ux_assessment_attempts_one_in_progress";

    public void Configure(EntityTypeBuilder<AssessmentAttempt> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(a => a.Id);
        builder.Property(a => a.StartedAt).IsRequired();
        builder.HasEnumCheck(a => a.Status, Table);

        builder.HasOne<StudentProfile>()
            .WithMany()
            .HasForeignKey(a => a.ProfileId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(a => a.ProfileId);

        // At most one attempt in progress per student: two tabs starting the
        // assessment at once must resume the same attempt, not fork it.
        builder.HasIndex(a => a.ProfileId, OneInProgressIndex)
            .IsUnique()
            .HasFilter("\"Status\" = 'in_progress'");

        builder.HasMany(a => a.Answers)
            .WithOne()
            .HasForeignKey(a => a.AttemptId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(a => a.Answers).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class AssessmentAnswerConfiguration : IEntityTypeConfiguration<AssessmentAnswer>
{
    public const string Table = "assessment_answers";

    public void Configure(EntityTypeBuilder<AssessmentAnswer> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(a => a.Id);
        builder.HasRangeCheck(
            Table, nameof(AssessmentAnswer.LikertScore), AssessmentAttempt.MinScore, AssessmentAttempt.MaxScore);
        builder.Property(a => a.AnsweredAt).IsRequired();

        builder.HasOne<AssessmentQuestion>()
            .WithMany()
            .HasForeignKey(a => a.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Leads with AttemptId, so it also serves the attempt foreign key.
        builder.HasIndex(a => new { a.AttemptId, a.QuestionId }).IsUnique();
        builder.HasIndex(a => a.QuestionId);
    }
}
