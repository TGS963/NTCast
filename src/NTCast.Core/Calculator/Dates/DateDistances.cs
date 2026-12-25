using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>How far apart: "days until 25 dec", "weeks since 3 jul", "may 1 to may 31", "jul 4 - today".</summary>
internal static partial class DateDistances
{
    public static CalcResult? Evaluate(string text, CalculatorContext context) =>
        Countdown(text, context) ?? Between(text, context) ?? Span(text, context) ?? Difference(text, context);

    /// <summary>"days until X" and "days since X", measured from now.</summary>
    private static CalcResult? Countdown(string text, CalculatorContext context)
    {
        var match = CountdownPattern().Match(text);
        if (!match.Success || DurationWords.Unit(match.Groups["unit"].Value) is not { } unit) return null;

        var since = match.Groups["word"].Value == "since";
        var bias = since ? Bias.Past : Bias.Future;
        if (MomentWords.Parse(match.Groups["target"].Value, bias, context) is not { } target) return null;

        var now = new Moment(context.LocalNow, true);
        var (from, to) = since ? (target.Moment, now) : (now, target.Moment);

        var detail = $"{(since ? "Since" : "Until")} {DateText.WeekdayAndDay(target.Moment.Day, context)}";
        return Answer(Measure(from, to, unit), detail);
    }

    /// <summary>"days between june 1 and june 29".</summary>
    private static CalcResult? Between(string text, CalculatorContext context)
    {
        var match = BetweenPattern().Match(text);
        if (!match.Success || DurationWords.Unit(match.Groups["unit"].Value) is not { } unit) return null;

        if (Ends(match, context) is not var (from, to)) return null;
        return Answer(Measure(from.Moment, to.Moment, unit), Arrow(from.Moment, to.Moment, context));
    }

    /// <summary>"may 1 to may 31", "10pm to 2am". "through" counts the last day too.</summary>
    private static CalcResult? Span(string text, CalculatorContext context)
    {
        var match = SpanPattern().Match(text);
        if (!match.Success || Ends(match, context) is not var (from, to)) return null;
        // "monday to friday" is something to search for, and "5/2 to 1/2" is not about dates.
        if (!text.Any(char.IsAsciiDigit) || (from.IsNumbersOnly && to.IsNumbersOnly)) return null;

        var end = to.Moment;
        var overnight = from.IsClockOnly && to.IsClockOnly && end.Instant < from.Moment.Instant;
        if (overnight) end = end.AddCalendar(0, 1, context.Zone);

        var inclusive = match.Groups["word"].Value == "through";
        var extraDay = inclusive ? 1 : 0;
        var display = from.Moment.HasTime || end.HasTime
            ? DateText.HoursAndMinutes(end.Instant - from.Moment.Instant)
            : DateText.Count(end.Day.DayNumber - from.Moment.Day.DayNumber + extraDay, "day");
        return Answer(display, Arrow(from.Moment, end, context));
    }

    /// <summary>"jul 4 - today", optionally followed by more days to add.</summary>
    private static CalcResult? Difference(string text, CalculatorContext context)
    {
        var pieces = DateShifts.Operator().Split(text);
        if (pieces.Length < 3 || pieces[1] != "-") return null;

        var left = MomentWords.Parse(pieces[0], Bias.Future, context);
        var right = MomentWords.Parse(pieces[2], Bias.Future, context);
        if (left is not { } end || right is not { } start || (end.IsNumbersOnly && start.IsNumbersOnly)) return null;

        var detail = Arrow(start.Moment, end.Moment, context);
        if (start.Moment.HasTime || end.Moment.HasTime)
        {
            var gap = DateText.HoursAndMinutes(end.Moment.Instant - start.Moment.Instant);
            return pieces.Length == 3 ? Answer(gap, detail) : null;
        }

        return DaysPlus(end.Moment.Day.DayNumber - start.Moment.Day.DayNumber, pieces.AsSpan(3), detail);
    }

    /// <summary>"today - 1.1.2026 + 1 week - 1": the extra steps count in days.</summary>
    private static CalcResult? DaysPlus(int days, ReadOnlySpan<string> steps, string detail)
    {
        double total = days;
        for (var index = 0; index + 1 < steps.Length; index += 2)
        {
            var sign = steps[index] == "-" ? -1 : 1;
            var length = steps[index + 1];
            if (int.TryParse(length, out var bare)) total += sign * bare;
            else if (DurationWords.Parse(length) is [{ Unit: TimeUnit.Days or TimeUnit.Weeks } only])
                total += sign * only.Count * (only.Unit == TimeUnit.Weeks ? 7 : 1);
            else return null;
        }
        return Answer(DateText.Count(total, "day"), detail);
    }

    private static (MomentPhrase From, MomentPhrase To)? Ends(Match match, CalculatorContext context)
    {
        var from = MomentWords.Parse(match.Groups["from"].Value, Bias.Neutral, context);
        var to = MomentWords.Parse(match.Groups["to"].Value, Bias.Neutral, context);
        return from is { } start && to is { } end ? (start, end) : null;
    }

    private static string Measure(Moment from, Moment to, TimeUnit unit)
    {
        var span = to.Instant - from.Instant;
        var days = to.Day.DayNumber - from.Day.DayNumber;
        var months = WholeMonths(from.Day, to.Day);
        return unit switch
        {
            TimeUnit.Years => DateText.Count(months / 12, "year"),
            TimeUnit.Months => DateText.Count(months, "month"),
            TimeUnit.Weeks => DateText.Count(days / 7, "week"),
            TimeUnit.Days => DateText.Count(days, "day"),
            TimeUnit.Weekdays => DateText.Count(Weekdays.Between(from.Day, to.Day), "workday"),
            TimeUnit.Hours => DateText.Count(Math.Round(span.TotalHours, 1), "hour"),
            TimeUnit.Minutes => DateText.Count(Math.Round(span.TotalMinutes), "minute"),
            _ => DateText.Count(Math.Round(span.TotalSeconds), "second"),
        };
    }

    private static int WholeMonths(DateOnly from, DateOnly to)
    {
        if (to < from) return -WholeMonths(to, from);
        var months = (to.Year - from.Year) * 12 + to.Month - from.Month;
        return from.AddMonths(months) > to ? months - 1 : months;
    }

    private static string Arrow(Moment from, Moment to, CalculatorContext context) =>
        $"{DateText.WeekdayAndDay(from.Day, context)} → {DateText.WeekdayAndDay(to.Day, context)}";

    private static CalcResult Answer(string display, string detail) => new(display, display, detail);

    [GeneratedRegex(@"^(?<unit>[a-z]+(?: days)?) (?<word>until|till|to|since) (?:the )?(?<target>.+)$")]
    private static partial Regex CountdownPattern();

    [GeneratedRegex(@"^(?<unit>[a-z]+(?: days)?) (?:between (?<from>.+?) and (?<to>.+)|from (?<from>.+?) to (?<to>.+))$")]
    private static partial Regex BetweenPattern();

    [GeneratedRegex(@"^(?:from )?(?<from>.+?) (?<word>to|through) (?<to>.+)$")]
    private static partial Regex SpanPattern();
}
