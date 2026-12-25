// Most rows are Tinycast's own (AGPL-3.0): FuzzTests.swift. These need the icu.dll that ships in Windows.
using NTCast.Core.Search;
using Xunit;

namespace NTCast.Core.Tests;

public class RomanizationTests
{
    [Theory]
    [InlineData("微信", "wei xin")]
    [InlineData("网易云音乐", "wang yi yun yin le")]
    [InlineData("Safari浏览器", "safari liu lan qi")]
    [InlineData("Телеграм", "telegram")]
    [InlineData("Яндекс", "yandeks")]
    [InlineData("メモ帳", "memo")]
    [InlineData("Café Noir", "cafe noir")]
    [InlineData("ｃａｆｅ", "cafe")]
    [InlineData("Visual Studio Code", "visual studio code")]
    [InlineData("\u200ESafari", "safari")]
    public void NamesAreReadAsTheyAreTyped(string name, string expected) =>
        Assert.Equal(expected, SearchText.Romanized(name).Units);

    [Theory]
    [InlineData("Safari")]
    [InlineData("Café Noir")]
    [InlineData("Tiếng Việt")]
    [InlineData("Straße ™ ʻ")]
    [InlineData("ｃａｆｅ・1")]
    [InlineData("🙂 App")]
    public void LatinNamesAreNeverTransliterated(string name)
    {
        Assert.Null(ScriptRomanization.Latin(name));
        Assert.Null(new SearchProfile(name).OwnSpelling);
    }

    [Theory]
    [InlineData("wx", "微信")]
    [InlineData("weixin", "微信")]
    public void RomanizedTitlesPassHighSensitivity(string query, string name) =>
        Assert.Equal([name], LauncherEntry.Rank(query, [new(name)]));

    // Kanji are dropped from a Japanese reading, so only the name's own spelling can find them.
    [Fact]
    public void ANameIsFoundByItsOwnSpelling() =>
        Assert.Equal(["東京タワー"], LauncherEntry.Rank("東京", [new("東京タワー"), new("Tower")]));

    [Fact]
    public void ANamesOwnSpellingOutranksItsReading()
    {
        Assert.Equal(["Memo", "メモ帳"], LauncherEntry.Rank("memo", [new("メモ帳"), new("Memo")]));
        Assert.Equal(["微信", "威信"], LauncherEntry.Rank("微信", [new("威信"), new("微信")]));
    }

    [Fact]
    public void UsageStillOutranksOwnSpelling() =>
        Assert.Equal(["メモ帳", "Memo"], LauncherEntry.Rank("memo", [new("Memo"), new("メモ帳", Frecency: 200)]));

    [Fact]
    public void AVisitLearnsTheLatinReading()
    {
        var ranking = new Ranking();
        ranking.Record("wechat", "微信", DateTimeOffset.UnixEpoch);

        Assert.Equal(["wei xin"], ranking.UsageOf("wechat", DateTimeOffset.UnixEpoch).Terms);
    }

    [Theory]
    [InlineData("no-such-library.dll")]
    [InlineData("kernel32.dll")] // Loads, but has no ICU exports.
    public void AMissingLibraryOrExportMeansNoReading(string library) =>
        Assert.Null(new Transliterator(library).ToLatin("微信"));

    [Fact]
    public void ManyThreadsMayTransliterateAtOnce()
    {
        var transliterator = new Transliterator("icu.dll");
        var readings = new string?[200];

        Parallel.For(0, readings.Length, i => readings[i] = transliterator.ToLatin("Τηλέγραμμα"));

        Assert.All(readings, reading => Assert.Equal("Telegramma", reading));
    }
}
