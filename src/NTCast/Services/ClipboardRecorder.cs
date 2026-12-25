using System.Security.Cryptography;
using System.Text;
using NTCast.Core.Clipboard;

namespace NTCast.Services;

/// <summary>Keeps the clipboard history, encrypted on disk. Skips anything its source marked private.</summary>
internal sealed class ClipboardRecorder
{
    private const string FileName = "clipboard.dat", ImagesFolder = "clips";
    private static readonly ImageFolder Images = new(Storage.PathOf(ImagesFolder));
    private readonly HistorySaver saver = new(
        clips => Storage.Save(FileName, clips, encrypted: true),
        clip => Images.Delete(clip.Id),
        Log.Write);
    private uint lastSequence = Native.GetClipboardSequenceNumber();

    public ClipboardHistory History { get; }
    public bool IsEnabled { get; set; } = true;
    public event Action? Changed;

    /// <param name="setLimits">Runs before anything old is dropped.</param>
    public ClipboardRecorder(Action<ClipboardHistory>? setLimits = null)
    {
        var stored = Storage.Load<List<Clip>>(FileName, encrypted: true);
        History = new(stored?.Select(WithSize));
        setLimits?.Invoke(History);
        var expired = History.Prune(DateTimeOffset.Now);

        // Without a readable index there is no telling which images are still wanted.
        // Expired images stay until the save below no longer lists them.
        if (stored is not null) Images.DeleteUnused(History.Clips.Concat(expired), Log.Write);
        if (expired.Count > 0) Save(expired);
    }

    /// <summary>Histories saved by earlier versions have no image sizes.</summary>
    private static Clip WithSize(Clip clip) =>
        clip is { Kind: ClipKind.Image, Bytes: 0 } ? clip with { Bytes = Images.SizeOf(clip.Id) } : clip;

    private static string ImagePath(string id) => Path.Combine(ImagesFolder, ImageFolder.FileName(id));

    public static byte[]? ReadImage(Clip clip)
    {
        try { return Storage.ReadProtected(ImagePath(clip.Id)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or CryptographicException) { Log.Write(e); return null; }
    }

    // Recording

    public async void OnClipboardChanged()
    {
        try { await Record(); }
        catch (Exception e) { Log.Write(e); }
    }

    private async Task Record()
    {
        var sequence = Native.GetClipboardSequenceNumber();
        if (!IsEnabled || sequence == lastSequence || SystemClipboard.IsOwnChange) return;
        lastSequence = sequence;

        // Opening the clipboard at once can make the copy fail for the program still writing it.
        await Task.Delay(100);
        await ClipboardLoan.WhenReturned();
        // Asked again: a borrow that has just ended may have claimed this change.
        if (RecordAgainIfChanged(sequence) || SystemClipboard.IsOwnChange || SystemClipboard.IsPrivate) return;

        var source = Native.ProcessName(Native.GetClipboardOwner()) ?? Native.ProcessName(Native.GetForegroundWindow());
        if (SystemClipboard.ReadFiles() is { Length: > 0 } files) AddText(sequence, ClipKind.Files, string.Join('\n', files), source);
        else if (SystemClipboard.ReadText() is { } text) AddText(sequence, ClipKind.Text, text, source);
        else await AddImage(sequence, source);
    }

    /// <summary>What was read may belong to a newer copy, which might be private, so it starts over.</summary>
    private bool RecordAgainIfChanged(uint sequence)
    {
        if (sequence == Native.GetClipboardSequenceNumber()) return false;
        OnClipboardChanged();
        return true;
    }

    private void AddText(uint sequence, ClipKind kind, string text, string? source)
    {
        if (RecordAgainIfChanged(sequence)) return;
        if (string.IsNullOrWhiteSpace(text) || text.Length > ClipboardHistory.MaximumTextLength) return;
        Commit(new Clip(NewId(), kind, text, Hash(Encoding.UTF8.GetBytes(text)), DateTimeOffset.Now, source));
    }

    private async Task AddImage(uint sequence, string? source)
    {
        if (await ClipboardImage.ReadPng() is not { } image || RecordAgainIfChanged(sequence)) return;

        var hash = Hash(image.Png);
        var id = History.Clips.FirstOrDefault(c => c.Kind == ClipKind.Image && c.Hash == hash)?.Id ?? NewId();
        // Also restores a stored picture that has gone missing.
        if (!Images.Has(id)) await Task.Run(() => Storage.WriteProtected(ImagePath(id), image.Png));

        Commit(new Clip(id, ClipKind.Image, "", hash, DateTimeOffset.Now, source, Width: image.Width, Height: image.Height, Bytes: Images.SizeOf(id)));
    }

    private static string NewId() => Guid.NewGuid().ToString("N");

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    // Changes to the history

    private void Commit(Clip clip) => Save(History.Add(clip));

    public void TogglePin(Clip clip)
    {
        History.TogglePin(clip.Id);
        Save([]);
    }

    /// <summary>Moves a clip that was used again to the top.</summary>
    public void Reuse(Clip clip) => Commit(clip with { CopiedAt = DateTimeOffset.Now });

    public void Remove(Clip clip)
    {
        History.Remove(clip.Id);
        Save([clip]);
    }

    /// <summary>Removes every clip that is not pinned.</summary>
    public void Clear() => Save(History.RemoveUnpinned());

    /// <summary>Drops what has grown too old since the last copy.</summary>
    public void Prune()
    {
        var dropped = History.Prune(DateTimeOffset.Now);
        if (dropped.Count > 0) Save(dropped);
    }

    private void Save(IEnumerable<Clip> dropped)
    {
        saver.Queue(History.Clips.ToList(), dropped.Where(c => c.Kind == ClipKind.Image));
        Changed?.Invoke();
    }

    public void Flush() => saver.Flush(TimeSpan.FromSeconds(3));

    /// <returns>False when the clip can no longer be read or the clipboard is busy.</returns>
    public static async Task<bool> CopyBack(Clip clip)
    {
        if (clip.Kind == ClipKind.Text) return SystemClipboard.WriteText(clip.Text);
        if (clip.Kind == ClipKind.Files) return SystemClipboard.WriteFiles(clip.Text.Split('\n'));
        return ReadImage(clip) is { } png && SystemClipboard.WriteImage(png, await ClipboardImage.ToDib(png));
    }
}
