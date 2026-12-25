// Windows strings may hold broken UTF-16, which normalization and ICU refuse.
using System.Text;

namespace NTCast.Core.Search;

public static class ValidText
{
    private const string Replacement = "\uFFFD";

    /// <summary>Lone surrogates and noncharacters become the replacement mark, so nothing downstream throws.</summary>
    public static string Repair(string raw)
    {
        var repaired = new StringBuilder(raw.Length);

        // Enumerating runes already turns a lone surrogate into the replacement mark.
        foreach (var rune in raw.EnumerateRunes())
        {
            if (IsNoncharacter(rune.Value)) repaired.Append(Replacement);
            else repaired.Append(rune);
        }

        return repaired.ToString();
    }

    private static bool IsNoncharacter(int value) =>
        value is >= 0xFDD0 and <= 0xFDEF || (value & 0xFFFE) == 0xFFFE;
}
