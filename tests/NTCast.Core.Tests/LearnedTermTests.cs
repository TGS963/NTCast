// Tinycast's own behaviour (AGPL-3.0): LauncherRankingStore.swift.
using NTCast.Core.Search;
using Xunit;

namespace NTCast.Core.Tests;

public class LearnedTermTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(2_000_000_000);

    [Theory]
    [InlineData(" wha \n", "wha")]
    [InlineData("WhA", "wha")]
    [InlineData("Café", "cafe")]
    [InlineData("ｃａｆｅ", "cafe")]
    [InlineData("微信", "wei xin")]
    public void ATermIsStoredAsItWillBeCompared(string query, string stored)
    {
        var ranking = new Ranking();
        ranking.Record("key", query, Now);

        Assert.Equal([stored], ranking.UsageOf("key", Now).Terms);
    }

    [Fact]
    public void OnlyTheThreeNewestTermsStay()
    {
        var ranking = new Ranking();
        foreach (var term in new[] { " Sa ", "sl", "slack", "sa", "s", "", new string('x', 65) }) ranking.Record("key", term, Now);

        Assert.Equal(["slack", "sa", "s"], ranking.UsageOf("key", Now).Terms);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(3, true)]
    [InlineData(30, false)] // Both have decayed to the floor by then.
    public void TheLaterAnchorWinsUntilBothFade(int days, bool laterWins)
    {
        var start = Now.AddDays(210);
        double Frecency(int anchorDays) => Ranking.UsageOf(new Visit(start.AddDays(anchorDays), start, []), start.AddDays(days)).Frecency;

        Assert.Equal(laterWins, Frecency(6) > Frecency(5));
    }
}
