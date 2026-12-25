// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): EntryNaming.swift and LauncherOrder.swift.
namespace NTCast.Core.Search;

/// <summary>Everything an entry can be found by. Keywords only find it; they never rank it.</summary>
public sealed class SearchProfile
{
    /// <summary>In Latin letters when the name is in another script.</summary>
    public SearchText Title { get; }
    /// <summary>The name as written, only when <see cref="Title"/> is its Latin reading.</summary>
    public SearchText? OwnSpelling { get; }
    public SearchText? Subtitle { get; }
    public IReadOnlyList<SearchText> Alternates { get; }
    public IReadOnlyList<SearchText> Keywords { get; }

    public SearchProfile(string title, string? subtitle = null, IEnumerable<string>? alternates = null, IEnumerable<string>? keywords = null)
    {
        Title = SearchText.Romanized(title);
        var asWritten = new SearchText(title);
        OwnSpelling = asWritten.Units == Title.Units ? null : asWritten;

        var seen = new HashSet<string> { Title.Units, asWritten.Units };
        List<SearchText> Distinct(IEnumerable<string>? values, Func<string, SearchText> fold) =>
            (values ?? []).Select(fold).Where(v => !v.IsEmpty && seen.Add(v.Units)).ToList();

        // Alternate names are never transliterated: they are matched as typed.
        Alternates = Distinct(alternates, v => new SearchText(v));
        var found = Distinct(keywords, SearchText.Romanized);

        if (subtitle is not null && SearchText.Romanized(subtitle) is { IsEmpty: false } text && text.Units != Title.Units)
        {
            Subtitle = text;
            found.Add(Title.Joined(text));
            found.Add(text.Joined(Title));
        }

        Keywords = found;
    }
}

/// <summary>What ranks an entry, apart from its names.</summary>
public sealed record Signals(string Title, Usage Usage, int Priority = 0, SearchText? Alias = null, IReadOnlySet<string>? Boosts = null);
