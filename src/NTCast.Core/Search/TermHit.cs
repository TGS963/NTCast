// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): LauncherOrder.swift.
namespace NTCast.Core.Search;

internal enum TermKind { None, Overbounds, Prefix, Exact }

/// <summary>How a past search term relates to the query.</summary>
/// <param name="Length">The stored term's length.</param>
internal readonly record struct TermHit(TermKind Kind, int Length)
{
    /// <summary>How many characters a query may run past a stored term and still be read as it.</summary>
    private const int OverboundsReach = 3;
    /// <summary>A stored term this long is specific enough to reorder a longer query.</summary>
    private const int OverboundsFloor = 3;

    public bool IsLongOverbounds => Kind == TermKind.Overbounds && Length >= OverboundsFloor;

    /// <summary>Newest term first: an exact one wins outright, then the newest prefix.</summary>
    public static TermHit Of(IReadOnlyList<string> terms, string query)
    {
        var best = default(TermHit);

        foreach (var stored in terms.Reverse().Where(t => t.Length > 0))
        {
            if (stored == query) return new(TermKind.Exact, stored.Length);

            if (stored.StartsWith(query, StringComparison.Ordinal))
            {
                if (best.Kind != TermKind.Prefix) best = new(TermKind.Prefix, stored.Length);
            }
            else if (IsOverrun(stored, query) && best.Kind is TermKind.None or TermKind.Overbounds && stored.Length > best.Length)
                best = new(TermKind.Overbounds, stored.Length);
        }

        return best;
    }

    private static bool IsOverrun(string stored, string query) =>
        query.StartsWith(stored, StringComparison.Ordinal) && query.Length - stored.Length <= OverboundsReach;
}
