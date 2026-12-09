using Masar.Domain.Enums;

namespace Masar.Domain.Entities;

/// <summary>A directed semantic link between skills, e.g. PostgreSQL implies SQL.</summary>
public class SkillRelation
{
    public int SkillId { get; private set; }
    public int RelatedSkillId { get; private set; }
    public SkillRelationKind Kind { get; private set; }

    private SkillRelation() { } // EF Core

    public static SkillRelation Create(int skillId, int relatedSkillId, SkillRelationKind kind) =>
        skillId == relatedSkillId
            ? throw new ArgumentException("A skill cannot relate to itself.", nameof(relatedSkillId))
            : new SkillRelation { SkillId = skillId, RelatedSkillId = relatedSkillId, Kind = kind };

    public void ChangeKind(SkillRelationKind kind) => Kind = kind;
}
