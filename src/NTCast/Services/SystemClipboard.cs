using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using NTCast.Core.Clipboard;

namespace NTCast.Services;

/// <summary>Reads and writes the Windows clipboard.</summary>
internal static unsafe partial class SystemClipboard
{
    private static readonly uint Exclude = Native.RegisterClipboardFormatW("ExcludeClipboardContentFromMonitorProcessing");
    private static readonly uint CanInclude = Native.RegisterClipboardFormatW("CanIncludeInClipboardHistory");
    private static readonly uint ViewerIgnore = Native.RegisterClipboardFormatW("Clipboard Viewer Ignore");
    private static readonly uint Png = Native.RegisterClipboardFormatW("PNG");

    private const int OpenAttempts = 10;
    private static readonly OwnChanges Own = new();

    /// <summary>NTCast's window, which then owns what NTCast writes. Set at startup; zero works too.</summary>
    public static nint Owner { get; set; }

    /// <summary>Whether NTCast caused the latest change, so the history must not record it.</summary>
    public static bool IsOwnChange =>
        (Owner != 0 && Native.GetClipboardOwner() == Owner) || IsOwnWrite(Native.GetClipboardSequenceNumber());

    public static bool IsOwnWrite(uint sequence) => Own.Contains(sequence);

    /// <summary>Marks the changes another program made because NTCast asked it to copy.</summary>
    public static void Ignore(uint after, uint upTo) => Own.AddBetween(after, upTo);

    /// <summary>Password managers mark what they copy with these formats, asking not to be recorded.</summary>
    public static bool IsPrivate => Use(() =>
    {
        if (Native.IsClipboardFormatAvailable(Exclude) || Native.IsClipboardFormatAvailable(ViewerIgnore)) return true;
        return Native.IsClipboardFormatAvailable(CanInclude) && (Read(CanInclude) is not { Length: >= 4 } flag || BinaryPrimitives.ReadInt32LittleEndian(flag) == 0);
    }, whenBusy: true);

    public static string? ReadText() => Use(() => Read(Native.CF_UNICODETEXT) is { } bytes ? Terminated(bytes) : null, null);

    public static string[]? ReadFiles() => Use(() =>
    {
        if (!Native.IsClipboardFormatAvailable(Native.CF_HDROP)) return null;
        var drop = Native.GetClipboardData(Native.CF_HDROP);
        if (drop == 0) return null;
        var paths = new string[Native.DragQueryFileW(drop, uint.MaxValue, null, 0)];
        for (var i = 0u; i < paths.Length; i++)
        {
            var buffer = new char[Native.DragQueryFileW(drop, i, null, 0) + 1];
            fixed (char* p = buffer) Native.DragQueryFileW(drop, i, p, (uint)buffer.Length);
            paths[i] = new string(buffer, 0, buffer.Length - 1);
        }
        return paths;
    }, null);

    /// <param name="isPrivate">Asks this and other clipboard histories to ignore the text.</param>
    public static bool WriteText(string text, bool isPrivate = false) => Write(TextData(text, isPrivate));

    public static List<(uint Format, byte[] Bytes)> TextData(string text, bool isPrivate)
    {
        List<(uint, byte[])> data = [(Native.CF_UNICODETEXT, Encoding.Unicode.GetBytes(text + '\0'))];
        return isPrivate ? Unrecorded(data) : data;
    }

    /// <summary>The same contents, marked so that no clipboard history or sync keeps them.</summary>
    public static List<(uint Format, byte[] Bytes)> Unrecorded(List<(uint Format, byte[] Bytes)> data) =>
        [.. data.Where(item => item.Format != Exclude), (Exclude, new byte[4])];

    public static bool WriteFiles(string[] paths)
    {
        // DROPFILES: a 20-byte header, then names ending in a double null.
        var names = Encoding.Unicode.GetBytes(string.Join('\0', paths) + "\0\0");
        var bytes = new byte[20 + names.Length];
        bytes[0] = 20;
        bytes[16] = 1;
        names.CopyTo(bytes, 20);
        return Write([(Native.CF_HDROP, bytes)]);
    }

    /// <param name="dib">A bottom-up 32-bit bitmap, for programs that do not read PNG.</param>
    public static bool WriteImage(byte[] png, byte[] dib) => Write([(Png, png), (8, dib)]);

    /// <returns>False when the clipboard is busy or anything could not be set.</returns>
    public static bool Write(IReadOnlyList<(uint Format, byte[] Bytes)> data) =>
        Use(() => Replace(data), false, ownChange: true);

    /// <summary>One try without waiting, for callers that retry without blocking.</summary>
    public static bool TryWriteOnce(IReadOnlyList<(uint Format, byte[] Bytes)> data) =>
        Use(() => Replace(data), false, ownChange: true, attempts: 1);

    private static bool Replace(IReadOnlyList<(uint Format, byte[] Bytes)> data)
    {
        if (!Native.EmptyClipboard()) return false;
        var isComplete = true;
        foreach (var (format, bytes) in data) isComplete &= Set(format, bytes);
        return isComplete;
    }

    private static bool Set(uint format, byte[] bytes)
    {
        var memory = Native.GlobalAlloc(Native.GMEM_MOVEABLE, (nuint)Math.Max(bytes.Length, 1));
        if (memory == 0) return false;
        var pointer = Native.GlobalLock(memory);
        if (pointer != null)
        {
            bytes.CopyTo(new Span<byte>(pointer, bytes.Length));
            Native.GlobalUnlock(memory);
            // Windows owns the memory once this succeeds.
            if (Native.SetClipboardData(format, memory) != 0) return true;
        }
        Native.GlobalFree(memory);
        return false;
    }

    private static byte[]? Read(uint format)
    {
        var handle = Native.GetClipboardData(format);
        if (handle == 0) return null;
        var size = Native.GlobalSize(handle);
        if (size == 0 || size > SnapshotLimit * 4) return null;
        var pointer = Native.GlobalLock(handle);
        if (pointer == null) return null;
        try { return new Span<byte>(pointer, (int)size).ToArray(); }
        finally { Native.GlobalUnlock(handle); }
    }

    private static string Terminated(byte[] bytes)
    {
        var text = MemoryMarshal.Cast<byte, char>(bytes);
        var end = text.IndexOf('\0');
        return new string(end < 0 ? text : text[..end]);
    }

    /// <summary>Another program may hold the clipboard for a moment, so opening it is retried briefly.</summary>
    private static T Use<T>(Func<T> action, T whenBusy, bool ownChange = false, int attempts = OpenAttempts)
    {
        for (var attempt = 1; !Native.OpenClipboard(Owner); attempt++)
        {
            if (attempt >= attempts) return whenBusy;
            Thread.Sleep(10);
        }
        try { return action(); }
        finally
        {
            Native.CloseClipboard();
            if (ownChange) Own.Add(Native.GetClipboardSequenceNumber());
        }
    }
}
