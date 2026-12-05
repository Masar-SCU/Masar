namespace Masar.Domain.Enums;

/// <summary>Where a skill alias came from. Extraction aliases are added at runtime, never by the seed.</summary>
public enum AliasSource
{
    Manual,
    Onet,
    Esco,
    Extraction,
}
