// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): LauncherOrder.swift.
using System.Globalization;

namespace NTCast.Core.Search;

/// <summary>Puts the entries a query finds in order, best first.</summary>
public static class LauncherOrder
{
    private sealed record Candidate<T>(T Item, EntryFacts? Facts, Signals Signals, int Position);

    public static List<T> Ranked<T>(IEnumerable<T> items, string query, SearchSensitivity sensitivity, int limit,
        Func<T, SearchProfile> profile, Func<T, Signals> signals)
    {
        var search = SearchQuery.Of(query);
        if (search.IsEmpty) return [];
        var found = new List<Candidate<T>>();
        var position = 0;
        foreach (var item in items)
        {
            var s = signals(item);
            if (EntryFacts.Of(profile(item), s, search, sensitivity) is { } facts) found.Add(new(item, facts, s, position));
            position++;
        }
        found.Sort((a, b) => Compare(a, b, search.Latin.Units.Length) is var order && order != 0 ? order : a.Position.CompareTo(b.Position));
        return found.Take(limit).Select(c => c.Item).ToList();
    }

    /// <summary>The empty list: most used first, then aliased entries, then by kind and name.</summary>
    public static List<T> ByUsage<T>(IEnumerable<T> items, Func<T, Signals> signals)
    {
        var all = items.Select((item, i) => new Candidate<T>(item, null, signals(item), i)).ToList();
        all.Sort((a, b) => Tiebreak(a, b) is var order && order != 0 ? order : a.Position.CompareTo(b.Position));
        return all.Select(c => c.Item).ToList();
    }

    /// <summary>Negative puts a first; the first rule that separates the two decides.</summary>
    private static int Compare<T>(Candidate<T> a, Candidate<T> b, int length)
    {
        if (a.Facts is not { } x || b.Facts is not { } y) return Tiebreak(a, b);
        if (x.Alias != y.Alias && (x.Alias == AliasHit.Exact || y.Alias == AliasHit.Exact)) return x.Alias == AliasHit.Exact ? -1 : 1;
        if (x.Boosted != y.Boosted)
        {
            var (boosted, other) = x.Boosted ? (a, b) : (b, a);
            var used = other.Signals.Usage.Frecency;
            if (!(used > 1 && used > boosted.Signals.Usage.Frecency)) return x.Boosted ? -1 : 1;
        }
        if (length > 3 && (x.TitleExact || y.TitleExact))
            return x.TitleExact && y.TitleExact ? First(TermStrength(x.Term, y.Term), Frecency(a, b), OwnSpellingFirst(x, y), Tiebreak(a, b)) : x.TitleExact ? -1 : 1;
        bool xExact = x.Term.Kind == TermKind.Exact, yExact = y.Term.Kind == TermKind.Exact;
        if (xExact || yExact) return xExact && yExact ? Tiebreak(a, b) : xExact ? -1 : 1;
        if (x.SubtitleExact || y.SubtitleExact)
            return x.SubtitleExact && y.SubtitleExact ? First(Frecency(a, b), Down(x.Title, y.Title), Tiebreak(a, b)) : x.SubtitleExact ? -1 : 1;
        if (x.Alias == AliasHit.Prefix != (y.Alias == AliasHit.Prefix)) return x.Alias == AliasHit.Prefix ? -1 : 1;
        bool xPrefix = x.Term.Kind == TermKind.Prefix, yPrefix = y.Term.Kind == TermKind.Prefix;
        if (xPrefix != yPrefix) return xPrefix ? -1 : 1;
        if (xPrefix && Frecency(a, b) is var used2 && used2 != 0) return used2;
        if (x.Term.IsLongOverbounds || y.Term.IsLongOverbounds)
        {
            if (x.Term.IsLongOverbounds != y.Term.IsLongOverbounds) return x.Term.IsLongOverbounds ? -1 : 1;
            if (x.Term.Length != y.Term.Length) return Down(x.Term.Length, y.Term.Length);
        }
        return First(Down(Math.Max(x.Title, x.Subtitle), Math.Max(y.Title, y.Subtitle)), Frecency(a, b), Down(x.Title, y.Title),
            Down(x.TitlePrefix, y.TitlePrefix),
            OwnSpellingFirst(x, y), Down(a.Signals.Priority, b.Signals.Priority), Collate(a, b));
    }

    private static int Tiebreak<T>(Candidate<T> a, Candidate<T> b) => First(Frecency(a, b),
        Down(a.Signals.Alias is not null, b.Signals.Alias is not null), Down(a.Signals.Priority, b.Signals.Priority), Collate(a, b));

    private static int TermStrength(TermHit x, TermHit y) =>
        x.Kind != y.Kind ? Down(x.Kind, y.Kind) : x.Kind == TermKind.Overbounds ? Down(x.Length, y.Length) : 0;

    /// <summary>A name matched as written beats one reached only through its Latin reading.</summary>
    private static int OwnSpellingFirst(EntryFacts x, EntryFacts y) => x.ReadingOnly.CompareTo(y.ReadingOnly);

    private static int Frecency<T>(Candidate<T> a, Candidate<T> b) => Down(a.Signals.Usage.Frecency, b.Signals.Usage.Frecency);

    /// <summary>Numeric and case-blind: Item 2 before Item 10.</summary>
    private static int Collate<T>(Candidate<T> a, Candidate<T> b) => CultureInfo.CurrentCulture.CompareInfo.Compare(
        a.Signals.Title, b.Signals.Title, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

    private static int Down<T>(T left, T right) => Comparer<T>.Default.Compare(right, left);
    private static int First(params ReadOnlySpan<int> orders)
    {
        foreach (var order in orders) if (order != 0) return order;
        return 0;
    }
}
