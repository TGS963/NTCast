using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>Moving a date: "today + 3 weeks", "3 days ago", "in 90 min", "2 weeks after august 3".</summary>
internal static partial class DateShifts
{
    public static CalcResult? Evaluate(string text, CalculatorContext context)
    {
        if (Shift(text, context) is not { } moment) return null;
        var display = DateText.Full(moment, context);
        return new CalcResult(display, display, DateText.Weekday(moment.Day));
    }

    /// <summary>The moment the phrase lands on, or null when it is not a shift.</summary>
    public static Moment? Shift(string text, CalculatorContext context) => Chain(text, context) ?? Relative(text, context);

    /// <summary>A moment followed by "+ 3 weeks - 2 days", applied left to right.</summary>
    private static Moment? Chain(string text, CalculatorContext context)
    {
        var pieces = Operator().Split(text);
        if (pieces.Length < 3) return null;
        if (MomentWords.Parse(pieces[0], Bias.Neutral, context) is not { IsNumbersOnly: false } start) return null;

        return Apply(start.Moment, pieces.AsSpan(1), context);
    }

    /// <param name="steps">Alternating signs and lengths: "+", "3 weeks", "-", "2".</param>
    public static Moment? Apply(Moment moment, ReadOnlySpan<string> steps, CalculatorContext context)
    {
        for (var index = 0; index + 1 < steps.Length; index += 2)
        {
            var sign = steps[index] == "-" ? -1 : 1;
            if (Lengths(steps[index + 1], moment) is not { } lengths) return null;
            foreach (var length in lengths) moment = Add(moment, length, sign, context);
        }
        return moment;
    }

    /// <summary>A bare number takes the moment's own unit: hours after a time, days after a date.</summary>
    private static List<Duration>? Lengths(string text, Moment moment)
    {
        if (!BareNumber().IsMatch(text)) return DurationWords.Parse(text);
        return DurationWords.Parse(text + (moment.HasTime ? " hours" : " days"));
    }

    private static Moment Add(Moment moment, Duration length, int sign, CalculatorContext context)
    {
        var count = length.Count * sign;
        var zone = context.Zone;
        return length.Unit switch
        {
            TimeUnit.Years => moment.AddCalendar((int)count * 12, 0, zone),
            TimeUnit.Months => moment.AddCalendar((int)count, 0, zone),
            TimeUnit.Weeks => moment.AddCalendar(0, (int)count * 7, zone),
            TimeUnit.Days => moment.AddCalendar(0, (int)count, zone),
            TimeUnit.Weekdays => moment.AddCalendar(0, Weekdays.DaysToMove(moment.Day, (int)count), zone),
            TimeUnit.Hours => moment.AddClock(TimeSpan.FromHours(count), zone),
            TimeUnit.Minutes => moment.AddClock(TimeSpan.FromMinutes(count), zone),
            _ => moment.AddClock(TimeSpan.FromSeconds(count), zone),
        };
    }

    /// <summary>"in 3 days", "3 days ago", "5 weekdays from now", "3 days before christmas".</summary>
    private static Moment? Relative(string text, CalculatorContext context)
    {
        if (InPattern().Match(text) is { Success: true } ahead) return From("now", "+", ahead, context);
        if (AgoPattern().Match(text) is { Success: true } ago) return From("now", "-", ago, context);

        var match = FromPattern().Match(text);
        if (!match.Success) return null;

        var sign = match.Groups["word"].Value == "before" ? "-" : "+";
        return From(match.Groups["start"].Value, sign, match, context);
    }

    private static Moment? From(string start, string sign, Match match, CalculatorContext context)
    {
        if (DurationWords.Parse(match.Groups["length"].Value) is not { } lengths) return null;
        if (MomentWords.Parse(start, Bias.Neutral, context) is not { IsNumbersOnly: false } phrase) return null;

        // "3 days from now" is a date; only "90 min from now" cares about the clock.
        var moment = phrase.Moment;
        if (start == "now" && !lengths.Any(length => length.IsShorterThanADay)) moment = moment with { HasTime = false };

        return Apply(moment, [sign, match.Groups["length"].Value], context);
    }

    // The lookahead leaves the "+02:00" of a timestamp alone.
    [GeneratedRegex(@" ?(\+) ?(?![0-9]{2}:[0-9]{2}(?: |$))| (-) ")]
    public static partial Regex Operator();

    [GeneratedRegex(@"^[0-9]{1,5}$")]
    private static partial Regex BareNumber();

    [GeneratedRegex(@"^in (?<length>[0-9].*)$")]
    private static partial Regex InPattern();

    [GeneratedRegex(@"^(?<length>[0-9].*) ago$")]
    private static partial Regex AgoPattern();

    [GeneratedRegex(@"^(?<length>[0-9].*?) (?<word>from|after|before) (?<start>.+)$")]
    private static partial Regex FromPattern();
}
