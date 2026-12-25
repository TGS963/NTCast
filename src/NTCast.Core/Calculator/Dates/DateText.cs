using System.Globalization;
using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>How dates, times and counts are written in answers. The words are English; the clock follows the culture.</summary>
internal static partial class DateText
{
    /// <summary>Lower case, single spaces, no apostrophes: what the date and zone grammars read.</summary>
    public static string Clean(string input)
    {
        var text = input.ToLowerInvariant().Replace("'", "").Replace("’", "");
        return Spaces().Replace(text, " ").Trim();
    }

    public static string Day(DateOnly day, CalculatorContext context)
    {
        var pattern = day.Year == context.Today.Year ? "d MMMM" : "d MMMM, yyyy";
        return day.ToString(pattern, CultureInfo.InvariantCulture);
    }

    public static string Weekday(DateOnly day) => day.DayOfWeek.ToString();

    public static string WeekdayAndDay(DateOnly day, CalculatorContext context) => $"{Weekday(day)}, {Day(day, context)}";

    public static string Clock(DateTimeOffset instant, CalculatorContext context)
    {
        var seconds = instant.Second == 0 ? "" : ":ss";
        var pattern = context.UsesTwentyFourHours ? $"HH:mm{seconds}" : $"h:mm{seconds} tt";
        return instant.ToString(pattern, CultureInfo.InvariantCulture);
    }

    public static string Full(Moment moment, CalculatorContext context) => moment.HasTime
        ? $"{Day(moment.Day, context)} at {Clock(moment.Instant, context)}"
        : Day(moment.Day, context);

    /// <summary>"1 day", "8,207.7 hours".</summary>
    public static string Count(double count, string unit)
    {
        var number = count.ToString("#,##0.#", CultureInfo.InvariantCulture);
        return count == 1 ? $"{number} {unit}" : $"{number} {unit}s";
    }

    /// <summary>"2 hr 30 min", for the gap between two clock times.</summary>
    public static string HoursAndMinutes(TimeSpan span)
    {
        var minutes = (long)Math.Round(Math.Abs(span.TotalMinutes));
        var (hours, rest) = (minutes / 60, minutes % 60);
        var sign = span < TimeSpan.Zero ? "-" : "";
        if (hours == 0) return $"{sign}{rest} min";
        return rest == 0 ? $"{sign}{hours} hr" : $"{sign}{hours} hr {rest} min";
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
