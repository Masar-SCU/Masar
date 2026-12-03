using FluentAssertions;
using Masar.Infrastructure.Persistence.Seeding;
using Xunit;

namespace Masar.Api.Tests.Seeding;

/// <summary>Guards the committed snapshot in /seed, so a bad edit fails CI rather than a deploy.</summary>
public class SeedSnapshotTests
{
    private static Task<CatalogueSeed> LoadRepositorySeedAsync()
    {
        var directory = CatalogueSeed.FindDirectory(AppContext.BaseDirectory);
        directory.Should().NotBeNull("the repository's seed/ folder should be found above the test binaries");
        return CatalogueSeed.LoadAsync(directory!);
    }

    [Fact]
    public async Task Snapshot_PassesValidation_IncludingAnAcyclicPrerequisiteGraph()
    {
        var seed = await LoadRepositorySeedAsync();

        CatalogueSeedValidator.Validate(seed).Should().BeEmpty();
    }

    [Fact]
    public async Task Snapshot_HasTheSliceOneVolumes()
    {
        var seed = await LoadRepositorySeedAsync();

        seed.Skills.Skills.Should().HaveCountGreaterThanOrEqualTo(60).And.HaveCountLessThanOrEqualTo(160);
        seed.Skills.Skills.Should().OnlyContain(s => s.Aliases != null);
        seed.Skills.Skills.SelectMany(s => s.Prerequisites ?? []).Should().NotBeEmpty();
        seed.Assessment.Questions.Should().HaveCount(22);

        // Most skills trace back to O*NET 29.0 or ESCO v1.2 (docs/04-data-model.md §9).
        seed.Skills.Sources.Should().Be(new SeedSources("O*NET 29.0", "ESCO v1.2.0"));
        seed.Skills.Skills.Count(s => s.Esco != null || s.Onet != null)
            .Should().BeGreaterThanOrEqualTo(seed.Skills.Skills.Count * 3 / 4);
        seed.Courses.Courses.Should().HaveCountGreaterThanOrEqualTo(40).And.HaveCountLessThanOrEqualTo(60);
        seed.Courses.Courses.Should().OnlyContain(c =>
            !string.IsNullOrWhiteSpace(c.TitleAr) && c.AcademicYear >= 1 && c.AcademicYear <= 4);
    }
}
