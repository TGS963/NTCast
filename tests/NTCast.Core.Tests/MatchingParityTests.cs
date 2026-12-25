// Tinycast's own rows (AGPL-3.0): FuzzTests.swift.
using NTCast.Core.Search;
using Xunit;

namespace NTCast.Core.Tests;

public class MatchingParityTests
{
    [Fact]
    public void ScoresAWordStartedLater() => Assert.Equal(17, Match("settings", "Tinycast Settings")?.Score);

    [Theory]
    [InlineData("chrome", "Google Chrome", SearchSensitivity.High)]
    [InlineData("stack", "OrbStack", SearchSensitivity.High)]
    [InlineData("pec", "Accessibility Inspector", SearchSensitivity.Medium)]
    [InlineData("sfr", "Safari", SearchSensitivity.Low)]
    public void Accepts(string query, string title, SearchSensitivity level) =>
        Assert.True(Match(query, title) is { } outcome && level.Accepts(outcome, query.Length));

    [Fact]
    public void JoinedTextKeepsItsWordStarts() =>
        Assert.Equal([10], new SearchText("Search").Joined(new SearchText("OrbStack")).Humps);

    [Fact]
    public void ADistinctSubtitleIsSearchableInBothOrders()
    {
        var keywords = new SearchProfile("Search", "Brew").Keywords.Select(k => k.Units);

        Assert.Equal(["search brew", "brew search"], keywords);
        Assert.Null(new SearchProfile("Zed", "zed").Subtitle);
    }

    [Theory]
    [InlineData("Safari")]
    [InlineData("System Settings")]
    [InlineData("Visual Studio Code")]
    [InlineData("Google Chrome")]
    [InlineData("Clipboard History")]
    [InlineData("Search Emoji & Symbols")]
    [InlineData("Tinycast Settings")]
    [InlineData("Activity Monitor")]
    [InlineData("Wi-Fi")]
    [InlineData("Date & Time")]
    [InlineData("Move to Next Display")]
    [InlineData("1Password 7")]
    [InlineData("Set Volume to 25%")]
    [InlineData("微信")]
    [InlineData("Телеграм")]
    public void TypingMoreOnlyNarrowsAndScoresStayBounded(string title)
    {
        var initials = string.Concat(title.Split(' ').Select(word => word[0]));
        string[] queries = [title.ToLowerInvariant(), initials.ToLowerInvariant(), "qz", "saf", "vs-code"];

        foreach (var query in queries) CheckEveryPrefix(query, title);
    }

    private static void CheckEveryPrefix(string query, string title)
    {
        var target = SearchText.Romanized(title);
        var missed = false;

        for (var length = 1; length <= query.Length; length++)
        {
            var prefix = query[..length];
            var typed = SearchText.Romanized(prefix);
            var outcome = LauncherMatch.Match(typed, target);

            if (prefix == title.ToLowerInvariant()) Assert.True(outcome?.IsExact);
            if (missed) Assert.Null(outcome);
            if (outcome is { IsExact: false } hit) Assert.InRange(hit.Score, 1, 4 + 3 * (typed.Units.Length - 1));
            missed = outcome is null;
        }
    }

    private static MatchOutcome? Match(string query, string title) => LauncherMatch.Match(new SearchText(query), new SearchText(title));
}
