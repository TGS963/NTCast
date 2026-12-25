using NTCast.Core.Search;
using Xunit;

namespace NTCast.Core.Tests;

public class FoldingTests
{
    [Theory]
    [InlineData("Straße", "strasse")]
    [InlineData("STRAẞE", "strasse")]
    [InlineData("ΟΔΟΣ", "οδοσ")]
    [InlineData("Οδός", "οδοσ")]
    [InlineData("I", "i")]
    public void SpellingsThatAreTypedAlikeFoldAlike(string name, string expected) =>
        Assert.Equal(expected, SearchText.Fold(name));

    // Built from numbers: broken UTF-16 does not survive a test runner's data serialization.
    [Theory]
    [InlineData(0xD83D)]
    [InlineData(0xDC00)]
    [InlineData(0xFFFE)]
    [InlineData(0xFFFF)]
    [InlineData(0xFDD0)]
    public void BrokenTextNeverThrows(int broken)
    {
        var name = "App " + (char)broken;
        var ranking = new Ranking();

        Assert.Equal("app \uFFFD", SearchText.Fold(name));
        ranking.Record("key", name, DateTimeOffset.UnixEpoch);
        Assert.Empty(Rank(((char)broken).ToString(), "Safari"));
        Assert.Equal([name], Rank("app", name));
    }

    [Fact]
    public void WholeEmojiSurviveFolding() => Assert.Equal(["🙂 App"], Rank("🙂", "🙂 App"));

    private static List<string> Rank(string query, string name) => LauncherOrder.Ranked(
        [name], query, SearchSensitivity.High, 10, n => new SearchProfile(n), n => new Signals(n, Usage.Unused));
}
