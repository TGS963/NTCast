using NTCast.Core.Clipboard;
using Xunit;

namespace NTCast.Core.Tests;

public class ClipboardTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch.AddYears(56);
    private static Clip Text(string text, int minutesAgo = 0, bool pinned = false) =>
        new(Guid.NewGuid().ToString(), ClipKind.Text, text, text, Now.AddMinutes(-minutesAgo), "notepad", pinned);

    [Fact]
    public void CopyingAgainMovesUpAndKeepsThePin()
    {
        var history = new ClipboardHistory([Text("a", 2, pinned: true), Text("b", 1)]);
        history.Add(Text("a"));
        Assert.Equal(["a", "b"], history.Clips.Select(c => c.Text));
        Assert.True(history.Clips[0].Pinned);
    }

    [Fact]
    public void OldAndExcessClipsGoButPinsStay()
    {
        var month = 60 * 24 * 31;
        var history = new ClipboardHistory([Text("old", month), Text("kept", month, pinned: true)]);
        Assert.Equal("old", Assert.Single(history.Prune(Now)).Text);
        for (var i = 0; i < ClipboardHistory.Capacity + 5; i++) history.Add(Text($"clip {i}"));
        Assert.Equal(ClipboardHistory.Capacity + 1, history.Clips.Count);
        Assert.Contains(history.Clips, c => c.Text == "kept");
    }

    [Fact]
    public void SearchNeedsEveryWordAndPutsPinsFirst()
    {
        var history = new ClipboardHistory([Text("red apple"), Text("green apple", 1, pinned: true), Text("red car", 2)]);
        Assert.Equal(["green apple", "red apple"], history.Search("APPLE").Select(c => c.Text));
        Assert.Equal("red car", Assert.Single(history.Search("car red")).Text);
        Assert.Equal(3, history.Search("notepad").Count);
    }
}
