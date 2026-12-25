using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>Reads a clock time: 9am, 9:30 pm, 17:45, noon or midnight. A bare number is not one.</summary>
internal static partial class ClockWords
{
    public static TimeOnly? Parse(string text)
    {
        if (text == "noon") return new TimeOnly(12, 0);
        if (text == "midnight") return TimeOnly.MinValue;

        var match = Clock().Match(text);
        if (!match.Success) return null;

        var hasMinutes = match.Groups["minute"].Success;
        var meridiem = match.Groups["meridiem"].Value;
        if (!hasMinutes && meridiem.Length == 0) return null;

        var hour = int.Parse(match.Groups["hour"].Value);
        var minute = hasMinutes ? int.Parse(match.Groups["minute"].Value) : 0;
        if (minute > 59) return null;

        return meridiem.Length == 0 ? FromTwentyFour(hour, minute) : FromTwelve(hour, minute, meridiem);
    }

    private static TimeOnly? FromTwentyFour(int hour, int minute) => hour <= 23 ? new TimeOnly(hour, minute) : null;

    private static TimeOnly? FromTwelve(int hour, int minute, string meridiem)
    {
        if (hour is < 1 or > 12) return null;
        var afternoon = meridiem == "pm" ? 12 : 0;
        return new TimeOnly(hour % 12 + afternoon, minute);
    }

    [GeneratedRegex(@"^(?<hour>[0-9]{1,2})(?::(?<minute>[0-9]{2}))? ?(?<meridiem>am|pm)?$")]
    private static partial Regex Clock();
}
