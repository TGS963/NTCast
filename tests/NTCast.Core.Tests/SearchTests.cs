// Cases and expected values are Tinycast's own (AGPL-3.0): FuzzTests.swift. The rows for names in
// other scripts are in RomanizationTests.cs.
using NTCast.Core.Search;
using Xunit;

namespace NTCast.Core.Tests;

public class SearchTests
{
    [Theory]
    [InlineData("s", "Safari", 4)] [InlineData("s", "Clipboard History", 2)] [InlineData("sa", "Safari", 6)] [InlineData("sa", "Slack", 5)]
    [InlineData("vsc", "Visual Studio Code", 8)] [InlineData("gc", "Google Chrome", 6)] [InlineData("ss", "System Settings", 6)]
    [InlineData("settings", "System Settings", 17)] [InlineData("sett", "System Settings", 9)] [InlineData("chrome", "Google Chrome", 13)]
    [InlineData("chrome", "Chrome Remote Desktop", 14)] [InlineData("olu", "Set Volume", 6)] [InlineData("code", "Xcode", 8)]
    [InlineData("code", "Visual Studio Code", 9)] [InlineData("sfr", "Safari", 6)] [InlineData("notes", "Search Notes", 11)]
    [InlineData("google chrome", "Google-Chrome", 28)] [InlineData("vs code", "Visual Studio Code", 16)] [InlineData("p", "TablePlus", 3)]
    [InlineData("p", "1Password", 3)] [InlineData("e", "HTMLEditor", 3)] [InlineData("l", "HTMLEditor", 2)] [InlineData("s", "CaféStack", 2)]
    public void AlignmentScores(string query, string title, int expected) => Assert.Equal(expected, Match(query, title)?.Score);

    [Fact]
    public void ExactNamesMissingLettersAndSeparators()
    {
        Assert.True(Match("brew", "Brew")?.IsExact);
        Assert.Null(Match("xyz", "Safari"));
        Assert.Null(Match("safarix", "Safari"));
        Assert.Null(Match("", "Safari"));
        Assert.Equal(new MatchOutcome(14, 1), Match("vs-code", "vscode"));
        Assert.Equal(new MatchOutcome(8, 0), Match("a--", "a---"));
    }

    [Theory]
    [InlineData("olu", "Set Volume", SearchSensitivity.High, false)] [InlineData("olu", "Set Volume", SearchSensitivity.Medium, true)]
    [InlineData("code", "Xcode", SearchSensitivity.High, false)] [InlineData("code", "Xcode", SearchSensitivity.Medium, true)]
    [InlineData("vsc", "Visual Studio Code", SearchSensitivity.High, true)] [InlineData("password", "1Password", SearchSensitivity.High, true)]
    [InlineData("edit", "BBEdit", SearchSensitivity.High, true)] [InlineData("s", "Clipboard History", SearchSensitivity.Medium, false)]
    [InlineData("s", "Clipboard History", SearchSensitivity.Low, true)]
    public void Sensitivity(string query, string title, SearchSensitivity level, bool accepted) =>
        Assert.Equal(accepted, Match(query, title) is { } outcome && level.Accepts(outcome, query.Length));

    [Theory]
    [InlineData("Café Noir", "cafe noir")] [InlineData("ｃａｆｅ", "cafe")] [InlineData("\u200ESafari", "safari")]
    public void Folding(string name, string expected) => Assert.Equal(expected, new SearchText(name).Units);

    public static TheoryData<string, Entry[], string> Winners => new()
    {
        { "fig", [new("Fig"), new("Figma", Alias: "fig")], "Figma" },
        { "brew", [new("Brewer"), new("Search", Subtitle: "Brew")], "Search" },
        { "sp", [new("Spotify"), new("Arc", Alias: "spaces")], "Arc" },
        { "ma", [new("Search", Subtitle: "Maps"), new("Maps")], "Maps" },
        { "chat", [new("ChatGPT"), new("AI Chat", Boosts: ["ai", "chat"])], "AI Chat" },
        { "chat", [new("ChatGPT", Frecency: 300), new("AI Chat", Frecency: 101, Boosts: ["chat"])], "ChatGPT" },
        { "notes", [new("Search Notes", Frecency: 900, Terms: ["notes"]), new("Notes")], "Notes" },
        { "not", [new("Not"), new("Notes", Frecency: 200, Terms: ["not"])], "Notes" },
        { "sa", [new("Safari"), new("Slack", Frecency: 150, Terms: ["sa"])], "Slack" },
        { "s", [new("Slack", Frecency: 400), new("Safari", Frecency: 101, Terms: ["safari"])], "Safari" },
        { "cale", [new("Calendar"), new("Fantastical", Keywords: ["calendar"], Frecency: 150, Terms: ["cal"])], "Fantastical" },
        { "cale", [new("Calendar"), new("Fantastical", Keywords: ["calendar"], Frecency: 150, Terms: ["ca"])], "Calendar" },
        { "chrome", [new("Google Chrome", Frecency: 800), new("Chrome Remote Desktop")], "Chrome Remote Desktop" },
        { "s", [new("Safari"), new("Slack", Frecency: 200)], "Slack" },
        { "ap", [new("AirPort Utility"), new("App Store")], "App Store" },
        { "dev", [new("Desk View", Priority: 4), new("Device Hub", Priority: 1)], "Device Hub" },
        { "ap", [new("App Store"), new("AirPort Utility", Frecency: 200)], "AirPort Utility" },
        { "settings", [new("Tinycast Settings", Priority: 3), new("System Settings", Priority: 4)], "System Settings" },
    };

    [Theory]
    [MemberData(nameof(Winners))]
    public void TheRightEntryWins(string query, Entry[] entries, string expected) => Assert.Equal(expected, Ranked(query, entries)[0]);

    [Fact]
    public void KeywordsFindButDoNotRank()
    {
        Assert.Equal(["iCal Import", "Calendar"], Ranked("ical", [new("Calendar", Keywords: ["iCal"]), new("iCal Import")]));
        Assert.Equal(["Item 2", "Item 10"], Ranked("item", [new("Item 10"), new("Item 2")]));
        Assert.Empty(Ranked("term", [new("Ghostty", Alias: "myterm")]));
    }

    [Fact]
    public void BrowsingPrefersUsageThenAliasThenKindThenTitle() =>
        Assert.Equal(["Maps", "Arc", "Mail", "Zed"], LauncherOrder.ByUsage<Entry>(
            [new("Zed"), new("Arc", Alias: "a"), new("Maps", Frecency: 300), new("Mail", Priority: 4)], e => e.Signals).Select(e => e.Name));

    [Fact]
    public void AVisitTeachesTheQueryAndFades()
    {
        var now = DateTimeOffset.UnixEpoch.AddYears(60);
        var ranking = new Ranking();
        ranking.Record("slack", " SA ", now);
        Assert.Equal(["sa"], ranking.UsageOf("slack", now).Terms);
        Assert.Equal(101, ranking.UsageOf("slack", now).Frecency, 3);
        Assert.Equal(50.5, ranking.UsageOf("slack", now.AddDays(10)).Frecency, 3);
        Assert.Empty(ranking.UsageOf("slack", now.AddDays(18)).Terms);
        Assert.Equal(1, ranking.UsageOf("slack", now.AddDays(90)).Frecency);
    }

    private static MatchOutcome? Match(string query, string title) => LauncherMatch.Match(new SearchText(query), new SearchText(title));
    private static List<string> Ranked(string query, Entry[] entries) =>
        LauncherOrder.Ranked(entries, query, SearchSensitivity.High, 200, e => e.Profile, e => e.Signals).Select(e => e.Name).ToList();

    public sealed record Entry(string Name, string? Subtitle = null, string[]? Keywords = null, string? Alias = null, double Frecency = 1,
        string[]? Terms = null, int Priority = 3, string[]? Boosts = null)
    {
        public SearchProfile Profile => new(Name, Subtitle, null, Keywords);
        public Signals Signals => new(Name, new Usage(Frecency, Terms ?? []), Priority, Alias is null ? null : new SearchText(Alias), (Boosts ?? []).ToHashSet());
    }
}
