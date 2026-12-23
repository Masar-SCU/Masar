namespace Masar.Domain.Common;

/// <summary>
/// Converts instants to the student's local calendar date using an IANA zone
/// (default <c>Africa/Cairo</c>).
/// </summary>
/// <remarks>
/// DST safety (R-23): dates are only ever derived UTC → local. Never go local → UTC for
/// "start of day": Egypt's spring-forward happens at 00:00, so local midnight does not exist on
/// that day, and its fall-back repeats 23:00–24:00, so that local day is 25 hours long.
/// Requires tzdata on Linux hosts (install <c>tzdata</c> in slim/alpine images).
/// </remarks>
public static class LocalTime
{
    public const string CairoTimeZoneId = "Africa/Cairo";

    public static TimeZoneInfo FindZone(string ianaTimeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ianaTimeZoneId);
        return TimeZoneInfo.FindSystemTimeZoneById(ianaTimeZoneId);
    }

    public static DateOnly ToLocalDate(DateTimeOffset instant, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        var local = TimeZoneInfo.ConvertTime(instant, zone);
        return DateOnly.FromDateTime(local.DateTime);
    }

    public static DateOnly ToLocalDate(DateTimeOffset instant, string ianaTimeZoneId = CairoTimeZoneId)
        => ToLocalDate(instant, FindZone(ianaTimeZoneId));
}

public static class ClockExtensions
{
    /// <summary>The student's current local calendar date.</summary>
    public static DateOnly LocalToday(this IClock clock, string ianaTimeZoneId = LocalTime.CairoTimeZoneId)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return LocalTime.ToLocalDate(clock.UtcNow, ianaTimeZoneId);
    }
}
