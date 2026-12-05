using FluentAssertions;
using Masar.Domain.Services;
using Xunit;

namespace Masar.Domain.Tests.Services;

public class PrerequisiteGraphTests
{
    [Fact]
    public void Sort_PlacesEveryPrerequisiteBeforeTheSkillsThatNeedIt()
    {
        string[] nodes = ["kubernetes", "docker", "linux", "rest-api", "http"];
        (string, string)[] edges =
        [
            ("kubernetes", "docker"),
            ("docker", "linux"),
            ("docker", "rest-api"),
            ("rest-api", "http"),
        ];

        var result = PrerequisiteGraph.Sort(nodes, edges);

        result.IsAcyclic.Should().BeTrue();
        result.Order.Should().BeEquivalentTo(nodes);
        foreach (var (skill, prerequisite) in edges)
        {
            result.Order.ToList().IndexOf(prerequisite).Should().BeLessThan(result.Order.ToList().IndexOf(skill));
        }
    }

    [Fact]
    public void Sort_IsDeterministicRegardlessOfInputOrder()
    {
        (string, string)[] edges = [("b", "a"), ("c", "a")];

        var first = PrerequisiteGraph.Sort(["c", "b", "a"], edges);
        var second = PrerequisiteGraph.Sort(["a", "b", "c"], edges.Reverse());

        first.Order.Should().Equal(second.Order);
    }

    [Fact]
    public void Sort_ReportsTheCyclePath()
    {
        var result = PrerequisiteGraph.Sort(
            ["a", "b", "c", "d"],
            [("a", "b"), ("b", "c"), ("c", "a"), ("d", "a")]);

        result.IsAcyclic.Should().BeFalse();
        result.Cycle.Should().Equal("a", "b", "c", "a");
    }

    [Fact]
    public void Sort_RejectsEdgesToUnknownSkills()
    {
        var act = () => PrerequisiteGraph.Sort(["a"], [("a", "missing")]);

        act.Should().Throw<ArgumentException>().WithMessage("*missing*");
    }
}
