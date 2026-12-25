using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

/// <summary>A shared amount: "85 + 20% split 3", "split 120 between 4", "120 / 4 people".</summary>
public static partial class Calculator
{
    private const int MostPeople = 10_000;

    private static CalcResult? Split(string text)
    {
        var match = SplitFirst().Match(text);
        if (!match.Success) match = SplitLast().Match(text);
        if (!match.Success) match = DividedByPeople().Match(text);
        if (!match.Success) return null;

        if (!int.TryParse(match.Groups["count"].Value, out var count) || count is < 1 or > MostPeople) return null;

        var total = new Parser(Phrases(match.Groups["amount"].Value, out var asPercent)).Run();
        if (asPercent || total.Percent) return null;

        var share = total with { Number = total.Number / count };
        if (share.Unit is not null) return Quantity(share, "Per person");
        return new CalcResult(Group(share.Number), Plain(share.Number), "Per person");
    }

    private const string Heads = "(?: (?:people|persons|person|ways|way|guests|friends|diners))";

    [GeneratedRegex($"^split (?<amount>.+) (?:between|among|by|into|in) (?<count>[0-9]+){Heads}?$", RegexOptions.IgnoreCase)]
    private static partial Regex SplitFirst();

    [GeneratedRegex($"^(?<amount>.+) (?:split|between|among) (?:(?:between|among|by|into|in) )?(?<count>[0-9]+){Heads}?$", RegexOptions.IgnoreCase)]
    private static partial Regex SplitLast();

    [GeneratedRegex($"^(?<amount>.+?) ?/ ?(?<count>[0-9]+){Heads}$", RegexOptions.IgnoreCase)]
    private static partial Regex DividedByPeople();
}
