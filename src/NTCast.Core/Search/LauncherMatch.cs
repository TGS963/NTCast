// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): LauncherMatch.swift.
namespace NTCast.Core.Search;

/// <param name="Skipped">Query separators with nothing to land on.</param>
public readonly record struct MatchOutcome(int Score, int Skipped)
{
    public static readonly MatchOutcome Exact = new(int.MaxValue, 0);
    public bool IsExact => Score == int.MaxValue;
}

public enum SearchSensitivity { Low, Medium, High }

/// <summary>The best alignment of a query over a text, where a word start outscores any other letter.</summary>
public static class LauncherMatch
{
    private const int None = int.MinValue;

    public static MatchOutcome? Match(SearchText query, SearchText target)
    {
        string q = query.Units, t = target.Units;
        if (q.Length == 0) return null;
        if (q == t) return MatchOutcome.Exact;
        var letters = q.Count(c => !IsSeparator(c));
        return letters > t.Length ? null : Align(q, t, target.Humps, letters);
    }

    public static bool Accepts(this SearchSensitivity sensitivity, MatchOutcome outcome, int queryLength)
    {
        if (outcome.IsExact) return true;
        var length = queryLength - outcome.Skipped;
        return sensitivity switch
        {
            SearchSensitivity.Low => true,
            SearchSensitivity.Medium => outcome.Score >= 1.5 * (length - 2) + 4,
            _ => outcome.Score > 2 * length,
        };
    }

    public static bool IsSeparator(char c) => c is '\t' or '\n' or ' ' or '(' or ')' or '-' or '.' or '/' or '[' or ']';

    /// <summary>One row per query character; a running maximum keeps a row linear in the text.</summary>
    private static MatchOutcome? Align(string q, string t, IReadOnlyList<int> humps, int letters)
    {
        var width = t.Length;
        int[] previous = new int[width], current = new int[width];
        Array.Fill(previous, None);
        Array.Fill(current, None);
        // The first column the last kept row matched at; the next row starts after it.
        int anchor = -1, rowStart = 0, rowEnd = 0, matched = 0, skipped = 0;

        foreach (var unit in q)
        {
            var unitIsSeparator = IsSeparator(unit);
            var lower = anchor + 1;
            // Matched separators count against letters still owed, so the bound can pass the end.
            var upper = Math.Min(width, width - (letters - 1 - matched));
            int first = -1, gapBest = None;
            for (var column = lower; column < upper; column++)
            {
                if (anchor >= 0 && column - 2 >= anchor) gapBest = Math.Max(gapBest, previous[column - 2]);
                var same = t[column] == unit;
                var bothSeparators = !same && unitIsSeparator && IsSeparator(t[column]);
                if (!same && !bothSeparators) { current[column] = None; continue; }

                var points = bothSeparators ? 1 : anchor < 0 && column == 0 ? 4 : WordPoints(t, column, humps);
                if (anchor < 0) current[column] = points;
                else
                {
                    var best = previous[column - 1] == None ? None : previous[column - 1] + points;
                    if (gapBest != None) best = Math.Max(best, gapBest + points - 1);
                    current[column] = best;
                }
                if (first < 0) first = column;
            }

            if (first >= 0)
            {
                (anchor, rowStart, rowEnd) = (first, lower, upper);
                matched++;
                (previous, current) = (current, previous);
            }
            else if (unitIsSeparator) skipped++;
            else return null;
        }

        if (anchor < 0) return null;
        var result = previous.AsSpan(rowStart, rowEnd - rowStart).ToArray().Max();
        return result == None ? null : new MatchOutcome(result, skipped);
    }

    private static int WordPoints(string t, int column, IReadOnlyList<int> humps) =>
        (column > 0 && IsSeparator(t[column - 1]) && !IsSeparator(t[column])) || humps.Contains(column) ? 3 : 2;
}
