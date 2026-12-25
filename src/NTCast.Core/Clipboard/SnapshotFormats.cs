namespace NTCast.Core.Clipboard;

/// <summary>Which clipboard formats can be saved and put back, and which must not be lost.</summary>
public static class SnapshotFormats
{
    private const uint Bitmap = 2, MetafilePicture = 3, Dib = 8, Palette = 9, UnicodeText = 13, EnhancedMetafile = 14,
        FileList = 15, DibV5 = 17, OwnerDisplay = 0x80;

    /// <summary>Handles to drawings or to the owner's private data, not plain memory.
    /// Windows rebuilds a bitmap from the DIB beside it.</summary>
    public static bool IsSkipped(uint format) =>
        format is Bitmap or MetafilePicture or Palette or EnhancedMetafile or OwnerDisplay
            or >= 0x81 and <= 0x8E // Display versions of the above.
            or >= 0x200 and <= 0x2FF // Private to the owner, and never freed by Windows.
            or >= 0x300 and <= 0x3FF; // Drawing objects.

    /// <summary>Text, files and pictures. Other formats may be left behind when they cannot be read.</summary>
    public static bool Matters(uint format) => format is UnicodeText or FileList or Dib or DibV5;
}
