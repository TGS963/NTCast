using NTCast.Core.Clipboard;

namespace NTCast.Services;

/// <summary>Saves everything on the clipboard, so that it can be put back.</summary>
internal static unsafe partial class SystemClipboard
{
    // Too large to copy and put back around a paste.
    private const long SnapshotLimit = 64L << 20;

    // Files that exist only on the clipboard, such as mail attachments. They cannot be copied as memory.
    private static readonly uint[] VirtualFiles =
        [Native.RegisterClipboardFormatW("FileContents"), Native.RegisterClipboardFormatW("FileGroupDescriptorW")];

    /// <returns>Null when text, files, a picture or virtual files would be lost, or it is all too large.</returns>
    public static List<(uint Format, byte[] Bytes)>? Snapshot() => Use(SaveAll, null);

    private static List<(uint Format, byte[] Bytes)>? SaveAll()
    {
        if (VirtualFiles.Any(format => Native.IsClipboardFormatAvailable(format))) return null;

        var saved = new List<(uint, byte[])>();
        long total = 0;
        for (var format = Native.EnumClipboardFormats(0); format != 0; format = Native.EnumClipboardFormats(format))
        {
            if (SnapshotFormats.IsSkipped(format)) continue;

            total += SizeOf(format);
            if (total > SnapshotLimit) return null;

            if (Read(format) is { } bytes) saved.Add((format, bytes));
            else if (SnapshotFormats.Matters(format)) return null;
        }
        return saved;
    }

    private static long SizeOf(uint format)
    {
        var handle = Native.GetClipboardData(format);
        return handle == 0 ? 0 : (long)Native.GlobalSize(handle);
    }
}
