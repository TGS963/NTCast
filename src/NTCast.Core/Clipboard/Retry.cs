namespace NTCast.Core.Clipboard;

/// <summary>Tries again until it works or time is up, without blocking the caller's thread.</summary>
public static class Retry
{
    public static async Task<bool> Until(Func<bool> attempt, TimeSpan limit, TimeSpan pause)
    {
        var started = Environment.TickCount64;
        while (!attempt())
        {
            if (Environment.TickCount64 - started >= limit.TotalMilliseconds) return false;
            await Task.Delay(pause);
        }
        return true;
    }
}
