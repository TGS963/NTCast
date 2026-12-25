// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): LauncherMatch.swift.
using System.Globalization;
using System.Text;

namespace NTCast.Core.Search;

/// <summary>Text folded once per index change, never per keystroke.</summary>
public sealed class SearchText
{
    public string Units { get; }
    /// <summary>Word starts no separator marks, such as a capital after a lowercase letter.</summary>
    public IReadOnlyList<int> Humps { get; }

    public SearchText(string raw) : this(Fold(raw), FindHumps(raw)) { }

    private SearchText(string units, IReadOnlyList<int> humps) => (Units, Humps) = (units, humps);

    /// <summary>Reads another script the way it is typed: 微信 as "wei xin". Too slow to call per name per keystroke.</summary>
    public static SearchText Romanized(string raw) =>
        ScriptRomanization.Latin(raw) is { } latin ? new SearchText(latin, []) : new SearchText(raw);

    public bool IsEmpty => Units.Length == 0;

    /// <summary>Two texts as one phrase, so "brew search" reaches Search under Brew.</summary>
    public SearchText Joined(SearchText other) =>
        new(Units + " " + other.Units, [.. Humps, .. other.Humps.Select(h => h + Units.Length + 1)]);

    /// <summary>Ignores case, accents, character width and invisible formatting marks.</summary>
    public static string Fold(string raw)
    {
        var folded = new StringBuilder(raw.Length);

        foreach (var c in ValidText.Repair(raw).Normalize(NormalizationForm.FormKD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.Format) continue;
            AppendLowercase(folded, c);
        }

        return folded.ToString().Normalize(NormalizationForm.FormC);
    }

    private static void AppendLowercase(StringBuilder folded, char c)
    {
        var lower = char.ToLowerInvariant(c);

        // German sharp s is typed "ss".
        if (lower is '\u00DF' or '\u1E9E') folded.Append("ss");
        // Greek sigma has a second shape at the end of a word.
        else if (lower == '\u03C2') folded.Append('\u03C3');
        else folded.Append(lower);
    }

    /// <summary>ASCII only: its fold keeps every index, where a non-ASCII fold can shift them.</summary>
    private static List<int> FindHumps(string raw)
    {
        var humps = new List<int>();
        char beforePrevious = '\0', previous = '\0';
        for (var i = 0; i < raw.Length; i++)
        {
            var c = raw[i];
            if (c >= 0x80) return [];
            var upper = char.IsAsciiLetterUpper(c);
            var lower = char.IsAsciiLetterLower(c);
            if ((char.IsAsciiLetterLower(previous) && upper) || (char.IsAsciiDigit(previous) && (upper || lower)))
                humps.Add(i);
            // The capital before this lowercase letter ends an acronym and starts a word.
            else if (char.IsAsciiLetterUpper(beforePrevious) && char.IsAsciiLetterUpper(previous) && lower)
                humps.Add(i - 1);
            (beforePrevious, previous) = (previous, c);
        }
        return humps;
    }
}
