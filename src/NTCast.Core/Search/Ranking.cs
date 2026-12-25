// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): LauncherRankingStore.swift.
namespace NTCast.Core.Search;

/// <param name="Anchor">When the decayed score falls back to 1.</param>
/// <param name="Terms">Distinct and folded, most recent last.</param>
public sealed record Visit(DateTimeOffset Anchor, DateTimeOffset OpenedAt, IReadOnlyList<string> Terms);

public sealed record Usage(double Frecency, IReadOnlyList<string> Terms)
{
    public static readonly Usage Unused = new(1, []);
}

/// <summary>Learns what is opened, and by which query. Each visit adds 100 to a score that halves every ten days.</summary>
public sealed class Ranking(IDictionary<string, Visit>? stored = null)
{
    private const double VisitWeight = 100, ExponentCeiling = 709.78;
    private const int TermLimit = 3, QueryLimit = 64;
    private static readonly double Decay = Math.Log(2) / TimeSpan.FromDays(10).TotalSeconds;
    private static readonly TimeSpan TermWindow = TimeSpan.FromHours(408);

    private readonly Dictionary<string, Visit> visits = stored is null ? [] : new(stored);
    public IReadOnlyDictionary<string, Visit> Visits => visits;

    public void Record(string key, string? query, DateTimeOffset now)
    {
        var previous = visits.GetValueOrDefault(key);
        var score = previous is null ? 1 : Frecency(previous.Anchor, now);
        var terms = previous?.Terms.ToList() ?? [];
        // Stored in the form the ranking compares it in.
        var term = SearchText.Romanized(query?.Trim() ?? "").Units;
        if (term.Length is > 0 and <= QueryLimit)
        {
            terms.Remove(term);
            terms.Add(term);
        }
        visits[key] = new Visit(AnchorFor(score, now), now, terms.TakeLast(TermLimit).ToList());
        foreach (var expired in visits.Where(v => v.Value.Anchor <= now).Select(v => v.Key).ToList()) visits.Remove(expired);
    }

    public Usage UsageOf(string key, DateTimeOffset now) => UsageOf(visits.GetValueOrDefault(key), now);

    public static Usage UsageOf(Visit? visit, DateTimeOffset now)
    {
        if (visit is null) return Usage.Unused;
        var frecency = Frecency(visit.Anchor, now);
        return new Usage(frecency, frecency > 1 && now - visit.OpenedAt < TermWindow ? visit.Terms : []);
    }

    public static double Frecency(DateTimeOffset anchor, DateTimeOffset now) =>
        Math.Max(1, Math.Exp(Math.Min(Decay * (anchor - now).TotalSeconds, ExponentCeiling)));

    public static DateTimeOffset AnchorFor(double score, DateTimeOffset now) =>
        now.AddSeconds(Math.Log(score + VisitWeight) / Decay);
}
