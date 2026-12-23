using Masar.Domain.Common;

namespace Masar.Domain.Tests.Common;

/// <summary>Deterministic <see cref="IClock"/> for tests: time only moves when the test says so.</summary>
public sealed class FakeClock : IClock
{
    public FakeClock(DateTimeOffset startUtc) => UtcNow = startUtc.ToUniversalTime();

    public DateTimeOffset UtcNow { get; private set; }

    public void Set(DateTimeOffset utc) => UtcNow = utc.ToUniversalTime();

    public void Advance(TimeSpan by) => UtcNow += by;

    public static DateTimeOffset Utc(int y, int mo, int d, int h = 0, int mi = 0, int s = 0)
        => new(y, mo, d, h, mi, s, TimeSpan.Zero);
}
