using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using Pgvector;

#nullable disable

namespace Masar.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileAndCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.CreateTable(
                name: "assessment_questions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Category = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false),
                    Prompt = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    MinLabel = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    MaxLabel = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Sequence = table.Column<short>(type: "smallint", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_questions", x => x.Id);
                    table.CheckConstraint("ck_assessment_questions_category", "\"Category\" IN ('interest', 'work_style', 'problem_type', 'career_intent')");
                    table.CheckConstraint("ck_assessment_questions_sequence", "\"Sequence\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "courses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    Code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TitleAr = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CreditHours = table.Column<short>(type: "smallint", nullable: false),
                    AcademicYear = table.Column<short>(type: "smallint", nullable: true),
                    Term = table.Column<short>(type: "smallint", nullable: true),
                    IsElective = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    NormalizedCode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true, computedColumnSql: "lower(trim(\"Code\"))", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_courses", x => x.Id);
                    table.CheckConstraint("ck_courses_academic_year", "\"AcademicYear\" BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_courses_credit_hours", "\"CreditHours\" BETWEEN 0 AND 12");
                    table.CheckConstraint("ck_courses_term", "\"Term\" BETWEEN 1 AND 3");
                });

            migrationBuilder.CreateTable(
                name: "skills",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    CanonicalName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Category = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TypicalLearningHours = table.Column<short>(type: "smallint", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    EscoUri = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    OnetReference = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, computedColumnSql: "lower(trim(\"CanonicalName\"))", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skills", x => x.Id);
                    table.CheckConstraint("ck_skills_category", "\"Category\" IN ('language', 'framework', 'database', 'tooling', 'cloud', 'practice', 'theory', 'soft')");
                    table.CheckConstraint("ck_skills_slug", "\"Slug\" ~ '^[a-z0-9]+(-[a-z0-9]+)*$'");
                    table.CheckConstraint("ck_skills_typical_learning_hours", "\"TypicalLearningHours\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "student_profiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AcademicYear = table.Column<short>(type: "smallint", nullable: true),
                    HoursPerWeek = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)5),
                    Timezone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, defaultValue: "Africa/Cairo"),
                    CareerGoalText = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    OnboardingStep = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1),
                    OnboardingCompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ConsentAdvisorVisibility = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ConsentResearchUse = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    EmailStreakReminders = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    EmailWeeklyDigest = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_student_profiles", x => x.Id);
                    table.CheckConstraint("ck_student_profiles_academic_year", "\"AcademicYear\" BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_student_profiles_hours_per_week", "\"HoursPerWeek\" BETWEEN 1 AND 20");
                    table.CheckConstraint("ck_student_profiles_onboarding_step", "\"OnboardingStep\" BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_student_profiles_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "skill_aliases",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    SkillId = table.Column<int>(type: "integer", nullable: false),
                    Alias = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Source = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    NormalizedAlias = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, computedColumnSql: "lower(trim(\"Alias\"))", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_aliases", x => x.Id);
                    table.CheckConstraint("ck_skill_aliases_source", "\"Source\" IN ('manual', 'onet', 'esco', 'extraction')");
                    table.ForeignKey(
                        name: "FK_skill_aliases_skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "skill_embeddings",
                columns: table => new
                {
                    SkillId = table.Column<int>(type: "integer", nullable: false),
                    Embedding = table.Column<Vector>(type: "vector(384)", nullable: false),
                    ModelName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ModelVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    GeneratedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_embeddings", x => x.SkillId);
                    table.ForeignKey(
                        name: "FK_skill_embeddings_skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "skill_prerequisites",
                columns: table => new
                {
                    SkillId = table.Column<int>(type: "integer", nullable: false),
                    PrerequisiteSkillId = table.Column<int>(type: "integer", nullable: false),
                    Strength = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false),
                    MinLevel = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)2)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_prerequisites", x => new { x.SkillId, x.PrerequisiteSkillId });
                    table.CheckConstraint("ck_skill_prerequisites_min_level", "\"MinLevel\" BETWEEN 1 AND 5");
                    table.CheckConstraint("ck_skill_prerequisites_not_self", "\"SkillId\" <> \"PrerequisiteSkillId\"");
                    table.CheckConstraint("ck_skill_prerequisites_strength", "\"Strength\" IN ('hard', 'soft')");
                    table.ForeignKey(
                        name: "FK_skill_prerequisites_skills_PrerequisiteSkillId",
                        column: x => x.PrerequisiteSkillId,
                        principalTable: "skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_skill_prerequisites_skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "skill_relations",
                columns: table => new
                {
                    SkillId = table.Column<int>(type: "integer", nullable: false),
                    RelatedSkillId = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_relations", x => new { x.SkillId, x.RelatedSkillId });
                    table.CheckConstraint("ck_skill_relations_kind", "\"Kind\" IN ('implies', 'part_of', 'alternative_to')");
                    table.CheckConstraint("ck_skill_relations_not_self", "\"SkillId\" <> \"RelatedSkillId\"");
                    table.ForeignKey(
                        name: "FK_skill_relations_skills_RelatedSkillId",
                        column: x => x.RelatedSkillId,
                        principalTable: "skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_skill_relations_skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_attempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_attempts", x => x.Id);
                    table.CheckConstraint("ck_assessment_attempts_status", "\"Status\" IN ('in_progress', 'completed', 'abandoned')");
                    table.ForeignKey(
                        name: "FK_assessment_attempts_student_profiles_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "student_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "student_courses",
                columns: table => new
                {
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    CourseId = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_student_courses", x => new { x.ProfileId, x.CourseId });
                    table.ForeignKey(
                        name: "FK_student_courses_courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_student_courses_student_profiles_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "student_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "student_interests",
                columns: table => new
                {
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    Interest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_student_interests", x => new { x.ProfileId, x.Interest });
                    table.ForeignKey(
                        name: "FK_student_interests_student_profiles_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "student_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "student_skills",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillId = table.Column<int>(type: "integer", nullable: false),
                    SelfLevel = table.Column<short>(type: "smallint", nullable: false),
                    CalibratedLevel = table.Column<short>(type: "smallint", nullable: true),
                    Source = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    EvidenceUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    EvidenceVerified = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_student_skills", x => x.Id);
                    table.CheckConstraint("ck_student_skills_calibrated_level", "\"CalibratedLevel\" BETWEEN 0 AND 5");
                    table.CheckConstraint("ck_student_skills_self_level", "\"SelfLevel\" BETWEEN 0 AND 5");
                    table.CheckConstraint("ck_student_skills_source", "\"Source\" IN ('self', 'placement', 'course_map')");
                    table.ForeignKey(
                        name: "FK_student_skills_skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_student_skills_student_profiles_ProfileId",
                        column: x => x.ProfileId,
                        principalTable: "student_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_answers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestionId = table.Column<int>(type: "integer", nullable: false),
                    LikertScore = table.Column<short>(type: "smallint", nullable: false),
                    AnsweredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_answers", x => x.Id);
                    table.CheckConstraint("ck_assessment_answers_likert_score", "\"LikertScore\" BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_assessment_answers_assessment_attempts_AttemptId",
                        column: x => x.AttemptId,
                        principalTable: "assessment_attempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_assessment_answers_assessment_questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "assessment_questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_answers_AttemptId_QuestionId",
                table: "assessment_answers",
                columns: new[] { "AttemptId", "QuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_answers_QuestionId",
                table: "assessment_answers",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_attempts_ProfileId",
                table: "assessment_attempts",
                column: "ProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_questions_Code",
                table: "assessment_questions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_questions_Sequence",
                table: "assessment_questions",
                column: "Sequence",
                unique: true,
                filter: "\"IsActive\"");

            migrationBuilder.CreateIndex(
                name: "IX_courses_NormalizedCode",
                table: "courses",
                column: "NormalizedCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_skill_aliases_NormalizedAlias",
                table: "skill_aliases",
                column: "NormalizedAlias",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_skill_aliases_SkillId",
                table: "skill_aliases",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IX_skill_prerequisites_PrerequisiteSkillId",
                table: "skill_prerequisites",
                column: "PrerequisiteSkillId");

            migrationBuilder.CreateIndex(
                name: "IX_skill_relations_RelatedSkillId",
                table: "skill_relations",
                column: "RelatedSkillId");

            migrationBuilder.CreateIndex(
                name: "IX_skills_NormalizedName",
                table: "skills",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_skills_Slug",
                table: "skills",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_student_courses_CourseId",
                table: "student_courses",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_student_profiles_UserId",
                table: "student_profiles",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_student_skills_ProfileId_SkillId",
                table: "student_skills",
                columns: new[] { "ProfileId", "SkillId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_student_skills_SkillId",
                table: "student_skills",
                column: "SkillId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_answers");

            migrationBuilder.DropTable(
                name: "skill_aliases");

            migrationBuilder.DropTable(
                name: "skill_embeddings");

            migrationBuilder.DropTable(
                name: "skill_prerequisites");

            migrationBuilder.DropTable(
                name: "skill_relations");

            migrationBuilder.DropTable(
                name: "student_courses");

            migrationBuilder.DropTable(
                name: "student_interests");

            migrationBuilder.DropTable(
                name: "student_skills");

            migrationBuilder.DropTable(
                name: "assessment_attempts");

            migrationBuilder.DropTable(
                name: "assessment_questions");

            migrationBuilder.DropTable(
                name: "courses");

            migrationBuilder.DropTable(
                name: "skills");

            migrationBuilder.DropTable(
                name: "student_profiles");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");
        }
    }
}
