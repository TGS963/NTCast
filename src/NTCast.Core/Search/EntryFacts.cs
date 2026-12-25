// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): LauncherOrder.swift.
namespace NTCast.Core.Search;

internal enum AliasHit { None, Prefix, Exact }

/// <summary>How one entry matched one query: everything the ordering compares.</summary>
/// <param name="Title">The best score of the title and alternate names; an exact hit is the largest.</param>
/// <param name="ReadingOnly">Matched nothing as written, so at most through its Latin reading.</param>
internal sealed record EntryFacts(AliasHit Alias, bool Boosted, bool TitleExact, int Title, bool TitlePrefix,
    bool SubtitleExact, int Subtitle, TermHit Term, bool ReadingOnly)
{
    /// <returns>Null when the entry does not match at all.</returns>
    public static EntryFacts? Of(SearchProfile profile, Signals signals, SearchQuery query, SearchSensitivity sensitivity)
    {
        var alias = HitAlias(signals.Alias, query.Typed);
        var names = NamesAsTyped(profile, signals, alias);

        var title = LauncherMatch.Match(query.Latin, profile.Title);
        var typed = names.Select(name => LauncherMatch.Match(query.Typed, name)).ToList();
        var subtitle = profile.Subtitle is null ? null : LauncherMatch.Match(query.Latin, profile.Subtitle);

        bool Passes(MatchOutcome? outcome, SearchText text) => outcome is { } hit && sensitivity.Accepts(hit, text.Units.Length);
        var found = alias != AliasHit.None
            || Passes(title, query.Latin)
            || typed.Any(outcome => Passes(outcome, query.Typed))
            || Passes(subtitle, query.Latin)
            || profile.Keywords.Any(keyword => Passes(LauncherMatch.Match(query.Latin, keyword), query.Latin));
        if (!found) return null;

        return new EntryFacts(alias,
            Boosted: signals.Boosts?.Contains(query.Typed.Units) ?? false,
            TitleExact: title is { IsExact: true } || typed.Any(o => o is { IsExact: true }),
            Title: typed.Aggregate(Score(title), (best, o) => Math.Max(best, Score(o))),
            TitlePrefix: Starts(profile.Title, query.Latin) || names.Any(name => Starts(name, query.Typed)),
            SubtitleExact: subtitle is { IsExact: true },
            Subtitle: Score(subtitle),
            Term: TermHit.Of(signals.Usage.Terms, query.Latin.Units),
            ReadingOnly: profile.OwnSpelling is not null && typed.All(o => o is null));
    }

    private static AliasHit HitAlias(SearchText? alias, SearchText query)
    {
        if (alias is null) return AliasHit.None;
        if (alias.Units == query.Units) return AliasHit.Exact;
        return Starts(alias, query) ? AliasHit.Prefix : AliasHit.None;
    }

    private static List<SearchText> NamesAsTyped(SearchProfile profile, Signals signals, AliasHit alias)
    {
        var names = profile.Alternates.ToList();
        if (profile.OwnSpelling is { } ownSpelling) names.Add(ownSpelling);
        // An alias the query does not start still counts as one more name.
        if (alias == AliasHit.None && signals.Alias is { } extra) names.Add(extra);
        return names;
    }

    /// <summary>A miss sorts below every alignment.</summary>
    private static int Score(MatchOutcome? outcome) => outcome?.Score ?? int.MinValue;

    private static bool Starts(SearchText text, SearchText query) => text.Units.StartsWith(query.Units, StringComparison.Ordinal);
}
