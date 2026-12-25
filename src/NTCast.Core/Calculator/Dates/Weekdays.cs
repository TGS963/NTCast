namespace NTCast.Core.Calc;

/// <summary>Counting Monday to Friday. Holidays are not known, so they count.</summary>
internal static class Weekdays
{
    private const int FurthestSteps = 100_000;

    /// <summary>How many calendar days to move from a day to pass that many weekdays.</summary>
    public static int DaysToMove(DateOnly from, int weekdays)
    {
        if (Math.Abs(weekdays) > FurthestSteps) throw new ArgumentOutOfRangeException(nameof(weekdays));

        var direction = Math.Sign(weekdays);
        var day = from;
        for (var remaining = Math.Abs(weekdays); remaining > 0;)
        {
            day = day.AddDays(direction);
            if (IsWeekday(day)) remaining--;
        }
        return day.DayNumber - from.DayNumber;
    }

    /// <summary>Weekdays after the first day, up to and including the second. Negative when it runs backwards.</summary>
    public static int Between(DateOnly from, DateOnly to)
    {
        if (to < from) return -Between(to, from);

        var weeks = (to.DayNumber - from.DayNumber) / 7;
        var count = weeks * 5;
        for (var day = from.AddDays(weeks * 7); day < to;)
        {
            day = day.AddDays(1);
            if (IsWeekday(day)) count++;
        }
        return count;
    }

    private static bool IsWeekday(DateOnly day) => day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
}
