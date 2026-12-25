using System.Globalization;
using System.Text.RegularExpressions;

namespace NTCast.Core.Calc;

public static partial class Calculator
{
    /// <summary>A tight fraction before a unit is one amount: "3/8 in" and "1 1/2 cups".</summary>
    private static partial class Fractions
    {
        public static string Join(string text) => Fraction().Replace(text, match => Amount(text, match));

        private static string Amount(string text, Match match)
        {
            // Without a unit after it, 3/4 stays an ordinary division.
            if (Units.At(text, match.Index + match.Length) is null) return match.Value;

            var bottom = Number(match, "bottom");
            if (bottom == 0) return match.Value;

            var whole = match.Groups["whole"].Success ? Number(match, "whole") : 0;
            var amount = whole + Number(match, "top") / bottom;
            var separator = match.Value.EndsWith(' ') ? " " : "";
            return amount.ToString("0.###############", CultureInfo.InvariantCulture) + separator;
        }

        private static double Number(Match match, string group) =>
            double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);

        [GeneratedRegex(@"(?<![0-9.,/])(?:(?<whole>[0-9]{1,9}) )?(?<top>[0-9]{1,9})/(?<bottom>[0-9]{1,9}) ?")]
        private static partial Regex Fraction();
    }
}
