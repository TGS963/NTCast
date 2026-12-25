using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>A single date: "weekday of 25 dec", or a written one such as "25 aug" or "next monday".</summary>
internal static partial class DateFacts
{
    public static CalcResult? Evaluate(string text, CalculatorContext context) =>
        WeekdayOf(text, context) ?? Written(text, context);

    private static CalcResult? WeekdayOf(string text, CalculatorContext context)
    {
        var match = WeekdayQuestion().Match(text);
        if (!match.Success) return null;
        if (DayWords.Parse(match.Groups["day"].Value, Bias.Neutral, context) is not { } phrase) return null;

        var weekday = DateText.Weekday(phrase.Day);
        return new CalcResult(weekday, weekday, DateText.Day(phrase.Day, context));
    }

    /// <summary>
    /// Only phrases that are clearly a date answer on their own: "may" and "monday" are app searches,
    /// and 3/4 is a sum.
    /// </summary>
    private static CalcResult? Written(string text, CalculatorContext context)
    {
        if (!LooksWritten().IsMatch(text)) return null;
        if (MomentWords.Parse(text, Bias.Neutral, context) is not { IsNumbersOnly: false, IsClockOnly: false } phrase) return null;

        var display = DateText.Full(phrase.Moment, context);
        return new CalcResult(display, display, DateText.Weekday(phrase.Moment.Day));
    }

    [GeneratedRegex(@"^(?:what )?(?:weekday|day of the week|day) (?:on |of |is |for )(?:the )?(?<day>.+?)\??$")]
    private static partial Regex WeekdayQuestion();

    // A month beside a number, a "next/last/end of" phrase, or a relative day with a time.
    [GeneratedRegex(@"^(?:[0-9]{1,2}(?:st|nd|rd|th)?\.? ?(?:of )?(?:jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)|(?:jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec)[a-z]*\.? ?[0-9]|[0-9]{1,2}\.[0-9]{1,2}\.[0-9]{2}|(?:next|last) [a-z]|(?:end|start|beginning) of |(?:today|tomorrow|yesterday) (?:at )?(?:[0-9]|noon|midnight))")]
    private static partial Regex LooksWritten();
}
