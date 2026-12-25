namespace NTCast.Services;

/// <summary>The open windows, read in the background so that typing never waits for them.</summary>
internal sealed class WindowIndex
{
    private readonly WindowReader reader = new();
    private int reading;

    public IReadOnlyList<OpenWindow> Open { get; private set; } = [];
    public event Action? Changed;

    public void Refresh()
    {
        if (Interlocked.Exchange(ref reading, 1) == 1) return;
        Task.Run(Read);
    }

    private void Read()
    {
        try
        {
            var found = reader.Read();
            var isSame = found.Select(w => (w.Handle, w.Title)).SequenceEqual(Open.Select(w => (w.Handle, w.Title)));
            if (isSame) return;

            Open = found;
            Changed?.Invoke();
        }
        catch (Exception e) { Log.Write(e); }
        finally { reading = 0; }
    }
}
