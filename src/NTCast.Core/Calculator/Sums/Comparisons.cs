using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>"5 > 3" and "1km == 1000m" answer true or false.</summary>
public static partial class Calculator
{
    /// <summary>How close counts as equal, so 0.1 + 0.2 == 0.3.</summary>
    private const double Tolerance = 1e-12;

    private static CalcResult? Comparison(string text)
    {
        var parts = ComparisonOperator().Split(text);
        if (parts.Length != 3) return null;

        var left = new Parser(parts[0]).Run();
        var right = new Parser(parts[2]).Run();
        if (left.Unit is null != right.Unit is null) return null;
        if (left.Unit is { } unit) right = Convert(right, unit);

        var answer = Holds(left.Number, parts[1], right.Number) ? "true" : "false";
        return new CalcResult(answer, answer, "Comparison");
    }

    private static bool Holds(double left, string comparison, double right)
    {
        var equal = IsNearly(left, right);
        return comparison switch
        {
            "=" or "==" => equal,
            "!=" or "≠" => !equal,
            "<" => left < right && !equal,
            ">" => left > right && !equal,
            "<=" or "≤" => left < right || equal,
            _ => left > right || equal,
        };
    }

    private static bool IsNearly(double left, double right) =>
        Math.Abs(left - right) <= Tolerance * Math.Max(1, Math.Max(Math.Abs(left), Math.Abs(right)));

    // Leaves alone the shifts << and >>, and the arrow in "10km -> mi".
    [GeneratedRegex(@"(?<![<>\-])(<=|>=|==|!=|≠|≤|≥|<|>|=)(?![<>=])")]
    private static partial Regex ComparisonOperator();
}
