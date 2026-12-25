using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>"time in new york" and "5pm london in tokyo", correct across daylight saving.</summary>
internal static partial class TimeZoneSums
{
    private const int MaximumLength = 128;

    public static CalcResult? Evaluate(string input, CalculatorContext context)
    {
        if (input.Length > MaximumLength || !input.Trim().Any(char.IsWhiteSpace)) return null;

        var text = SplitShift(DateText.Clean(input), out var shift);
        try
        {
            return ZoneWording.Read(text) is { } question ? Answer(question, shift, context) : null;
        }
        // Half a surrogate pair in a place name, or a time pushed past the calendar's ends.
        catch (ArgumentException) { return null; }
    }

    private static CalcResult? Answer(ZoneQuestion question, TimeSpan shift, CalculatorContext context)
    {
        var here = new Place(Places.NameOf(context.Zone), context.Zone);
        var source = question.Source ?? here;
        var target = question.Target ?? here;

        if (SourceInstant(question, source.Zone, context) is not { } instant) return null;
        var start = TimeZoneInfo.ConvertTime(instant + shift, source.Zone);
        var end = TimeZoneInfo.ConvertTime(start, target.Zone);

        var detail = $"{source.Name} → {target.Name}";
        var clock = DateText.Clock(end, context);
        if (question.Day.Length == 0) return new CalcResult(clock + DayNote(start, end), clock, detail);

        var dated = $"{DateText.WeekdayAndDay(DateOnly.FromDateTime(end.DateTime), context)} at {clock}";
        return new CalcResult(dated, dated, detail);
    }

    /// <summary>The moment being converted. Null for a time that daylight saving skipped.</summary>
    private static DateTimeOffset? SourceInstant(ZoneQuestion question, TimeZoneInfo zone, CalculatorContext context)
    {
        if (question.Time is not { } time) return context.Now;

        var there = context with { Zone = zone };
        var day = there.Today;
        if (question.Day.Length > 0)
        {
            if (DayWords.Parse(question.Day, Bias.Neutral, there) is not { IsNumbersOnly: false } phrase) return null;
            day = phrase.Day;
        }

        var local = day.ToDateTime(time);
        return zone.IsInvalidTime(local) ? null : new DateTimeOffset(local, zone.GetUtcOffset(local));
    }

    private static string DayNote(DateTimeOffset start, DateTimeOffset end)
    {
        var days = DateOnly.FromDateTime(end.DateTime).DayNumber - DateOnly.FromDateTime(start.DateTime).DayNumber;
        return days switch
        {
            0 => "",
            1 => " (tomorrow)",
            -1 => " (yesterday)",
            > 0 => $" (in {days} days)",
            _ => $" ({-days} days ago)",
        };
    }

    /// <summary>Takes a trailing "+ 2h" or "- 30 min" off the question. A bare number means hours.</summary>
    private static string SplitShift(string text, out TimeSpan shift)
    {
        shift = TimeSpan.Zero;
        var match = ShiftPattern().Match(text);
        if (!match.Success) return text;

        var length = match.Groups["length"].Value;
        if (match.Groups["unit"].Length == 0) length += " hours";
        if (DurationWords.Parse(length) is not [{ IsShorterThanADay: true } only]) return text;

        var span = only.Unit switch
        {
            TimeUnit.Hours => TimeSpan.FromHours(only.Count),
            TimeUnit.Minutes => TimeSpan.FromMinutes(only.Count),
            _ => TimeSpan.FromSeconds(only.Count),
        };
        shift = match.Groups["sign"].Value == "-" ? -span : span;
        return match.Groups["rest"].Value;
    }

    [GeneratedRegex(@"^(?<rest>.+) (?<sign>[+-]) (?<length>[0-9]{1,5}(?<unit> ?[a-z]+)?)$")]
    private static partial Regex ShiftPattern();
}
