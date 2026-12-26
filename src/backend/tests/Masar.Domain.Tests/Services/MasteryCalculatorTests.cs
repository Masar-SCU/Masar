using Masar.Domain.Enums;
using Masar.Domain.Services;
using Xunit;

namespace Masar.Domain.Tests.Services;

public class MasteryCalculatorTests
{
    private static List<AtomProgress> Band(int band, int learned, int total, AtomMasteryState? rest = null)
    {
        var list = new List<AtomProgress>();
        for (var i = 0; i < total; i++)
            list.Add(i < learned ? AtomProgress.Learned(band) : new AtomProgress(band, rest));
        return list;
    }

    // ---- lesson state (§5.9 rule 5) -------------------------------------------------------

    [Theory]
    [InlineData("1.00", AtomMasteryState.Learned)]
    [InlineData("0.80", AtomMasteryState.Learned)] // threshold is inclusive
    [InlineData("0.79", AtomMasteryState.Shaky)]
    [InlineData("0.00", AtomMasteryState.Shaky)]
    public void Lesson_state_uses_the_80_percent_threshold(string accuracy, AtomMasteryState expected)
        => Assert.Equal(expected, MasteryCalculator.DeriveLessonState(decimal.Parse(accuracy, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Lesson_accuracy_outside_0_1_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MasteryCalculator.DeriveLessonState(-0.01m));
        Assert.Throws<ArgumentOutOfRangeException>(() => MasteryCalculator.DeriveLessonState(1.01m));
    }

    // ---- worked example (§5.7): Omar, SQL band 4 -----------------------------------------

    [Fact]
    public void Omar_SQL_four_of_ten_band4_atoms_gives_L3_and_c_3_50()
    {
        var atoms = new List<AtomProgress>();
        for (var b = 1; b <= 3; b++) atoms.AddRange(Band(b, 10, 10));
        atoms.AddRange(Band(4, 4, 10));
        atoms.AddRange(Band(5, 0, 10));

        var m = MasteryCalculator.Derive(atoms);

        Assert.Equal(3, m.Level);
        Assert.Equal(3.50m, m.Continuous); // m4 = 0.40 → 3 + 0.40/0.80
    }

    // ---- L(s) derivation ------------------------------------------------------------------

    [Fact]
    public void Band_passes_at_exactly_80_percent_and_fails_at_70()
    {
        Assert.Equal(1, MasteryCalculator.Derive(Band(1, 8, 10)).Level);
        Assert.Equal(0, MasteryCalculator.Derive(Band(1, 7, 10)).Level);
    }

    [Fact]
    public void Level_requires_every_lower_band_to_pass()
    {
        var atoms = new List<AtomProgress>();
        atoms.AddRange(Band(1, 10, 10));
        atoms.AddRange(Band(2, 10, 10));
        atoms.AddRange(Band(3, 5, 10));  // fails
        atoms.AddRange(Band(4, 10, 10)); // passes but is unreachable
        Assert.Equal(2, MasteryCalculator.Derive(atoms).Level);
    }

    [Fact]
    public void Level_5_clamps_c_to_exactly_5_without_referencing_a_band_6()
    {
        var atoms = new List<AtomProgress>();
        for (var b = 1; b <= 5; b++) atoms.AddRange(Band(b, 10, 10));
        var m = MasteryCalculator.Derive(atoms);
        Assert.Equal(5, m.Level);
        Assert.Equal(5.0m, m.Continuous);
    }

    [Fact]
    public void No_atoms_means_level_0_and_c_0()
    {
        var m = MasteryCalculator.Derive([]);
        Assert.Equal(0, m.Level);
        Assert.Equal(0m, m.Continuous);
    }

    [Fact]
    public void Progress_toward_the_next_band_is_capped_below_the_next_level()
    {
        // Band 1 at 79 % → L = 0, c = min(1, 0.79 / 0.80) = 0.9875, never reaching 1.0 before it passes.
        var m = MasteryCalculator.Derive(Band(1, 79, 100));
        Assert.Equal(0, m.Level);
        Assert.Equal(0.9875m, m.Continuous);
    }

    [Fact]
    public void Every_extra_learned_atom_never_lowers_c()
    {
        decimal previous = -1;
        for (var learned = 0; learned <= 10; learned++)
        {
            var c = MasteryCalculator.Derive(Band(1, learned, 10)).Continuous;
            Assert.True(c >= previous, $"c dropped at {learned} learned atoms");
            previous = c;
        }
    }

    [Fact]
    public void Band_without_published_atoms_has_zero_mastery_and_caps_the_level()
    {
        var atoms = new List<AtomProgress>();
        atoms.AddRange(Band(1, 10, 10));
        atoms.AddRange(Band(3, 10, 10)); // band 2 has no published content
        var m = MasteryCalculator.Derive(atoms);
        Assert.Equal(1, m.Level);
        Assert.Equal(1.0m, m.Continuous);
    }

    // ---- which states count (§5.9 rule 2) -------------------------------------------------

    [Fact]
    public void Verified_assumed_atoms_count_fully()
    {
        var atoms = Enumerable.Range(0, 10).Select(_ => AtomProgress.Assumed(1, verified: true)).ToList();
        Assert.Equal(1, MasteryCalculator.Derive(atoms).Level);
    }

    [Fact]
    public void Unverified_assumed_atoms_do_not_count()
    {
        var atoms = Enumerable.Range(0, 10).Select(_ => AtomProgress.Assumed(1, verified: false)).ToList();
        Assert.Equal(0, MasteryCalculator.Derive(atoms).Level);
    }

    [Fact]
    public void Shaky_and_unstarted_atoms_do_not_count_but_stay_in_the_denominator()
    {
        var atoms = new List<AtomProgress>();
        atoms.AddRange(Enumerable.Range(0, 7).Select(_ => AtomProgress.Learned(1)));
        atoms.AddRange(Enumerable.Range(0, 2).Select(_ => AtomProgress.Shaky(1)));
        atoms.Add(AtomProgress.NotStarted(1));
        Assert.Equal(0, MasteryCalculator.Derive(atoms).Level); // 7/10 < 0.80
    }

    [Fact]
    public void Band_outside_1_to_5_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MasteryCalculator.Derive([AtomProgress.Learned(0)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => MasteryCalculator.Derive([AtomProgress.Learned(6)]));
    }
}
