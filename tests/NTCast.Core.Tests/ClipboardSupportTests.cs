using NTCast.Core.Clipboard;
using Xunit;

namespace NTCast.Core.Tests;

public class ClipboardSupportTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private static Clip Image(string id) => new(id, ClipKind.Image, "", id, DateTimeOffset.UnixEpoch);

    [Fact]
    public void SavesWaitingBehindAnotherAreSkippedButTheNewestIsWritten()
    {
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var log = new List<string>();
        var saver = new HistorySaver(
            clips => { started.Set(); release.Wait(); log.Add("save " + clips[0].Id); },
            clip => log.Add("delete " + clip.Id),
            _ => { });

        saver.Queue([Image("1")], []);
        Assert.True(started.Wait(Wait));
        saver.Queue([Image("2")], [Image("x")]);
        saver.Queue([Image("3")], [Image("y")]);
        release.Set();

        Assert.True(saver.Flush(Wait));
        Assert.Equal(["save 1", "save 3", "delete x", "delete y"], log);
    }

    [Fact]
    public void FilesStayWhenTheSaveFailsAndGoAfterTheNextOne()
    {
        var fails = true;
        var deleted = new List<string>();
        var errors = 0;
        var saver = new HistorySaver(_ => { if (fails) throw new IOException(); }, c => deleted.Add(c.Id), _ => errors++);

        saver.Queue([], [Image("x")]);
        saver.Flush(Wait);
        Assert.Empty(deleted);

        fails = false;
        saver.Queue([], []);
        saver.Flush(Wait);
        Assert.Equal(["x"], deleted);
        Assert.Equal(1, errors);
    }

    [Fact]
    public void OneFailedDeleteDoesNotStopTheOthers()
    {
        var deleted = new List<string>();
        var saver = new HistorySaver(_ => { }, c => { if (c.Id == "x") throw new IOException(); deleted.Add(c.Id); }, _ => { });
        saver.Queue([], [Image("x"), Image("y")]);
        saver.Flush(Wait);
        Assert.Equal(["y"], deleted);
    }

    [Fact]
    public void OnlyImageFilesNoClipRefersToAreRemoved()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            foreach (var name in new[] { "kept.dat", "orphan.dat", "half.dat.new" }) File.WriteAllText(Path.Combine(folder, name), "12345");
            var images = new ImageFolder(folder);
            images.DeleteUnused([Image("kept")], e => Assert.Fail(e.Message));

            Assert.Equal(["kept.dat"], Directory.GetFiles(folder).Select(Path.GetFileName));
            Assert.Equal(5, images.SizeOf("kept"));
            Assert.Equal(0, images.SizeOf("orphan"));
            images.Delete("kept");
            Assert.False(images.Has("kept"));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Theory]
    [InlineData(13u, false, true)]
    [InlineData(15u, false, true)]
    [InlineData(8u, false, true)]
    [InlineData(2u, true, false)]
    [InlineData(0x200u, true, false)]
    [InlineData(0x2FFu, true, false)]
    [InlineData(0xC001u, false, false)]
    public void SnapshotKnowsWhatToSkipAndWhatMatters(uint format, bool skipped, bool matters)
    {
        Assert.Equal(skipped, SnapshotFormats.IsSkipped(format));
        Assert.Equal(matters, SnapshotFormats.Matters(format));
    }

    [Fact]
    public void OnlyTheExactChangesAreOwn()
    {
        var own = new OwnChanges();
        own.AddBetween(10, 12);
        Assert.Equal([false, true, true, false], new uint[] { 10, 11, 12, 13 }.Select(own.Contains));
    }

    [Fact]
    public async Task RetryStopsOnSuccessOrWhenTimeIsUp()
    {
        var attempts = 0;
        Assert.True(await Retry.Until(() => ++attempts == 3, Wait, TimeSpan.Zero));
        Assert.Equal(3, attempts);
        Assert.False(await Retry.Until(() => false, TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(5)));
    }

    [Theory]
    [InlineData("one line", false)]
    [InlineData("a\nb", true)]
    [InlineData("a\r", true)]
    [InlineData("a\u2028b", true)]
    public void LineBreaksOfEveryKindAreFound(string text, bool found) => Assert.Equal(found, LineBreaks.In(text));
}
