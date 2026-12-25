// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): ScriptRomanization.swift.
using System.Text;

namespace NTCast.Core.Search;

/// <summary>What a name in another script gets typed as, routed per script because ICU serves none of them.</summary>
public static class ScriptRomanization
{
    /// <returns>Folded words one space apart, or null when the name is Latin already.</returns>
    public static string? Latin(string name)
    {
        var composed = ValidText.Repair(name).Normalize(NormalizationForm.FormC);
        if (!HasNonLatinLetter(composed)) return null;
        if (Reading(composed) is not { } reading) return null;

        var spaced = string.Join(' ', reading.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var folded = SearchText.Fold(spaced);
        return folded.Length == 0 || folded == SearchText.Fold(name) ? null : folded;
    }

    // Routing

    private static string? Reading(string name)
    {
        // Only the kana romanize: ICU would read the kanji as Mandarin, which is a wrong word.
        if (name.Any(IsKana)) return Transliterator.Shared.ToLatin(string.Concat(name.Where(c => !IsHan(c))));

        var isCyrillic = name.Any(IsCyrillic) && !name.Any(c => IsHan(c) || IsHangul(c));
        return isCyrillic ? CyrillicReading(name) : Transliterator.Shared.ToLatin(name);
    }

    private static bool HasNonLatinLetter(string name) =>
        name.EnumerateRunes().Any(r => Rune.IsLetter(r) && !IsLatin(r.Value));

    private static bool IsLatin(int c) =>
        c is <= 0x2FF                   // Basic Latin, extensions and modifier letters
            or >= 0x1D00 and <= 0x1EFF  // phonetic and Vietnamese letters
            or >= 0x2100 and <= 0x214F  // letter-like symbols
            or >= 0x2C60 and <= 0x2C7F
            or >= 0xA720 and <= 0xA7FF
            or >= 0xFB00 and <= 0xFB06  // ligatures
            or >= 0xFF21 and <= 0xFF5A; // full width

    private static bool IsHan(char c) =>
        c is >= '\u3400' and <= '\u4DBF' or >= '\u4E00' and <= '\u9FFF' or >= '\uF900' and <= '\uFAFF';

    private static bool IsKana(char c) => c is >= '\u3040' and <= '\u30FF' or >= '\u31F0' and <= '\u31FF';

    private static bool IsHangul(char c) =>
        c is >= '\u1100' and <= '\u11FF' or >= '\u3130' and <= '\u318F' or >= '\uA960' and <= '\uA97F'
            or >= '\uAC00' and <= '\uD7AF';

    private static bool IsCyrillic(char c) => c is >= '\u0400' and <= '\u052F';

    // Cyrillic

    /// <summary>ICU's Cyrillic is scientific: Яндекс becomes "andeks", never the "yandeks" people type.</summary>
    private static string CyrillicReading(string name)
    {
        var reading = new StringBuilder();

        foreach (var rune in name.ToLowerInvariant().EnumerateRunes())
        {
            if (rune.IsBmp && CyrillicLatin.TryGetValue((char)rune.Value, out var latin)) reading.Append(latin);
            // Accent marks stay for Fold to remove.
            else if (Rune.IsLetter(rune) || Rune.IsNumber(rune) || IsCombiningMark(rune)) reading.Append(rune);
            else reading.Append(' ');
        }

        return reading.ToString();
    }

    private static bool IsCombiningMark(Rune rune) =>
        Rune.GetUnicodeCategory(rune) == System.Globalization.UnicodeCategory.NonSpacingMark;

    private static readonly Dictionary<char, string> CyrillicLatin = new()
    {
        ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['ґ'] = "g", ['д'] = "d", ['е'] = "e", ['ё'] = "yo", ['є'] = "ye",
        ['ж'] = "zh", ['з'] = "z", ['и'] = "i", ['і'] = "i", ['ї'] = "yi", ['й'] = "y", ['к'] = "k", ['л'] = "l", ['м'] = "m",
        ['н'] = "n", ['о'] = "o", ['п'] = "p", ['р'] = "r", ['с'] = "s", ['т'] = "t", ['у'] = "u", ['ў'] = "u", ['ф'] = "f",
        ['х'] = "kh", ['ц'] = "ts", ['ч'] = "ch", ['ш'] = "sh", ['щ'] = "shch", ['ъ'] = "", ['ы'] = "y", ['ь'] = "",
        ['э'] = "e", ['ю'] = "yu", ['я'] = "ya",
    };
}
