// Tinycast's own rows (AGPL-3.0): FuzzTests.swift.
using Xunit;

namespace NTCast.Core.Tests;

public class LauncherIndexTests
{
    [Theory]
    [InlineData("settings", "System Settings")]
    [InlineData("sett", "System Settings")]
    [InlineData("preferences", "System Settings")]
    [InlineData("ical", "Calendar")]
    [InlineData("address book", "Contacts")]
    [InlineData("work chat", "Slack")]
    [InlineData("vsc", "Visual Studio Code")]
    [InlineData("code", "Visual Studio Code")]
    [InlineData("gc", "Google Chrome")]
    [InlineData("calcu", "Calculator")]
    [InlineData("ai", "AI Chat")]
    [InlineData("notes", "Notes")]
    [InlineData("cafe", "Café Noir")]
    [InlineData("ｃａｆｅ", "Café Noir")]
    [InlineData("cafe\u0301", "Café Noir")]
    [InlineData("微信", "微信")]
    [InlineData("weixin", "微信")]
    [InlineData("wx", "微信")]
    [InlineData("wyyyl", "网易云音乐")]
    [InlineData("telegram", "Телеграм")]
    [InlineData("sig", "Signature Block")]
    [InlineData("brew", "Search")]
    [InlineData("window", "Switch Windows")]
    public void TheFirstResultIsTheOneMeant(string query, string expected) =>
        Assert.Equal(expected, LauncherEntry.Rank(query, LauncherEntry.Index())[0]);

    [Theory]
    [InlineData("ll", "Safari")] // Alternate names are not transliterated.
    [InlineData("olu", "Set Volume")]
    public void WeakMatchesStayOut(string query, string name) =>
        Assert.DoesNotContain(name, LauncherEntry.Rank(query, LauncherEntry.Index()));
}
