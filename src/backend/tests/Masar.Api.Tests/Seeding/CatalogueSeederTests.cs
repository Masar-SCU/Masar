using FluentAssertions;
using Masar.Domain.Entities;
using Masar.Domain.Enums;
using Masar.Infrastructure.Persistence;
using Masar.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Masar.Api.Tests.Seeding;

public class CatalogueSeederTests
{
    private readonly DbContextOptions<MasarDbContext> _options = new DbContextOptionsBuilder<MasarDbContext>()
        .UseInMemoryDatabase($"seed-{Guid.NewGuid()}")
        .Options;

    private async Task<SeedReport> SeedAsync(CatalogueSeed seed)
    {
        await using var db = new MasarDbContext(_options);
        return await new CatalogueSeeder(db, NullLogger<CatalogueSeeder>.Instance).SeedAsync(seed);
    }

    private static SkillSeed Skill(
        string slug,
        IReadOnlyList<AliasSeed>? aliases = null,
        IReadOnlyList<PrerequisiteSeed>? prerequisites = null) =>
        new(slug, slug.ToUpperInvariant(), "language", null, 10, aliases ?? [], prerequisites ?? [], []);

    private static IReadOnlyList<QuestionSeed> Questions() =>
        CatalogueSeedValidator.QuestionsPerCategory
            .SelectMany(kv => Enumerable.Range(1, kv.Value).Select(i =>
                new QuestionSeed($"{kv.Key}-{i}".ToLowerInvariant(), Snake(kv.Key), "Prompt?", "Low", "High")))
            .ToList();

    private static string Snake(AssessmentCategory category) => category switch
    {
        AssessmentCategory.WorkStyle => "work_style",
        AssessmentCategory.ProblemType => "problem_type",
        AssessmentCategory.CareerIntent => "career_intent",
        _ => "interest",
    };

    private static CatalogueSeed Seed(params SkillSeed[] skills) => new(
        new SkillsSeedFile("v1", null, skills),
        new CoursesSeedFile("v1", [new CourseSeed("cs 101", "Intro", "مقدمة", 3, 1, 1, false)]),
        new AssessmentSeedFile("v1", Questions()));

    private static readonly CatalogueSeed Basic = Seed(
        Skill("sql", [new AliasSeed("Structured Query Language", "manual")]),
        Skill("postgresql", [new AliasSeed("Postgres", "manual")], [new PrerequisiteSeed("sql", "hard", null)]));

    [Fact]
    public async Task Seed_TwiceWithTheSameSnapshot_ChangesNothingTheSecondTime()
    {
        var first = await SeedAsync(Basic);
        var second = await SeedAsync(Basic);

        first.SkillsAdded.Should().Be(2);
        first.AliasesAdded.Should().Be(2);
        first.PrerequisitesAdded.Should().Be(1);
        first.CoursesAdded.Should().Be(1);
        first.QuestionsAdded.Should().Be(22);
        second.NoChanges.Should().BeTrue();

        await using var db = new MasarDbContext(_options);
        (await db.Skills.CountAsync()).Should().Be(2);
        (await db.SkillAliases.CountAsync()).Should().Be(2);
        (await db.Courses.SingleAsync()).Code.Should().Be("CS101");
        var edge = await db.SkillPrerequisites.SingleAsync();
        edge.Strength.Should().Be(PrerequisiteStrength.Hard);
        edge.MinLevel.Should().Be(SkillPrerequisite.DefaultMinLevel);
    }

    [Fact]
    public async Task Seed_DeactivatesDroppedSkillsAndRemovesTheirCuratedEdges()
    {
        await SeedAsync(Basic);

        var report = await SeedAsync(Seed(Skill("sql")));

        report.SkillsDeactivated.Should().Be(1);
        report.PrerequisitesRemoved.Should().Be(1);
        await using var db = new MasarDbContext(_options);
        (await db.Skills.SingleAsync(s => s.Slug == "postgresql")).IsActive.Should().BeFalse();
        (await db.SkillAliases.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Seed_KeepsAliasesFoundByExtraction()
    {
        await SeedAsync(Basic);
        await using (var db = new MasarDbContext(_options))
        {
            var sqlId = (await db.Skills.SingleAsync(s => s.Slug == "sql")).Id;
            db.SkillAliases.Add(SkillAlias.Create(sqlId, "Sequel", AliasSource.Extraction));
            await db.SaveChangesAsync();
        }

        var report = await SeedAsync(Basic);

        report.NoChanges.Should().BeTrue();
        await using var check = new MasarDbContext(_options);
        (await check.SkillAliases.AnyAsync(a => a.Alias == "Sequel")).Should().BeTrue();
    }

    [Fact]
    public async Task Seed_RejectsAPrerequisiteCycleWithoutWritingAnything()
    {
        var cyclic = Seed(
            Skill("a", prerequisites: [new PrerequisiteSeed("b", "hard", null)]),
            Skill("b", prerequisites: [new PrerequisiteSeed("a", "soft", null)]));

        var act = () => SeedAsync(cyclic);

        await act.Should().ThrowAsync<InvalidDataException>().WithMessage("*cycle*");
        await using var db = new MasarDbContext(_options);
        (await db.Skills.AnyAsync()).Should().BeFalse();
    }
}
