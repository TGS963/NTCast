namespace NTCast.Core.Calc;

/// <summary>The names on a calendar: months, weekdays and the few holidays with a fixed date.</summary>
internal static class CalendarWords
{
    private static readonly string[] Months =
    [
        "january", "february", "march", "april", "may", "june",
        "july", "august", "september", "october", "november", "december",
    ];

    private static readonly Dictionary<string, (int Month, int Day)> Holidays = new()
    {
        ["christmas"] = (12, 25), ["christmas day"] = (12, 25), ["xmas"] = (12, 25), ["christmas eve"] = (12, 24),
        ["new years eve"] = (12, 31), ["new years day"] = (1, 1), ["new years"] = (1, 1), ["new year"] = (1, 1),
        ["halloween"] = (10, 31), ["valentines day"] = (2, 14), ["valentines"] = (2, 14),
    };

    /// <summary>1 to 12, from a full name or its first three letters ("sept" too).</summary>
    public static int? Month(string word)
    {
        if (word == "sept") return 9;
        var index = Array.FindIndex(Months, name => name == word || (word.Length == 3 && name.StartsWith(word, StringComparison.Ordinal)));
        return index < 0 ? null : index + 1;
    }

    public static DayOfWeek? Weekday(string word)
    {
        foreach (var day in Enum.GetValues<DayOfWeek>())
            if (word.Equals(day.ToString(), StringComparison.OrdinalIgnoreCase)) return day;
        return null;
    }

    public static (int Month, int Day)? Holiday(string phrase) => Holidays.TryGetValue(phrase, out var date) ? date : null;
}
