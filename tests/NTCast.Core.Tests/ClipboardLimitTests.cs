using NTCast.Core.Clipboard;
using Xunit;

namespace NTCast.Core.Tests;

public class ClipboardLimitTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch.AddYears(56);

    private static Clip Text(string text, int minutesAgo, bool pinned = false) =>
        new(text, ClipKind.Text, text, text, Now.AddMinutes(-minutesAgo), Pinned: pinned);

    private static Clip Image(string id, int minutesAgo, long bytes, bool pinned = false) =>
        new(id, ClipKind.Image, "", id, Now.AddMinutes(-minutesAgo), Pinned: pinned, Bytes: bytes);

    private static IEnumerable<string> Ids(IEnumerable<Clip> clips) => clips.Select(c => c.Id);

    [Fact]
    public void ImagesOverTheByteLimitDropOldestFirstAndPinsAreNotCounted()
    {
        var history = new ClipboardHistory([Image("new", 1, 60), Image("pin", 2, 900, pinned: true), Image("mid", 3, 60), Image("old", 4, 10), Text("a", 5)])
        {
            MaximumImageBytes = 100,
        };

        Assert.Equal(["mid", "old"], Ids(history.Prune(Now)));
        Assert.Equal(["new", "pin", "a"], Ids(history.Clips));
    }

    [Fact]
    public void TextOverTheCharacterLimitDropsOldestFirst()
    {
        var history = new ClipboardHistory([Text("aaaa", 1), Text("bbbbbbbb", 2, pinned: true), Text("cccc", 3), Text("d", 4)])
        {
            MaximumTextCharacters = 6,
        };

        Assert.Equal(["cccc", "d"], Ids(history.Prune(Now)));
    }

    [Fact]
    public void ItemAndAgeLimitsCanBeChanged()
    {
        var history = new ClipboardHistory([Text("a", 1), Text("b", 2), Text("c", 90)]) { MaximumAge = TimeSpan.FromHours(1) };
        Assert.Equal(["c"], Ids(history.Prune(Now)));

        history.MaximumItems = 1;
        Assert.Equal(["b"], Ids(history.Prune(Now)));
    }

    [Fact]
    public void RemovingUnpinnedLeavesThePins()
    {
        var history = new ClipboardHistory([Text("a", 1), Text("b", 2, pinned: true)]);
        Assert.Equal(["a"], Ids(history.RemoveUnpinned()));
        Assert.Equal(["b"], Ids(history.Clips));
    }

    [Fact]
    public void ASavedHistoryWithoutSizesStillLoads()
    {
        const string old = """[{"Id":"1","Kind":1,"Text":"","Hash":"h","CopiedAt":"2026-01-01T00:00:00+00:00","Pinned":false,"Width":2,"Height":3}]""";
        var clip = Assert.Single(System.Text.Json.JsonSerializer.Deserialize<List<Clip>>(old)!);
        Assert.Equal(0, clip.Bytes);
    }
}
