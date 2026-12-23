namespace Masar.Domain.Common;

/// <summary>
/// The only source of "now" for the domain (NFR-20, R-23). Domain code must never call
/// <c>DateTime.Now</c>/<c>UtcNow</c> directly; it receives an <see cref="IClock"/> (or a plain
/// date derived from one) instead, so every time-dependent rule is deterministic in tests.
/// </summary>
public interface IClock
{
    /// <summary>The current instant in UTC.</summary>
    DateTimeOffset UtcNow { get; }
}
