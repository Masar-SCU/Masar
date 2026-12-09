namespace Masar.Domain.Common;

/// <summary>
/// The single 0–5 proficiency scale used for every level in the system
/// (docs/04-data-model.md §3). Stored as smallint, never a percentage.
/// </summary>
public static class Proficiency
{
    public const short Min = 0;
    public const short Max = 5;

    public static short Ensure(short level, string paramName) =>
        level is >= Min and <= Max
            ? level
            : throw new ArgumentOutOfRangeException(paramName, level, $"Level must be between {Min} and {Max}.");
}
