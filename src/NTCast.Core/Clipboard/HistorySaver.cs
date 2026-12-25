namespace NTCast.Core.Clipboard;

/// <summary>Writes the history in the background: the index first, then the files of removed clips.</summary>
public sealed class HistorySaver(Action<IReadOnlyList<Clip>> save, Action<Clip> delete, Action<Exception> report)
{
    private readonly Lock gate = new();
    private readonly List<Clip> removed = [];
    private IReadOnlyList<Clip>? waiting;
    private Task writing = Task.CompletedTask;

    /// <summary>Replaces any save that has not started yet, so only the newest index is written.</summary>
    public void Queue(IReadOnlyList<Clip> clips, IEnumerable<Clip> dropped)
    {
        lock (gate)
        {
            var isQueued = waiting is not null;
            waiting = clips;
            removed.AddRange(dropped);
            if (!isQueued) writing = writing.ContinueWith(_ => Write(), TaskScheduler.Default);
        }
    }

    /// <returns>False when the newest index was not written in time.</returns>
    public bool Flush(TimeSpan timeout)
    {
        Task newest;
        lock (gate) newest = writing;
        return newest.Wait(timeout);
    }

    private void Write()
    {
        IReadOnlyList<Clip> clips;
        List<Clip> dropped;
        lock (gate)
        {
            (clips, waiting) = (waiting!, null);
            dropped = [.. removed];
            removed.Clear();
        }

        try { save(clips); }
        catch (Exception e)
        {
            // The old index still lists these, so their files stay until a save succeeds.
            lock (gate) removed.AddRange(dropped);
            report(e);
            return;
        }

        foreach (var clip in dropped)
        {
            try { delete(clip); }
            catch (Exception e) { report(e); }
        }
    }
}
