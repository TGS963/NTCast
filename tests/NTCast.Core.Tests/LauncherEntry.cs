// A test entry, and Tinycast's own launcher index (AGPL-3.0): FuzzTests.swift.
using NTCast.Core.Search;

namespace NTCast.Core.Tests;

internal sealed record LauncherEntry(string Name, string[]? Alternates = null, string? Subtitle = null, string[]? Keywords = null,
    string? Alias = null, double Frecency = 1, string[]? Terms = null, int Priority = 3, string[]? Boosts = null)
{
    private SearchProfile Profile => new(Name, Subtitle, Alternates, Keywords);

    private Signals Signals => new(Name, new Usage(Frecency, Terms ?? []), Priority,
        Alias is null ? null : new SearchText(Alias), (Boosts ?? []).ToHashSet());

    public static List<string> Rank(string query, IEnumerable<LauncherEntry> entries) => LauncherOrder
        .Ranked(entries, query, SearchSensitivity.High, 200, e => e.Profile, e => e.Signals)
        .Select(e => e.Name).ToList();

    public static List<LauncherEntry> Index() =>
    [
        .. new[] { "Screen Sharing", "Calculator", "Xcode", "Google Chrome", "AirPort Utility", "Notes", "微信",
            "网易云音乐", "Телеграм", "Café Noir" }.Select(name => new LauncherEntry(name, Priority: 4)),
        new("Safari", ["浏览器"], Priority: 4),
        new("Slack", ["Work Chat"], Priority: 4),
        new("System Settings", ["System Preferences", "Preferences", "Settings"], Priority: 4),
        new("Calendar", ["iCal"], Priority: 4),
        new("Contacts", ["Address Book"], Priority: 4),
        new("Visual Studio Code", Keywords: ["Code"], Priority: 4),
        new("Game Center", Priority: 1), new("Sound", Priority: 1),
        new("Tinycast Settings"), new("Calculator History"),
        new("AI Chat", Boosts: ["ai", "chat"]),
        new("Search Files"), new("Switch Windows"), new("Search Notes"), new("Show Notes"), new("Set Volume"),
        new("Search", Subtitle: "Brew"), new("Upgrade", Subtitle: "Brew"),
        new("Signature Block", ["sig"]),
    ];
}
