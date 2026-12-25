namespace NTCast.Core.Calc;

/// <summary>Questions about dates: countdowns, shifts, differences, weekdays and unix time.</summary>
internal static class DateSums
{
    private const int MaximumLength = 128;

    public static CalcResult? Evaluate(string input, CalculatorContext context)
    {
        // Every question here has at least two words or a number, so an app search stops at once.
        if (input.Length > MaximumLength || !input.Any(c => c == ' ' || char.IsAsciiDigit(c))) return null;

        var text = DateText.Clean(input);
        try
        {
            return Timestamps.Evaluate(text, context)
                ?? DateDistances.Evaluate(text, context)
                ?? DateShifts.Evaluate(text, context)
                ?? DateFacts.Evaluate(text, context);
        }
        // Dates pushed past the calendar's ends, such as "today + 99999 years".
        catch (ArgumentException) { return null; }
    }
}
