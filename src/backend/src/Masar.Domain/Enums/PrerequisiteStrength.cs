namespace Masar.Domain.Enums;

/// <summary>
/// Hard prerequisites lock a skill until the prerequisite reaches its minimum
/// level; soft ones only influence authored ordering.
/// </summary>
public enum PrerequisiteStrength
{
    Hard,
    Soft,
}
