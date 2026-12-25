namespace NTCast.Core.Clipboard;

/// <summary>Remembers which clipboard changes, by sequence number, NTCast caused itself.</summary>
public sealed class OwnChanges
{
    private const int Remembered = 64;
    private readonly Queue<uint> recent = new();

    public bool Contains(uint sequence) => recent.Contains(sequence);

    public void Add(uint sequence)
    {
        recent.Enqueue(sequence);
        if (recent.Count > Remembered) recent.Dequeue();
    }

    /// <summary>Every change after one number, up to and including another.</summary>
    public void AddBetween(uint after, uint upTo)
    {
        var count = Math.Min(unchecked(upTo - after), Remembered);
        for (var back = count; back > 0; back--) Add(unchecked(upTo - back + 1));
    }
}
