using System.Globalization;
using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

internal enum TimeUnit { Years, Months, Weeks, Days, Weekdays, Hours, Minutes, Seconds }

internal readonly record struct Duration(double Count, TimeUnit Unit)
{
    public bool IsShorterThanADay => Unit is TimeUnit.Hours or TimeUnit.Minutes or TimeUnit.Seconds;
}

/// <summary>Reads lengths of time such as "3 weeks" or "1 day 2h 15min".</summary>
internal static partial class DurationWords
{
    private const double LargestCount = 100_000;

    public static TimeUnit? Unit(string word) => word switch
    {
        "y" or "yr" or "yrs" or "year" or "years" => TimeUnit.Years,
        "mo" or "month" or "months" => TimeUnit.Months,
        "w" or "wk" or "wks" or "week" or "weeks" => TimeUnit.Weeks,
        "d" or "day" or "days" => TimeUnit.Days,
        "weekday" or "weekdays" or "week days" or "business day" or "business days"
            or "work day" or "work days" or "workday" or "workdays" => TimeUnit.Weekdays,
        "h" or "hr" or "hrs" or "hour" or "hours" => TimeUnit.Hours,
        "m" or "min" or "mins" or "minute" or "minutes" => TimeUnit.Minutes,
        "s" or "sec" or "secs" or "second" or "seconds" => TimeUnit.Seconds,
        _ => null,
    };

    /// <summary>Null unless the whole text is numbers with units. Calendar units must be whole.</summary>
    public static List<Duration>? Parse(string text)
    {
        var parts = new List<Duration>();
        var position = 0;
        foreach (Match match in Part().Matches(text))
        {
            if (match.Index != position) return null;
            position += match.Length;

            var count = double.Parse(match.Groups["count"].Value, CultureInfo.InvariantCulture);
            if (count > LargestCount || Unit(match.Groups["unit"].Value) is not { } unit) return null;

            var duration = new Duration(count, unit);
            if (!duration.IsShorterThanADay && count != Math.Truncate(count)) return null;
            parts.Add(duration);
        }
        return parts.Count > 0 && position == text.Length ? parts : null;
    }

    [GeneratedRegex(@"(?<count>[0-9]+(?:\.[0-9]+)?) ?(?<unit>(?:business |work |week )days?|[a-z]+) ?")]
    private static partial Regex Part();
}
