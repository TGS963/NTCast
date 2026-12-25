using System.Globalization;
using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <param name="Display">Grouped for reading.</param>
/// <param name="Copy">Ungrouped, for pasting elsewhere.</param>
public sealed record CalcResult(string Display, string Copy, string Detail, bool IsError = false);

/// <summary>
/// Arithmetic, percentages, functions, comparisons, bitwise operators, splits, ratios, averages, number bases,
/// unit conversion, dates and time zones. Behaviour follows Tinycast's
/// calculator and is checked against its test tables; currency is not covered.
/// </summary>
public static partial class Calculator
{
    private const int MaximumLength = 512;

    /// <summary>Null when the text is not a calculation, including a bare number.</summary>
    public static CalcResult? Evaluate(string input) =>
        Evaluate(input, DateTimeOffset.Now, TimeZoneInfo.Local, CultureInfo.CurrentCulture);

    /// <summary>The same, at a given moment, time zone and culture.</summary>
    public static CalcResult? Evaluate(string input, DateTimeOffset now, TimeZoneInfo localZone, CultureInfo culture)
    {
        if (input.Length > MaximumLength) return null;
        var context = new CalculatorContext(now, localZone, culture);

        // Each idea says null when the text is not its kind of question.
        return DateSums.Evaluate(input, context)
            ?? TimeZoneSums.Evaluate(input, context)
            ?? Arithmetic(input);
    }

    private static CalcResult? Arithmetic(string input)
    {
        if (!input.Any(c => char.IsAsciiDigit(c) || c is 'π')
            && !input.Contains('(') && !input.Contains(" pi", StringComparison.OrdinalIgnoreCase)) return null;
        var text = Fractions.Join(Normalize(input));
        // A trailing operator keeps the last result on screen while the next operand is typed.
        var trimmed = TrailingOperator().Replace(text, "");
        var hadTrailing = trimmed != text && trimmed.Length > 0;
        try
        {
            return Split(trimmed)
                ?? Ratio(trimmed)
                ?? Statistic(trimmed)
                ?? Comparison(trimmed)
                ?? Solve(trimmed, hadTrailing);
        }
        catch (CalcException error) { return error.Shown ? new CalcResult(error.Message, "", "Cannot calculate", true) : null; }
    }

    private static CalcResult? Solve(string text, bool allowBare)
    {
        if (Conversion().Match(text) is { Success: true } conversion)
        {
            var (source, target) = (conversion.Groups[1].Value, conversion.Groups[2].Value.Trim());
            if (Base(target) is { } radix) return InBase(new Parser(source).Run(), radix);
            if (Units.Find(target) is { } unit)
            {
                if (unit.Category == "temperature") source = AttachedKelvin().Replace(source, "$1 K");
                var value = new Parser(source).Run();
                if (value.Unit is null) return null;
                return Quantity(Convert(value, unit), $"{value.Unit.Name} to {unit.Name}");
            }
        }

        var parser = new Parser(Phrases(text, out var asPercent));
        var result = parser.Run();
        if (asPercent) return result.Unit is null ? new CalcResult(Group(result.Number * 100) + "%", Plain(result.Number * 100) + "%", "Percentage") : null;
        if (result.Unit is { } own && parser.Operations == 0 && !allowBare)
            return Units.Companion(own) is { } companion ? Quantity(Convert(result, companion), $"{own.Name} to {companion.Name}") : null;
        if (result.Unit is not null) return Quantity(result, result.Unit.Name);
        return parser.Operations == 0 && !allowBare ? null : new CalcResult(Group(result.Number), Plain(result.Number), "Result");
    }

    internal readonly record struct Value(double Number, Unit? Unit = null, bool Percent = false);

    internal sealed class CalcException(string message, bool shown = false) : Exception(message)
    {
        public bool Shown => shown;
    }

    internal static Value Convert(Value value, Unit target)
    {
        var source = value.Unit!;
        if (source.Category != target.Category)
            throw new CalcException($"Cannot convert {Label(source)} to {Label(target)}.", shown: true);
        return ReferenceEquals(source, target) ? value
            : new Value((value.Number * source.Factor + source.Offset - target.Offset) / target.Factor, target);
    }

    private static string Label(Unit unit) => unit.Category switch
    {
        "digitalStorage" => "Digital Storage",
        var name => char.ToUpperInvariant(name[0]) + WordBreak().Replace(name[1..], " $0"),
    };

    private static string Normalize(string input) => WideSpace().Replace(input, " ").Trim()
        .Replace("×", "*").Replace("·", "*").Replace("÷", "/").Replace("−", "-").Replace("**", "^").Replace("²", "2").Replace("³", "3");

    /// <summary>Rewrites worded sums into operators. Each pattern has to cover the whole text.</summary>
    private static string Phrases(string text, out bool asPercent)
    {
        asPercent = ShareOf().Match(text) is { Success: true };
        if (asPercent) text = ShareOf().Replace(text, "($1)/($2)");
        foreach (var (pattern, replacement) in Wordings) text = pattern.Replace(text, replacement);
        return text;
    }

    private static readonly (Regex, string)[] Wordings =
    [
        (Words(@"^(.+?)% off (.+)$"), "($2)*(1-($1)/100)"),
        (Words(@"^(.+?)% decrease (?:from|on|of) (.+)$"), "($2)*(1-($1)/100)"),
        (Words(@"^(.+?)% increase (?:on|from|of) (.+)$"), "($2)*(1+($1)/100)"),
        (Words(@"^(.+?)% tip (?:on|of) (.+)$"), "($2)*($1)/100"),
        (Words(@"^(.+?)% on (.+)$"), "($2)*(1+($1)/100)"),
        (Words(@"^(.+?) is (.+?)% of what$"), "($1)/(($2)/100)"),
        (Words(@"\bsquare root of\b"), " sqrt "),
        (Words(@"\bcube root of\b"), " cbrt "),
        (Words(@"\s+squared\b"), "^2"),
        (Words(@"\s+cubed\b"), "^3"),
        (Words(@"\s+(?:to the power of|power)\s+"), "^"),
        (Words(@"(?<=%) of "), "*"),
    ];

    private static Regex Words(string pattern) => new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // Formatting

    private static CalcResult Quantity(Value value, string detail) =>
        new($"{Group(value.Number)} {value.Unit!.Symbol}", $"{Plain(value.Number)} {value.Unit.Symbol}", detail);

    private static string Group(double number)
    {
        var plain = Plain(number);
        if (plain.Contains('e')) return plain;
        var sign = plain[0] == '-' ? "-" : "";
        var parts = plain[sign.Length..].Split('.');
        var digits = Thousands().Replace(parts[0], ",");
        return sign + digits + (parts.Length > 1 ? "." + parts[1] : "");
    }

    /// <summary>Whole numbers stay exact up to 2^53; everything else keeps ten significant digits.</summary>
    private static string Plain(double number)
    {
        if (!double.IsFinite(number)) throw new CalcException("not finite");
        if (number == 0) return "0";
        return Math.Abs(number) <= 9007199254740992 && number == Math.Truncate(number)
            ? number.ToString("F0", CultureInfo.InvariantCulture)
            : number.ToString("G10", CultureInfo.InvariantCulture).Replace('E', 'e');
    }

    private static int? Base(string name) => name.ToLowerInvariant() switch
    {
        "hex" or "hexadecimal" => 16, "binary" or "bin" => 2, "octal" or "oct" => 8, "decimal" or "dec" => 10, _ => null,
    };

    private static CalcResult? InBase(Value value, int radix)
    {
        if (value.Unit is not null || value.Number != Math.Truncate(value.Number) || Math.Abs(value.Number) > 9007199254740992) return null;
        if (radix == 10) return new CalcResult(Group(value.Number), Plain(value.Number), "Decimal");
        var digits = System.Convert.ToString((long)Math.Abs(value.Number), radix).ToUpperInvariant();
        var (prefix, name) = radix switch { 16 => ("0x", "Hexadecimal"), 2 => ("0b", "Binary"), _ => ("0o", "Octal") };
        var shown = (value.Number < 0 ? "-" : "") + prefix + digits;
        return new CalcResult(shown, shown, name);
    }

    [GeneratedRegex(@"[\s\u00A0\u2009\u202F]+")] private static partial Regex WideSpace();
    [GeneratedRegex(@"\s*[-+*/^=]+$|(?<=\d)\s+[xX]$")] private static partial Regex TrailingOperator();
    [GeneratedRegex(@"^(.+)(?:\s(?:to|in|as)\s|\s*(?:->|→)\s*)(.+)$", RegexOptions.IgnoreCase)] private static partial Regex Conversion();
    [GeneratedRegex(@"^\s*(-?[\d.,]+)[kK]\s*$")] private static partial Regex AttachedKelvin();
    [GeneratedRegex(@"^(.+?) (?:as|is what) (?:a )?(?:%|percent) of (.+)$", RegexOptions.IgnoreCase)] private static partial Regex ShareOf();
    [GeneratedRegex(@"(?<=\d)(?=(?:\d{3})+$)")] private static partial Regex Thousands();
    [GeneratedRegex(@"[A-Z]")] private static partial Regex WordBreak();
}
