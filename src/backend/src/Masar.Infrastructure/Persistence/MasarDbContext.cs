using System.Reflection;
using Masar.Domain.Entities;
using Masar.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Masar.Infrastructure.Persistence;

public class MasarDbContext : DbContext
{
    public MasarDbContext(DbContextOptions<MasarDbContext> options)
        : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<SkillAlias> SkillAliases => Set<SkillAlias>();
    public DbSet<SkillRelation> SkillRelations => Set<SkillRelation>();
    public DbSet<SkillPrerequisite> SkillPrerequisites => Set<SkillPrerequisite>();
    public DbSet<SkillEmbedding> SkillEmbeddings => Set<SkillEmbedding>();
    public DbSet<Course> Courses => Set<Course>();

    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<StudentSkill> StudentSkills => Set<StudentSkill>();
    public DbSet<StudentInterest> StudentInterests => Set<StudentInterest>();
    public DbSet<StudentCourse> StudentCourses => Set<StudentCourse>();

    public DbSet<AssessmentQuestion> AssessmentQuestions => Set<AssessmentQuestion>();
    public DbSet<AssessmentAttempt> AssessmentAttempts => Set<AssessmentAttempt>();
    public DbSet<AssessmentAnswer> AssessmentAnswers => Set<AssessmentAnswer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // pgvector backs skill embeddings (docs/04-data-model.md §4.3).
        modelBuilder.HasPostgresExtension("vector");

        // Every IEntityTypeConfiguration<T> in this assembly is picked up
        // automatically — adding a new entity later means adding a
        // configuration file, not editing this method.
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        // Pgvector types exist only for Npgsql. Other providers (the in-memory
        // test database) keep the plain float[] they can store.
        if (Database.IsNpgsql())
        {
            modelBuilder.Entity<SkillEmbedding>()
                .Property(e => e.Embedding)
                .HasEmbeddingConversion(SkillEmbedding.Dimensions);
        }

        base.OnModelCreating(modelBuilder);
    }
}
