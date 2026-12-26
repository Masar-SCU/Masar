using Masar.Domain.Common;
using Masar.Domain.Enums;

namespace Masar.Domain.Services;

/// <summary>
/// Mastery derivation (docs/05-features-mvp.md §5.9, CHANGELOG B.2). Pure and deterministic.
/// <code>
/// m_b  = |{atoms in band b: learned or verified-assumed}| / |{published atoms in band b}|
/// L(s) = largest L such that m_b >= 0.80 for every b &lt;= L
/// c(s) = 5.0                          if L = 5
///      = L + min(1, m_{L+1} / 0.80)   otherwise
/// </code>
/// </summary>
public static class MasteryCalculator
{
    /// <summary>Highest level on the single 0–5 scale (<see cref="Proficiency.Max"/>).</summary>
    public const int MaxLevel = Proficiency.Max;

    /// <summary>τ — both the lesson first-pass threshold and the band-mastery threshold.</summary>
    public const decimal Threshold = 0.80m;

    // τ as an exact fraction (4/5): band comparisons stay in integer arithmetic.
    private const int ThresholdNumerator = 4;
    private const int ThresholdDenominator = 5;

    /// <summary>§5.9 rule 5: first-pass accuracy &gt;= 80 % → learned, otherwise shaky.</summary>
    /// <param name="firstPassAccuracy">Accuracy in [0, 1] (<c>numeric(3,2)</c>).</param>
    public static AtomMasteryState DeriveLessonState(decimal firstPassAccuracy)
    {
        if (firstPassAccuracy is < 0m or > 1m)
            throw new ArgumentOutOfRangeException(nameof(firstPassAccuracy), firstPassAccuracy, "Accuracy must be in [0, 1].");
        return firstPassAccuracy >= Threshold ? AtomMasteryState.Learned : AtomMasteryState.Shaky;
    }

    /// <summary>
    /// Derives L(s) and c(s) for one skill from ALL of its published atoms (studied or not).
    /// A band with no published atoms has m_b = 0, so it caps the level until content exists.
    /// </summary>
    public static SkillMastery Derive(IEnumerable<AtomProgress> publishedAtoms)
    {
        ArgumentNullException.ThrowIfNull(publishedAtoms);

        var total = new int[MaxLevel + 1];
        var counted = new int[MaxLevel + 1];
        foreach (var atom in publishedAtoms)
        {
            if (atom.Band is < 1 or > MaxLevel)
                throw new ArgumentOutOfRangeException(nameof(publishedAtoms), atom.Band, "Atom band must be 1..5.");
            total[atom.Band]++;
            if (atom.CountsTowardMastery) counted[atom.Band]++;
        }

        var level = 0;
        for (var band = 1; band <= MaxLevel; band++)
        {
            if (!MeetsThreshold(counted[band], total[band])) break;
            level = band;
        }

        if (level == MaxLevel) return new SkillMastery(MaxLevel, MaxLevel); // never references a band 6

        var next = level + 1;
        var progress = total[next] == 0
            ? 0m
            : Math.Min(1m, (decimal)(counted[next] * ThresholdDenominator) / (total[next] * ThresholdNumerator));
        return new SkillMastery(level, level + progress);
    }

    private static bool MeetsThreshold(int counted, int total)
        => total > 0 && counted * ThresholdDenominator >= total * ThresholdNumerator;
}
