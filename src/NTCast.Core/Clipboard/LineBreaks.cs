namespace NTCast.Core.Clipboard;

/// <summary>Text with a line break is never typed: Enter can send a half-written chat message.</summary>
public static class LineBreaks
{
    public static bool In(string text) => text.ReplaceLineEndings("\n").Contains('\n');
}
