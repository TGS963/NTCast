using System.Globalization;
using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>Unix time both ways: "unix 0", "1800000000 to date", "25 dec to unix".</summary>
internal static partial class Timestamps
{
    /// <summary>A number this large is read as milliseconds: as seconds it would be the year 5138.</summary>
    private const decimal FirstMillisecondValue = 100_000_000_000;

    public static CalcResult? Evaluate(string text, CalculatorContext context)
    {
        if (text is "current timestamp" or "current unix timestamp" or "unix timestamp") text = "now to unix";
        return ToUnix(text, context) ?? ToDate(text, context);
    }

    private static CalcResult? ToUnix(string text, CalculatorContext context)
    {
        var match = ToUnixPattern().Match(text);
        if (!match.Success) return null;

        var source = match.Groups["source"].Value;
        var instant = Stamp(source, context)
            ?? DateShifts.Shift(source, context)?.Instant
            ?? MomentWords.Parse(source, Bias.Neutral, context)?.Moment.Instant;
        if (instant is not { } found) return null;

        var inMilliseconds = match.Groups["milliseconds"].Success;
        var value = inMilliseconds ? found.ToUnixTimeMilliseconds() : found.ToUnixTimeSeconds();

        var display = value.ToString("#,##0", CultureInfo.InvariantCulture);
        var unit = inMilliseconds ? "Unix milliseconds" : "Unix seconds";
        return new CalcResult(display, value.ToString(CultureInfo.InvariantCulture), unit);
    }

    private static CalcResult? ToDate(string text, CalculatorContext context)
    {
        var suffixed = text.EndsWith(" to date", StringComparison.Ordinal);
        var source = suffixed ? text[..^" to date".Length] : text;

        var instant = Stamp(source, context);
        if (instant is null && suffixed)
            instant = LargeNumber().IsMatch(source) ? Stamp("unix " + source, context)
                : source.Contains('t') ? MomentWords.Parse(source, Bias.Neutral, context)?.Moment.Instant
                : null;
        if (instant is not { } found) return null;

        var local = new Moment(TimeZoneInfo.ConvertTime(found, context.Zone), true);
        var display = DateText.Full(local, context);
        return new CalcResult(display, display, DateText.Weekday(local.Day));
    }

    /// <summary>"unix 1234", "1234 unix ms".</summary>
    private static DateTimeOffset? Stamp(string text, CalculatorContext context)
    {
        var match = StampPattern().Match(text);
        if (!match.Success) return null;
        if (!decimal.TryParse(match.Groups["value"].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)) return null;

        var isMilliseconds = match.Groups["milliseconds"].Success || Math.Abs(value) >= FirstMillisecondValue;
        var milliseconds = isMilliseconds ? value : value * 1000;
        var instant = DateTimeOffset.FromUnixTimeMilliseconds((long)milliseconds);
        return TimeZoneInfo.ConvertTime(instant, context.Zone);
    }

    [GeneratedRegex(@"^(?<source>.+) to unix(?<milliseconds> ms)?$")]
    private static partial Regex ToUnixPattern();

    [GeneratedRegex(@"^(?:unix (?<value>-?[0-9]{1,15}(?:\.[0-9]+)?)(?<milliseconds> ms)?|(?<value>-?[0-9]{1,15}(?:\.[0-9]+)?) unix(?<milliseconds> ms)?)$")]
    private static partial Regex StampPattern();

    [GeneratedRegex(@"^[0-9]{9,15}$")]
    private static partial Regex LargeNumber();
}
