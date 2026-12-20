namespace Masar.Domain.Common;

/// <summary>
/// Production <see cref="IClock"/>. It reads the injected <see cref="TimeProvider"/> (the same
/// abstraction the application handlers already use), so the whole system shares one time source
/// and nothing in <c>Masar.Domain</c> ever touches <c>DateTime.UtcNow</c>.
/// </summary>
public sealed class SystemClock(TimeProvider timeProvider) : IClock
{
    private readonly TimeProvider _timeProvider =
        timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    public SystemClock() : this(TimeProvider.System)
    {
    }

    public DateTimeOffset UtcNow => _timeProvider.GetUtcNow();
}
