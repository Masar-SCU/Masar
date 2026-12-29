using Masar.Domain.Enums;

namespace Masar.Domain.Services;

/// <summary>
/// One published atom of a skill together with the student's state for it
/// (<c>State == null</c> means not studied yet).
/// </summary>
public readonly record struct AtomProgress(int Band, AtomMasteryState? State, bool Verified = false)
{
    public static AtomProgress NotStarted(int band) => new(band, null);
    public static AtomProgress Learned(int band) => new(band, AtomMasteryState.Learned, true);
    public static AtomProgress Shaky(int band) => new(band, AtomMasteryState.Shaky);
    public static AtomProgress Assumed(int band, bool verified) => new(band, AtomMasteryState.Assumed, verified);

    /// <summary>
    /// §5.9 rule 2: learned atoms and VERIFIED assumed atoms (placement / test-out) count fully;
    /// shaky atoms and unverified assumed atoms (course mapping / self-claim) do not.
    /// </summary>
    internal bool CountsTowardMastery =>
        State == AtomMasteryState.Learned || (State == AtomMasteryState.Assumed && Verified);
}
