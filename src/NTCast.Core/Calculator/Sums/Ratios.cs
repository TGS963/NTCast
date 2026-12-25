using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>"ratio of 1920 to 1080" reduces to 16 : 9.</summary>
public static partial class Calculator
{
    /// <summary>Decimal places a term may have and still be scaled to a whole number.</summary>
    private const int RatioDecimals = 6;

    private static CalcResult? Ratio(string text)
    {
        var match = RatioPattern().Match(text);
        if (!match.Success) return null;

        var first = new Parser(match.Groups["first"].Value).Run();
        var second = new Parser(match.Groups["second"].Value).Run();
        if (first.Unit is null != second.Unit is null) return null;
        if (first.Unit is { } unit) second = Convert(second, unit);

        if (Reduce(first.Number, second.Number) is not var (left, right)) return null;
        var display = $"{Group(left)} : {Group(right)}";
        return new CalcResult(display, $"{Plain(left)}:{Plain(right)}", "Ratio");
    }

    private static (double, double)? Reduce(double first, double second)
    {
        if (first <= 0 || second <= 0) return null;

        // Turns 1.5 to 1 into 15 to 10, which reduces to 3 to 2.
        for (var places = 0; places <= RatioDecimals; places++)
        {
            var scale = Math.Pow(10, places);
            var (left, right) = (Math.Round(first * scale), Math.Round(second * scale));
            if (!IsNearly(left, first * scale) || !IsNearly(right, second * scale)) continue;

            var (a, b) = (left, right);
            while (b != 0) (a, b) = (b, a % b);
            return a == 0 ? null : (left / a, right / a);
        }
        return (first, second);
    }

    [GeneratedRegex(@"^ratio of (?<first>.+) to (?<second>.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex RatioPattern();
}
