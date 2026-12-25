// Tinycast's own rows (AGPL-3.0): FuzzTests.swift.
using NTCast.Core.Search;
using Xunit;

namespace NTCast.Core.Tests;

public class OrderingParityTests
{
    [Fact]
    public void AlternateNamesRankAboveKeywords() => Assert.Equal(["系统设置", "Utility"],
        LauncherEntry.Rank("sys", [new("Utility", Keywords: ["sysadmin"]), new("系统设置", ["System Settings"])]));

    [Fact]
    public void AnAlternateNameRanksLikeATitle() =>
        Assert.Equal("Email Footer", LauncherEntry.Rank("sig", [new("Signal"), new("Email Footer", ["sig"])])[0]);

    [Fact]
    public void ALaterAliasWordHelpsOnlyWhenItScoresWell()
    {
        var appearance = new LauncherEntry("Toggle System Appearance", Alias: "toggle light / dark");

        Assert.Equal(["Darkroom", "Toggle System Appearance"], LauncherEntry.Rank("dark", [appearance, new("Darkroom")]));
    }

    [Theory]
    [InlineData(" \t\u00A0\u3000")]
    [InlineData("\u0301")] // A lone accent mark.
    public void AQueryWithNothingToTypeFindsNothing(string query) =>
        Assert.Empty(LauncherEntry.Rank(query, LauncherEntry.Index()));

    [Theory]
    [InlineData("sa", "Slack", "sa", 0, "Slack")]
    [InlineData("s", "Slack", "sa", 0, "Slack")]
    [InlineData("sa", "Slack", "sa", 18, "Safari")]
    [InlineData("ss", "System Settings", "ss", 0, "System Settings")]
    [InlineData("c", "Contacts", "", 0, "Contacts")]
    public void ARecentPickLearnsTheQueryAndItsPrefixes(string query, string picked, string typed, int daysAgo, string expected)
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(2_000_000_000);
        var then = now.AddDays(-daysAgo);
        var visit = new Visit(Ranking.AnchorFor(1, then), then, typed.Length == 0 ? [] : [typed]);
        var usage = Ranking.UsageOf(visit, now);

        var entries = LauncherEntry.Index()
            .Select(e => e.Name == picked ? e with { Frecency = usage.Frecency, Terms = [.. usage.Terms] } : e);

        Assert.Equal(expected, LauncherEntry.Rank(query, entries)[0]);
    }
}
