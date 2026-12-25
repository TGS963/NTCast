using NTCast.Core.Clipboard;

namespace NTCast.Services;

/// <summary>Borrows the clipboard: saves what is on it, uses it, puts it back. One borrower at a time.</summary>
internal static class ClipboardLoan
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private static readonly TimeSpan WriteLimit = TimeSpan.FromSeconds(2), WritePause = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan CopyLimit = TimeSpan.FromMilliseconds(500), CopyPause = TimeSpan.FromMilliseconds(10);
    // A program reads the clipboard when it gets round to it, so the old contents wait this long.
    private static readonly TimeSpan PasteTime = TimeSpan.FromMilliseconds(700);

    public static async Task WhenReturned()
    {
        await Gate.WaitAsync();
        Gate.Release();
    }

    /// <summary>Puts text on the clipboard, has it pasted, then puts the old contents back.
    /// When they cannot be saved, text with line breaks is pasted and stays on the clipboard.</summary>
    /// <returns>False when the caller should type the text instead. Never for text with line breaks.</returns>
    public static async Task<bool> TryPaste(string text, Func<Task> pressPaste)
    {
        await Gate.WaitAsync();
        try
        {
            var saved = SystemClipboard.Snapshot();
            if (saved is null && !LineBreaks.In(text)) return false;

            var before = Native.GetClipboardSequenceNumber();
            var isWritten = await Write(text);
            var pasted = Native.GetClipboardSequenceNumber();
            if (isWritten)
            {
                await pressPaste();
                await Task.Delay(PasteTime);
            }
            else Log.Write(new IOException("The clipboard could not be written."));

            if (saved is not null && pasted != before) await PutBack(saved, pasted);
            return isWritten || LineBreaks.In(text);
        }
        finally { Gate.Release(); }
    }

    /// <summary>Has the selection copied, reads it, then puts the old contents back.</summary>
    /// <returns>Empty when nothing was copied, or the old contents could not be saved.</returns>
    public static async Task<string> Copy(Action pressCopy)
    {
        await Gate.WaitAsync();
        try
        {
            var saved = SystemClipboard.Snapshot();
            if (saved is null) return "";

            var before = Native.GetClipboardSequenceNumber();
            pressCopy();
            if (!await Retry.Until(() => Native.GetClipboardSequenceNumber() != before, CopyLimit, CopyPause)) return "";
            await Task.Delay(20);

            var text = SystemClipboard.ReadText() ?? "";
            var copied = Native.GetClipboardSequenceNumber();
            SystemClipboard.Ignore(before, copied);
            await PutBack(saved, copied);
            return text;
        }
        finally { Gate.Release(); }
    }

    private static Task<bool> Write(string text)
    {
        var data = SystemClipboard.TextData(text.ReplaceLineEndings("\r\n"), isPrivate: true);
        return Retry.Until(() => SystemClipboard.TryWriteOnce(data), WriteLimit, WritePause);
    }

    private static async Task<bool> PutBack(List<(uint Format, byte[] Bytes)> saved, uint expected)
    {
        var data = SystemClipboard.Unrecorded(saved);

        bool Attempt()
        {
            // Something copied since, by anyone, wins over the old contents.
            if (Native.GetClipboardSequenceNumber() != expected) return true;
            if (SystemClipboard.TryWriteOnce(data)) return true;

            // A half-done attempt moves the number too, and must not look like a new copy.
            var current = Native.GetClipboardSequenceNumber();
            if (SystemClipboard.IsOwnWrite(current)) expected = current;
            return false;
        }

        var isDone = await Retry.Until(Attempt, WriteLimit, WritePause);
        if (!isDone) Log.Write(new IOException("The clipboard could not be put back."));
        return isDone;
    }
}
