using FluentAssertions;
using Masar.Infrastructure.Persistence.Seeding;
using Xunit;

namespace Masar.Api.Tests.Seeding;

public class CatalogueSeedValidatorTests
{
    private static CatalogueSeed With(IReadOnlyList<SkillSeed> skills, IReadOnlyList<QuestionSeed>? questions = null) => new(
        new SkillsSeedFile("v1", null, skills),
        new CoursesSeedFile("v1", []),
        new AssessmentSeedFile("v1", questions ?? ValidQuestions()));

    private static IReadOnlyList<QuestionSeed> ValidQuestions() =>
    [
        .. Enumerable.Range(1, 8).Select(i => Q($"i{i}", "interest")),
        .. Enumerable.Range(1, 4).Select(i => Q($"w{i}", "work_style")),
        .. Enumerable.Range(1, 7).Select(i => Q($"p{i}", "problem_type")),
        .. Enumerable.Range(1, 3).Select(i => Q($"c{i}", "career_intent")),
    ];

    private static QuestionSeed Q(string code, string category) => new(code, category, "Prompt?", "Low", "High");

    private static SkillSeed Skill(string slug, string name, params AliasSeed[] aliases) =>
        new(slug, name, "database", null, null, aliases, [], []);

    [Fact]
    public void Validate_FlagsAliasesThatCollideCaseInsensitively()
    {
        var errors = CatalogueSeedValidator.Validate(With(
        [
            Skill("postgresql", "PostgreSQL", new AliasSeed("Postgres", "manual")),
            Skill("postgis", "PostGIS", new AliasSeed(" POSTGRES ", "manual")),
        ]));

        errors.Should().ContainSingle().Which.Should().Contain("already an alias of 'postgresql'");
    }

    [Fact]
    public void Validate_FlagsAnAliasThatIsAnotherSkillsName()
    {
        var errors = CatalogueSeedValidator.Validate(With(
        [
            Skill("sql", "SQL"),
            Skill("postgresql", "PostgreSQL", new AliasSeed("sql", "manual")),
        ]));

        errors.Should().ContainSingle().Which.Should().Contain("canonical name of 'sql'");
    }

    [Fact]
    public void Validate_FlagsUnknownReferencesBadEnumsAndExtractionAliases()
    {
        var errors = CatalogueSeedValidator.Validate(With(
        [
            new SkillSeed("docker", "Docker", "devops", null, null,
                [new AliasSeed("Moby", "extraction")],
                [new PrerequisiteSeed("linux", "hard", null)],
                [new RelationSeed("docker", "implies")]),
        ]));

        errors.Should().HaveCount(4);
        errors.Should().Contain(e => e.Contains("category 'devops'"));
        errors.Should().Contain(e => e.Contains("must be manual, onet or esco"));
        errors.Should().Contain(e => e.Contains("'linux' is not a known skill"));
        errors.Should().Contain(e => e.Contains("itself"));
    }

    [Fact]
    public void Validate_FlagsMalformedAndSharedTaxonomyReferences()
    {
        const string uri = "http://data.europa.eu/esco/skill/0000";
        var errors = CatalogueSeedValidator.Validate(With(
        [
            Skill("sql", "SQL") with { Esco = uri, Onet = "Structured query language SQL" },
            Skill("mysql", "MySQL") with { Esco = uri, Onet = "structured query language sql" },
            Skill("redis", "Redis") with { Esco = "https://example.com/redis" },
        ]));

        errors.Should().HaveCount(3);
        errors.Should().Contain(e => e.Contains("esco") && e.Contains("already mapped to 'sql'"));
        errors.Should().Contain(e => e.Contains("onet") && e.Contains("already mapped to 'sql'"));
        errors.Should().Contain(e => e.Contains("must be an ESCO skill URI"));
    }

    [Fact]
    public void Validate_RequiresTheCanonicalQuestionnaireShape()
    {
        var questions = ValidQuestions().Skip(1).Append(Q("w5", "work_style")).ToList();

        var errors = CatalogueSeedValidator.Validate(With([Skill("sql", "SQL")], questions));

        errors.Should().BeEquivalentTo(
            "Assessment needs 8 interest questions, found 7.",
            "Assessment needs 4 work_style questions, found 5.");
    }
}
