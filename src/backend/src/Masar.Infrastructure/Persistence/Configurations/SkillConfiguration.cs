using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Masar.Infrastructure.Persistence.Configurations;

public class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public const string Table = "skills";

    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).UseIdentityAlwaysColumn();

        builder.Property(s => s.CanonicalName).HasMaxLength(Skill.NameMaxLength).IsRequired();
        builder.HasNormalizedUniqueKey(nameof(Skill.CanonicalName), "NormalizedName", Skill.NameMaxLength);

        builder.Property(s => s.Slug).HasMaxLength(Skill.SlugMaxLength).IsRequired();
        builder.HasIndex(s => s.Slug).IsUnique();
        builder.ToTable(Table, t => t.HasCheckConstraint(
            "ck_skills_slug", "\"Slug\" ~ '^[a-z0-9]+(-[a-z0-9]+)*$'"));

        builder.HasEnumCheck(s => s.Category, Table);
        builder.Property(s => s.Description).HasMaxLength(Skill.DescriptionMaxLength);
        builder.Property(s => s.TypicalLearningHours);
        builder.ToTable(Table, t => t.HasCheckConstraint(
            "ck_skills_typical_learning_hours", "\"TypicalLearningHours\" > 0"));
        builder.Property(s => s.IsActive).HasDefaultValue(true);

        builder.Property(s => s.EscoUri).HasMaxLength(Skill.EscoUriMaxLength);
        builder.Property(s => s.OnetReference).HasMaxLength(Skill.OnetReferenceMaxLength);
    }
}

public class SkillAliasConfiguration : IEntityTypeConfiguration<SkillAlias>
{
    public const string Table = "skill_aliases";

    public void Configure(EntityTypeBuilder<SkillAlias> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).UseIdentityAlwaysColumn();

        builder.Property(a => a.Alias).HasMaxLength(SkillAlias.AliasMaxLength).IsRequired();
        builder.HasNormalizedUniqueKey(nameof(SkillAlias.Alias), "NormalizedAlias", SkillAlias.AliasMaxLength);
        builder.HasEnumCheck(a => a.Source, Table);

        builder.HasOne<Skill>()
            .WithMany()
            .HasForeignKey(a => a.SkillId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(a => a.SkillId);
    }
}

public class SkillRelationConfiguration : IEntityTypeConfiguration<SkillRelation>
{
    public const string Table = "skill_relations";

    public void Configure(EntityTypeBuilder<SkillRelation> builder)
    {
        builder.ToTable(Table, t => t.HasCheckConstraint(
            "ck_skill_relations_not_self", "\"SkillId\" <> \"RelatedSkillId\""));
        builder.HasKey(r => new { r.SkillId, r.RelatedSkillId });
        builder.HasEnumCheck(r => r.Kind, Table);

        builder.HasOne<Skill>()
            .WithMany()
            .HasForeignKey(r => r.SkillId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Skill>()
            .WithMany()
            .HasForeignKey(r => r.RelatedSkillId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(r => r.RelatedSkillId);
    }
}

public class SkillPrerequisiteConfiguration : IEntityTypeConfiguration<SkillPrerequisite>
{
    public const string Table = "skill_prerequisites";

    public void Configure(EntityTypeBuilder<SkillPrerequisite> builder)
    {
        builder.ToTable(Table, t => t.HasCheckConstraint(
            "ck_skill_prerequisites_not_self", "\"SkillId\" <> \"PrerequisiteSkillId\""));
        // The key leads with SkillId, so it doubles as ix_prereq_skill.
        builder.HasKey(p => new { p.SkillId, p.PrerequisiteSkillId });
        builder.HasEnumCheck(p => p.Strength, Table);

        builder.Property(p => p.MinLevel).HasDefaultValue(SkillPrerequisite.DefaultMinLevel);
        builder.HasRangeCheck(Table, nameof(SkillPrerequisite.MinLevel), 1, 5);

        builder.HasOne<Skill>()
            .WithMany()
            .HasForeignKey(p => p.SkillId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Skill>()
            .WithMany()
            .HasForeignKey(p => p.PrerequisiteSkillId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(p => p.PrerequisiteSkillId);
    }
}

public class SkillEmbeddingConfiguration : IEntityTypeConfiguration<SkillEmbedding>
{
    public void Configure(EntityTypeBuilder<SkillEmbedding> builder)
    {
        builder.ToTable("skill_embeddings");
        builder.HasKey(e => e.SkillId);

        // The vector(384) mapping is Npgsql-only; MasarDbContext applies it.
        builder.Property(e => e.Embedding).IsRequired();
        builder.Property(e => e.ModelName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.ModelVersion).HasMaxLength(50).IsRequired();
        builder.Property(e => e.GeneratedAt).IsRequired();

        builder.HasOne<Skill>()
            .WithOne()
            .HasForeignKey<SkillEmbedding>(e => e.SkillId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
