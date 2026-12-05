using Masar.Domain.Common;
using Masar.Domain.Enums;

namespace Masar.Domain.Entities;

/// <summary>
/// An edge in the shared prerequisite DAG: <see cref="SkillId"/> requires
/// <see cref="PrerequisiteSkillId"/> at <see cref="MinLevel"/> or above.
/// </summary>
public class SkillPrerequisite
{
    public const short DefaultMinLevel = 2;

    public int SkillId { get; private set; }
    public int PrerequisiteSkillId { get; private set; }
    public PrerequisiteStrength Strength { get; private set; }
    public short MinLevel { get; private set; }

    private SkillPrerequisite() { } // EF Core

    public static SkillPrerequisite Create(
        int skillId,
        int prerequisiteSkillId,
        PrerequisiteStrength strength,
        short minLevel = DefaultMinLevel)
    {
        if (skillId == prerequisiteSkillId)
        {
            throw new ArgumentException("A skill cannot be its own prerequisite.", nameof(prerequisiteSkillId));
        }

        var edge = new SkillPrerequisite { SkillId = skillId, PrerequisiteSkillId = prerequisiteSkillId };
        edge.Update(strength, minLevel);
        return edge;
    }

    public bool Update(PrerequisiteStrength strength, short minLevel)
    {
        if (minLevel is < 1 or > Proficiency.Max)
        {
            throw new ArgumentOutOfRangeException(nameof(minLevel), minLevel, "Must be between 1 and 5.");
        }

        var changed = Strength != strength || MinLevel != minLevel;
        Strength = strength;
        MinLevel = minLevel;
        return changed;
    }
}
