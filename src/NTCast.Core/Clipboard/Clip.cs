namespace NTCast.Core.Clipboard;

public enum ClipKind { Text, Image, Files }

/// <summary>One thing that was copied.</summary>
/// <param name="Text">The text, or the file paths one per line. Empty for an image.</param>
/// <param name="Hash">Identifies the content, so copying it again moves it up instead of adding a row.</param>
/// <param name="Bytes">The size of a stored image. Zero for text and files.</param>
public sealed record Clip(string Id, ClipKind Kind, string Text, string Hash, DateTimeOffset CopiedAt, string? SourceApp = null,
    bool Pinned = false, int Width = 0, int Height = 0, long Bytes = 0)
{
    public string Title => Kind switch
    {
        ClipKind.Image => $"Image {Width} × {Height}",
        ClipKind.Files when Text.Contains('\n') => $"{Text.Split('\n').Length} files: {string.Join(", ", Text.Split('\n').Select(Path.GetFileName))}",
        ClipKind.Files => Path.GetFileName(Text),
        _ => string.Join(' ', Text[..Math.Min(Text.Length, 400)].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)),
    };
}
