using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class HashAuthTokensAndAddExpiry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EmailVerificationExpiresAt",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailVerificationTokenHash",
                table: "users",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PasswordResetExpiresAt",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PasswordResetTokenHash",
                table: "users",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            // R-25: carry pending verifications over instead of invalidating
            // them. Existing plaintext tokens are hashed in place with the same
            // SHA-256 / uppercase-hex encoding the app uses, and get a fresh
            // 24-hour window. The plaintext column is then dropped.
            migrationBuilder.Sql("""
                UPDATE users
                SET "EmailVerificationTokenHash" = upper(encode(sha256(convert_to("EmailVerificationToken", 'UTF8')), 'hex')),
                    "EmailVerificationExpiresAt" = now() + interval '24 hours'
                WHERE "EmailVerificationToken" IS NOT NULL
                  AND NOT "EmailConfirmed";
                """);

            migrationBuilder.DropIndex(
                name: "IX_users_EmailVerificationToken",
                table: "users");

            migrationBuilder.DropColumn(
                name: "EmailVerificationToken",
                table: "users");

            migrationBuilder.CreateIndex(
                name: "IX_users_DeletionScheduledAt",
                table: "users",
                column: "DeletionScheduledAt",
                filter: "\"DeletionScheduledAt\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_users_EmailVerificationTokenHash",
                table: "users",
                column: "EmailVerificationTokenHash",
                unique: true,
                filter: "\"EmailVerificationTokenHash\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_users_PasswordResetTokenHash",
                table: "users",
                column: "PasswordResetTokenHash",
                unique: true,
                filter: "\"PasswordResetTokenHash\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_users_DeletionScheduledAt",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_users_EmailVerificationTokenHash",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_users_PasswordResetTokenHash",
                table: "users");

            migrationBuilder.DropColumn(
                name: "EmailVerificationExpiresAt",
                table: "users");

            migrationBuilder.DropColumn(
                name: "EmailVerificationTokenHash",
                table: "users");

            migrationBuilder.DropColumn(
                name: "PasswordResetExpiresAt",
                table: "users");

            migrationBuilder.DropColumn(
                name: "PasswordResetTokenHash",
                table: "users");

            migrationBuilder.AddColumn<string>(
                name: "EmailVerificationToken",
                table: "users",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_EmailVerificationToken",
                table: "users",
                column: "EmailVerificationToken");
        }
    }
}
