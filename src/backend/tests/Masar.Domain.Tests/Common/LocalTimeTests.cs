using Masar.Domain.Common;
using Xunit;
using static Masar.Domain.Tests.Common.FakeClock;

namespace Masar.Domain.Tests.Common;

/// <summary>
/// Egypt DST boundaries (R-23 / NFR-20). tzdata 2023c+ rules:
/// DST starts the last Friday of April at 00:00 (UTC+2 → UTC+3) and ends the last Thursday of
/// October at 24:00 (UTC+3 → UTC+2). In 2027: Fri 30 Apr and Thu 28 Oct.
/// </summary>
public class LocalTimeTests
{
    [Fact]
    public void Winter_Cairo_is_UTC_plus_2()
    {
        Assert.Equal(new DateOnly(2027, 1, 15), LocalTime.ToLocalDate(Utc(2027, 1, 15, 21, 59, 59)));
        Assert.Equal(new DateOnly(2027, 1, 16), LocalTime.ToLocalDate(Utc(2027, 1, 15, 22, 0, 0)));
    }

    [Fact]
    public void Summer_Cairo_is_UTC_plus_3()
    {
        Assert.Equal(new DateOnly(2027, 7, 1), LocalTime.ToLocalDate(Utc(2027, 7, 1, 20, 59, 59)));
        Assert.Equal(new DateOnly(2027, 7, 2), LocalTime.ToLocalDate(Utc(2027, 7, 1, 21, 0, 0)));
    }

    [Fact]
    public void Spring_forward_2027_local_midnight_does_not_exist_but_dates_stay_correct()
    {
        // 29 Apr 23:59:59 (UTC+2) is followed one second later by 30 Apr 01:00:00 (UTC+3).
        Assert.Equal(new DateOnly(2027, 4, 29), LocalTime.ToLocalDate(Utc(2027, 4, 29, 21, 59, 59)));
        Assert.Equal(new DateOnly(2027, 4, 30), LocalTime.ToLocalDate(Utc(2027, 4, 29, 22, 0, 0)));
    }

    [Fact]
    public void Spring_forward_2026_boundary()
    {
        Assert.Equal(new DateOnly(2026, 4, 23), LocalTime.ToLocalDate(Utc(2026, 4, 23, 21, 59, 59)));
        Assert.Equal(new DateOnly(2026, 4, 24), LocalTime.ToLocalDate(Utc(2026, 4, 23, 22, 0, 0)));
    }

    [Fact]
    public void Fall_back_2027_the_last_Thursday_of_October_is_25_hours_long()
    {
        // 28 Oct 23:59:59 (UTC+3), then the clock repeats 23:00 (UTC+2).
        Assert.Equal(new DateOnly(2027, 10, 28), LocalTime.ToLocalDate(Utc(2027, 10, 28, 20, 59, 59)));
        Assert.Equal(new DateOnly(2027, 10, 28), LocalTime.ToLocalDate(Utc(2027, 10, 28, 21, 0, 0)));
        Assert.Equal(new DateOnly(2027, 10, 28), LocalTime.ToLocalDate(Utc(2027, 10, 28, 21, 59, 59)));
        Assert.Equal(new DateOnly(2027, 10, 29), LocalTime.ToLocalDate(Utc(2027, 10, 28, 22, 0, 0)));
    }

    [Fact]
    public void Fall_back_2026_boundary()
    {
        Assert.Equal(new DateOnly(2026, 10, 29), LocalTime.ToLocalDate(Utc(2026, 10, 29, 21, 59, 59)));
        Assert.Equal(new DateOnly(2026, 10, 30), LocalTime.ToLocalDate(Utc(2026, 10, 29, 22, 0, 0)));
    }

    [Fact]
    public void Right_after_spring_forward_Cairo_is_already_UTC_plus_3()
    {
        // 21:00 UTC = 00:00 on the next day at UTC+3 (would still be 23:00 the same day at UTC+2).
        Assert.Equal(new DateOnly(2027, 5, 1), LocalTime.ToLocalDate(Utc(2027, 4, 30, 21, 0)));
        Assert.Equal(new DateOnly(2026, 4, 25), LocalTime.ToLocalDate(Utc(2026, 4, 24, 21, 0)));
    }

    [Fact]
    public void Right_before_fall_back_Cairo_is_still_UTC_plus_3()
    {
        // 21:30 UTC = 00:30 on 28 Oct at UTC+3 (would be 23:30 on 27 Oct at UTC+2).
        Assert.Equal(new DateOnly(2027, 10, 28), LocalTime.ToLocalDate(Utc(2027, 10, 27, 21, 30)));
    }

    [Fact]
    public void FakeClock_drives_LocalToday_deterministically()
    {
        var clock = new FakeClock(Utc(2027, 4, 29, 21, 30));
        Assert.Equal(new DateOnly(2027, 4, 29), clock.LocalToday());

        clock.Advance(TimeSpan.FromHours(1)); // crosses the spring-forward boundary
        Assert.Equal(new DateOnly(2027, 4, 30), clock.LocalToday());
    }

    [Fact]
    public void Other_IANA_zones_are_supported()
    {
        // 23:30 UTC on 15 Jan is already the 16th in Tokyo (UTC+9) but still the 15th in UTC.
        Assert.Equal(new DateOnly(2027, 1, 16), LocalTime.ToLocalDate(Utc(2027, 1, 15, 23, 30), "Asia/Tokyo"));
        Assert.Equal(new DateOnly(2027, 1, 15), LocalTime.ToLocalDate(Utc(2027, 1, 15, 23, 30), "UTC"));
    }

    [Fact]
    public void Blank_zone_id_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => LocalTime.ToLocalDate(Utc(2027, 1, 1), " "));
    }

    [Fact]
    public void SystemClock_reads_the_injected_TimeProvider()
    {
        var instant = Utc(2027, 4, 29, 22, 0);
        IClock clock = new SystemClock(new FixedTimeProvider(instant));

        Assert.Equal(instant, clock.UtcNow);
        Assert.Equal(new DateOnly(2027, 4, 30), clock.LocalToday());
    }

    [Fact]
    public void SystemClock_with_system_TimeProvider_returns_the_current_time()
    {
        IClock clock = new SystemClock(TimeProvider.System);
        var before = DateTimeOffset.UtcNow;
        var read = clock.UtcNow;
        var after = DateTimeOffset.UtcNow;

        Assert.True(read >= before && read <= after, "SystemClock did not return the current time");
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
