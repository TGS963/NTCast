using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>Which way to lean when a date leaves out its year or week.</summary>
internal enum Bias { Neutral, Future, Past }

/// <param name="IsNumbersOnly">Like 3/4, which is also a sum, so only some questions may read it as a date.</param>
internal readonly record struct DayPhrase(DateOnly Day, bool IsNumbersOnly = false);

/// <summary>Reads a day: today, next monday, end of month, christmas, 25 dec, 3/4 or 2027-02-19.</summary>
internal static partial class DayWords
{
    public static DayPhrase? Parse(string text, Bias bias, CalculatorContext context)
    {
        var relative = Relative(text, context.Today) ?? Weekday(text, bias, context.Today) ?? Boundary(text, context.Today);
        if (relative is { } day) return new DayPhrase(day);

        if (Numeric(text, bias, context) is { } numeric) return numeric;

        var named = Holiday(text, bias, context.Today) ?? MonthAndDay(text, bias, context.Today);
        return named is { } found ? new DayPhrase(found) : null;
    }

    private static DateOnly? Relative(string text, DateOnly today) => text switch
    {
        "today" => today,
        "tomorrow" => today.AddDays(1),
        "yesterday" => today.AddDays(-1),
        "next week" => today.AddDays(7),
        "last week" => today.AddDays(-7),
        "next month" => today.AddMonths(1),
        "last month" => today.AddMonths(-1),
        "next year" => today.AddYears(1),
        "last year" => today.AddYears(-1),
        _ => null,
    };

    /// <summary>"next" and "last" never mean today; a bare weekday may.</summary>
    private static DateOnly? Weekday(string text, Bias bias, DateOnly today)
    {
        var words = text.Split(' ');
        var qualifier = words.Length == 2 ? words[0] : "";
        if (words.Length > 2 || qualifier is not ("" or "next" or "last")) return null;
        if (CalendarWords.Weekday(words[^1]) is not { } weekday) return null;

        var ahead = ((int)weekday - (int)today.DayOfWeek + 7) % 7;
        var behind = (7 - ahead) % 7;
        if (qualifier == "next") return today.AddDays(ahead == 0 ? 7 : ahead);
        if (qualifier == "last") return today.AddDays(behind == 0 ? -7 : -behind);
        return today.AddDays(bias == Bias.Past ? -behind : ahead);
    }

    /// <summary>"end of month", "start of next year".</summary>
    private static DateOnly? Boundary(string text, DateOnly today)
    {
        var match = BoundaryPattern().Match(text);
        if (!match.Success) return null;

        var isYear = match.Groups["period"].Value == "year";
        var step = match.Groups["which"].Value switch { "next" => 1, "last" => -1, _ => 0 };
        var first = isYear
            ? new DateOnly(today.Year, 1, 1).AddYears(step)
            : new DateOnly(today.Year, today.Month, 1).AddMonths(step);

        if (match.Groups["edge"].Value != "end") return first;
        return (isYear ? first.AddYears(1) : first.AddMonths(1)).AddDays(-1);
    }

    private static DayPhrase? Numeric(string text, Bias bias, CalculatorContext context)
    {
        if (IsoPattern().Match(text) is { Success: true } iso)
            return Make(Number(iso, "year"), Number(iso, "month"), Number(iso, "day"));

        if (DottedPattern().Match(text) is { Success: true } dotted)
            return FromParts(Number(dotted, "first"), Number(dotted, "second"), dotted.Groups["year"], bias, context.Today);

        if (SlashedPattern().Match(text) is not { Success: true } slashed) return null;

        var first = Number(slashed, "first");
        var second = Number(slashed, "second");
        // The culture decides 3/4; a number past 12 decides for itself.
        var dayFirst = second > 12 ? false : first > 12 || context.DayComesFirst;
        var (day, month) = dayFirst ? (first, second) : (second, first);
        return FromParts(day, month, slashed.Groups["year"], bias, context.Today);
    }

    private static DayPhrase? FromParts(int day, int month, Group year, Bias bias, DateOnly today)
    {
        if (year.Success)
        {
            var full = int.Parse(year.Value) + (year.Length == 2 ? 2000 : 0);
            return Make(full, month, day);
        }
        return InBiasedYear(month, day, bias, today) is { } found ? new DayPhrase(found, IsNumbersOnly: true) : null;
    }

    private static DayPhrase? Make(int year, int month, int day) =>
        Date(year, month, day) is { } date ? new DayPhrase(date) : null;

    private static DateOnly? Holiday(string text, Bias bias, DateOnly today)
    {
        var (name, year) = SplitYear(text);
        if (CalendarWords.Holiday(name) is not { } date) return null;
        return year is { } given ? Date(given, date.Month, date.Day) : InBiasedYear(date.Month, date.Day, bias, today);
    }

    /// <summary>"25 dec", "december 25th 2027", "29th of october", and "july" after until or since.</summary>
    private static DateOnly? MonthAndDay(string text, Bias bias, DateOnly today)
    {
        if (CalendarWords.Month(text) is { } alone)
            return bias == Bias.Neutral ? null : InBiasedYear(alone, 1, bias, today);

        var match = DayMonthPattern().Match(text);
        if (!match.Success) match = MonthDayPattern().Match(text);
        if (!match.Success || CalendarWords.Month(match.Groups["month"].Value) is not { } month) return null;

        var day = Number(match, "day");
        var year = match.Groups["year"];
        return year.Success ? Date(Number(match, "year"), month, day) : InBiasedYear(month, day, bias, today);
    }

    /// <summary>This year, unless the question looks forward or back and this year's is on the wrong side.</summary>
    private static DateOnly? InBiasedYear(int month, int day, Bias bias, DateOnly today)
    {
        var thisYear = Date(today.Year, month, day);
        if (bias == Bias.Future && thisYear < today) return Date(today.Year + 1, month, day);
        if (bias == Bias.Past && thisYear > today) return Date(today.Year - 1, month, day);
        return thisYear;
    }

    private static (string Name, int? Year) SplitYear(string text)
    {
        var match = TrailingYearPattern().Match(text);
        return match.Success ? (match.Groups["name"].Value, Number(match, "year")) : (text, null);
    }

    private static DateOnly? Date(int year, int month, int day) =>
        year is >= 1 and <= 9998 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)
            ? new DateOnly(year, month, day)
            : null;

    private static int Number(Match match, string group) => int.Parse(match.Groups[group].Value);

    [GeneratedRegex(@"^(?<edge>end|start|beginning) of (?:the )?(?:(?<which>this|next|last) )?(?<period>month|year)$")]
    private static partial Regex BoundaryPattern();

    [GeneratedRegex(@"^(?<year>[0-9]{4})-(?<month>[0-9]{2})-(?<day>[0-9]{2})$")]
    private static partial Regex IsoPattern();

    [GeneratedRegex(@"^(?<first>[0-9]{1,2})\.(?<second>[0-9]{1,2})(?:\.(?<year>[0-9]{4}|[0-9]{2})?)?$")]
    private static partial Regex DottedPattern();

    [GeneratedRegex(@"^(?<first>[0-9]{1,2})/(?<second>[0-9]{1,2})(?:/(?<year>[0-9]{4}|[0-9]{2}))?$")]
    private static partial Regex SlashedPattern();

    [GeneratedRegex(@"^(?<day>[0-9]{1,2})(?:st|nd|rd|th)?\.? ?(?:of )?(?<month>[a-z]+)\.?(?:,? (?<year>[0-9]{4}))?$")]
    private static partial Regex DayMonthPattern();

    [GeneratedRegex(@"^(?<month>[a-z]+)\.? ?(?<day>[0-9]{1,2})(?:st|nd|rd|th)?(?:,? (?<year>[0-9]{4}))?$")]
    private static partial Regex MonthDayPattern();

    [GeneratedRegex(@"^(?<name>.+) (?<year>[0-9]{4})$")]
    private static partial Regex TrailingYearPattern();
}
