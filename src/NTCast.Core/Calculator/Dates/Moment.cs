namespace NTCast.Core.Calc;

/// <summary>A point in time as typed: a day, possibly with a clock time.</summary>
internal readonly record struct Moment(DateTimeOffset Instant, bool HasTime)
{
    public DateOnly Day => DateOnly.FromDateTime(Instant.DateTime);

    public static Moment At(DateOnly day, TimeOnly time, TimeZoneInfo zone) => new(Resolve(day.ToDateTime(time), zone), true);

    public static Moment Midnight(DateOnly day, TimeZoneInfo zone) => At(day, TimeOnly.MinValue, zone) with { HasTime = false };

    /// <summary>Calendar steps keep the wall clock, so "tomorrow at 7:30" stays 7:30 across daylight saving.</summary>
    public Moment AddCalendar(int months, int days, TimeZoneInfo zone)
    {
        var local = Instant.DateTime.AddMonths(months).AddDays(days);
        return this with { Instant = Resolve(local, zone) };
    }

    /// <summary>Clock steps count real time, so 24 hours is not always one day.</summary>
    public Moment AddClock(TimeSpan span, TimeZoneInfo zone) => new(TimeZoneInfo.ConvertTime(Instant + span, zone), true);

    /// <summary>A time skipped by daylight saving moves forward by the gap.</summary>
    private static DateTimeOffset Resolve(DateTime local, TimeZoneInfo zone)
    {
        if (zone.IsInvalidTime(local)) local = local.AddHours(1);
        return new DateTimeOffset(local, zone.GetUtcOffset(local));
    }
}
