using System.Globalization;
using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <param name="IsNumbersOnly">Like 3/4, which is also a sum.</param>
internal readonly record struct MomentPhrase(Moment Moment, bool IsNumbersOnly = false, bool IsClockOnly = false);

/// <summary>Reads a day with an optional time: now, tomorrow at 9am, 25 dec, 3:45pm or an ISO timestamp.</summary>
internal static partial class MomentWords
{
    public static MomentPhrase? Parse(string text, Bias bias, CalculatorContext context)
    {
        if (text == "now") return new MomentPhrase(new Moment(context.LocalNow, true));
        if (Iso(text, context) is { } stamp) return new MomentPhrase(stamp);
        if (ClockAlone(text, bias, context) is { } clock) return new MomentPhrase(clock, IsClockOnly: true);
        if (DayWithClock(text, bias, context) is { } timed) return new MomentPhrase(timed);

        if (DayWords.Parse(text, bias, context) is not { } day) return null;
        return new MomentPhrase(Moment.Midnight(day.Day, context.Zone), day.IsNumbersOnly);
    }

    /// <summary>A time on its own is today's, or the neighbouring day's when the question looks that way.</summary>
    private static Moment? ClockAlone(string text, Bias bias, CalculatorContext context)
    {
        if (ClockWords.Parse(text) is not { } time) return null;

        var today = Moment.At(context.Today, time, context.Zone);
        if (bias == Bias.Future && today.Instant <= context.Now) return Moment.At(context.Today.AddDays(1), time, context.Zone);
        if (bias == Bias.Past && today.Instant > context.Now) return Moment.At(context.Today.AddDays(-1), time, context.Zone);
        return today;
    }

    /// <summary>"next monday at 7:30" or "oct 28 1pm".</summary>
    private static Moment? DayWithClock(string text, Bias bias, CalculatorContext context)
    {
        var match = TrailingClock().Match(text);
        if (!match.Success || ClockWords.Parse(match.Groups["clock"].Value) is not { } time) return null;
        if (DayWords.Parse(match.Groups["day"].Value, bias, context) is not { } day) return null;

        var moment = Moment.At(day.Day, time, context.Zone);

        // "till christmas at 9am" asked on the 25th at noon means next year's.
        var passed = bias == Bias.Future && moment.Instant <= context.Now;
        if (passed && DayWords.Parse(match.Groups["day"].Value, bias, context with { Now = context.Now.AddDays(1) }) is { } later)
            return Moment.At(later.Day, time, context.Zone);
        return moment;
    }

    private static Moment? Iso(string text, CalculatorContext context)
    {
        var match = IsoStamp().Match(text);
        if (!match.Success) return null;

        var written = text.ToUpperInvariant();
        const DateTimeStyles styles = DateTimeStyles.AssumeUniversal;
        if (!DateTimeOffset.TryParse(written, CultureInfo.InvariantCulture, styles, out var instant)) return null;

        if (match.Groups["zone"].Success) return new Moment(TimeZoneInfo.ConvertTime(instant, context.Zone), true);

        // Written without a zone, it is this computer's wall clock.
        var local = instant.UtcDateTime;
        return Moment.At(DateOnly.FromDateTime(local), TimeOnly.FromDateTime(local), context.Zone);
    }

    [GeneratedRegex(@"^(?<day>.+?) (?:at )?(?<clock>noon|midnight|[0-9]{1,2}(?::[0-9]{2})? ?(?:am|pm)?)$")]
    private static partial Regex TrailingClock();

    [GeneratedRegex(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}t[0-9]{2}:[0-9]{2}(?::[0-9]{2}(?:\.[0-9]+)?)?(?<zone>z|[+-][0-9]{2}:?[0-9]{2})?$")]
    private static partial Regex IsoStamp();
}
