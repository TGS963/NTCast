using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>Questions about a list: "average of 10, 20 and 30", "median of 3 km, 1 km, 2 km".</summary>
public static partial class Calculator
{
    private static CalcResult? Statistic(string text)
    {
        var match = StatisticPattern().Match(text);
        if (!match.Success) return null;

        var items = ListSeparator().Split(match.Groups["list"].Value);
        if (items.Length < 2) return null;
        var values = items.Select(item => new Parser(item).Run()).ToList();

        var (function, name) = Reduction(match.Groups["kind"].Value.ToLowerInvariant());
        if (Reduce(function, values) is not { } result) return null;

        if (result.Unit is not null) return Quantity(result, name);
        return new CalcResult(Group(result.Number), Plain(result.Number), name);
    }

    private static (string Function, string Name) Reduction(string kind) => kind switch
    {
        "average of" or "avg of" or "mean of" => ("average", "Average"),
        "midpoint between" or "midpoint of" or "halfway between" => ("average", "Midpoint"),
        "median of" => ("median", "Median"),
        "sum of" or "total of" => ("sum", "Sum"),
        "min of" or "smaller of" or "lesser of" => ("min", "Minimum"),
        "max of" or "larger of" or "greater of" => ("max", "Maximum"),
        "lcm of" or "lowest common multiple of" or "least common multiple of" => ("lcm", "Result"),
        _ => ("gcd", "Result"),
    };

    private static Value? Reduce(string function, List<Value> values)
    {
        if (function == "median") return Median(values);
        if (function != "average") return Functions.Apply(function, values);

        return Functions.Apply("sum", values) is { } sum ? sum with { Number = sum.Number / values.Count } : null;
    }

    private static Value? Median(List<Value> values)
    {
        // Summing first proves the units agree, and says which one the answer is in.
        if (Functions.Apply("sum", values) is not { } sum) return null;

        var sorted = values.Select(value => sum.Unit is { } unit ? Convert(value, unit).Number : value.Number).Order().ToList();
        var middle = sorted.Count / 2;
        var median = sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
        return sum with { Number = median };
    }

    [GeneratedRegex(@"^(?<kind>(?:average|avg|mean|median|sum|total|min|max|smaller|lesser|larger|greater) of|midpoint (?:between|of)|halfway between|(?:gcd|gcf|lcm) of|(?:greatest common (?:divisor|factor)|(?:lowest|least) common multiple) of) (?<list>.+)$", RegexOptions.IgnoreCase)]
    private static partial Regex StatisticPattern();

    // A comma followed by three digits groups thousands, as in 1,000.
    [GeneratedRegex(@" and |,(?![0-9]{3}(?![0-9])) *", RegexOptions.IgnoreCase)]
    private static partial Regex ListSeparator();
}
