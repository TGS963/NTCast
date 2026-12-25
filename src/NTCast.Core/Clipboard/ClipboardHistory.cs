namespace NTCast.Core.Clipboard;

/// <summary>Newest first, with pinned clips kept forever. Pure: storage and encryption live in the app.</summary>
public sealed class ClipboardHistory
{
    public const int Capacity = 500;
    public const int MaximumTextLength = 1_000_000;

    // The limits count unpinned clips only. A change takes effect at the next Add or Prune.
    public int MaximumItems { get; set; } = Capacity;
    public TimeSpan MaximumAge { get; set; } = TimeSpan.FromDays(30);
    public long MaximumImageBytes { get; set; } = 500L << 20;
    public long MaximumTextCharacters { get; set; } = 20_000_000;

    private readonly List<Clip> clips;
    public IReadOnlyList<Clip> Clips => clips;

    public ClipboardHistory(IEnumerable<Clip>? stored = null) => clips = [.. (stored ?? []).OrderByDescending(c => c.CopiedAt)];

    /// <returns>The clips dropped to make room.</returns>
    public IReadOnlyList<Clip> Add(Clip clip)
    {
        var existing = clips.Find(c => c.Hash == clip.Hash && c.Kind == clip.Kind);
        if (existing is not null)
        {
            clips.Remove(existing);
            clip = existing with { CopiedAt = clip.CopiedAt, SourceApp = clip.SourceApp ?? existing.SourceApp };
        }
        clips.Insert(0, clip);
        return Prune(clip.CopiedAt);
    }

    /// <summary>Drops what is too old, then the oldest of whatever is over a limit.</summary>
    /// <returns>The clips dropped.</returns>
    public IReadOnlyList<Clip> Prune(DateTimeOffset now)
    {
        var items = 0;
        long imageBytes = 0, textCharacters = 0;
        var dropped = new List<Clip>();

        // Newest first, so each running total covers this clip and everything newer.
        foreach (var clip in clips.Where(c => !c.Pinned))
        {
            items++;
            imageBytes += clip.Bytes;
            textCharacters += clip.Text.Length;

            var isTooOld = now - clip.CopiedAt > MaximumAge;
            var isOverImages = clip.Bytes > 0 && imageBytes > MaximumImageBytes;
            var isOverText = clip.Text.Length > 0 && textCharacters > MaximumTextCharacters;
            if (isTooOld || items > MaximumItems || isOverImages || isOverText) dropped.Add(clip);
        }

        foreach (var clip in dropped) clips.Remove(clip);
        return dropped;
    }

    public void TogglePin(string id)
    {
        var index = clips.FindIndex(c => c.Id == id);
        if (index >= 0) clips[index] = clips[index] with { Pinned = !clips[index].Pinned };
    }

    public void Remove(string id) => clips.RemoveAll(c => c.Id == id);

    /// <returns>The clips removed: every one that is not pinned.</returns>
    public IReadOnlyList<Clip> RemoveUnpinned()
    {
        var removed = clips.Where(c => !c.Pinned).ToList();
        clips.RemoveAll(c => !c.Pinned);
        return removed;
    }

    /// <summary>Pinned first. Every word of the query must appear.</summary>
    public IReadOnlyList<Clip> Search(string query)
    {
        var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return clips.Where(c => words.All(w => c.Title.Contains(w, StringComparison.OrdinalIgnoreCase)
                || c.Text.Contains(w, StringComparison.OrdinalIgnoreCase)
                || (c.SourceApp?.Contains(w, StringComparison.OrdinalIgnoreCase) ?? false)))
            .OrderByDescending(c => c.Pinned).ToList();
    }
}
