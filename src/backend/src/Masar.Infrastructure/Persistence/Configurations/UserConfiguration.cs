using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Masar.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public const string EmailIndex = "IX_users_Email";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Email)
            .HasMaxLength(256)
            .IsRequired();
        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName(EmailIndex);

        builder.Property(u => u.PasswordHash)
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(u => u.Role)
            .HasConversion<string>()
            .HasMaxLength(32)
            .HasDefaultValue(UserRole.Student);

        // SHA-256 hex digests (64 chars). Unique, filtered to non-null rows:
        // lookups go by hash, and two live tokens can never collide.
        builder.Property(u => u.EmailVerificationTokenHash)
            .HasMaxLength(64);
        builder.HasIndex(u => u.EmailVerificationTokenHash)
            .IsUnique()
            .HasFilter("\"EmailVerificationTokenHash\" IS NOT NULL");

        builder.Property(u => u.PasswordResetTokenHash)
            .HasMaxLength(64);
        builder.HasIndex(u => u.PasswordResetTokenHash)
            .IsUnique()
            .HasFilter("\"PasswordResetTokenHash\" IS NOT NULL");

        // The purge job scans by this column.
        builder.HasIndex(u => u.DeletionScheduledAt)
            .HasFilter("\"DeletionScheduledAt\" IS NOT NULL");

        builder.Property(u => u.CreatedAt).IsRequired();

        builder.HasMany(u => u.RefreshTokens)
            .WithOne(t => t.User)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(u => u.RefreshTokens)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
