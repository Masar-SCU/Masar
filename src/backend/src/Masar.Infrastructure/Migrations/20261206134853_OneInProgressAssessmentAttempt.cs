using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class OneInProgressAssessmentAttempt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ux_assessment_attempts_one_in_progress",
                table: "assessment_attempts",
                column: "ProfileId",
                unique: true,
                filter: "\"Status\" = 'in_progress'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_assessment_attempts_one_in_progress",
                table: "assessment_attempts");
        }
    }
}
