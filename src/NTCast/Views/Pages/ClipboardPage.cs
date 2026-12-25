using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media.Imaging;
using NTCast.Core.Clipboard;
using NTCast.Services;

namespace NTCast.Views;

// The clipboard history page: its rows and the preview beside them.
public sealed partial class PaletteWindow
{
    private Row ClipRow(Clip clip) => new()
    {
        Title = clip.Title, Kind = (clip.Pinned ? "Pinned · " : "") + Ago(clip.CopiedAt), Item = clip, Key = clip.Id,
        Glyph = clip.Pinned ? "\uE718" : clip.Kind switch { ClipKind.Image => "\uE8B9", ClipKind.Files => "\uE8B7", _ => "\uE8E9" },
        Hint = $"Paste  ↵     Copy  Ctrl+↵     {(clip.Pinned ? "Unpin" : "Pin")}  Ctrl+P     Delete  Ctrl+Del",
        Run = async action =>
        {
            if (!await ClipboardRecorder.CopyBack(clip)) { Status.Text = "This clip could not be read."; return; }
            var target = Target;
            Dismiss();
            model.Reuse(clip);
            if (action == RowAction.Primary && await TextInjector.Focus(target)) TextInjector.Paste();
        },
    };

    private static string Ago(DateTimeOffset time) => (DateTimeOffset.Now - time) switch
    {
        { TotalMinutes: < 1 } => "now",
        { TotalHours: < 1 } span => $"{(int)span.TotalMinutes} min",
        { TotalDays: < 1 } span => $"{(int)span.TotalHours} hr",
        var span => $"{(int)span.TotalDays} d",
    };

    private async void ShowPreview(Clip? clip)
    {
        const int limit = 20_000;
        PreviewText.Text = clip?.Text is { Length: > limit } text ? text[..limit] + "…" : clip?.Text ?? "";
        PreviewImage.Source = null;
        PreviewInfo.Text = clip is null ? "" : string.Join("  ·  ", new[]
        {
            clip.SourceApp ?? "", clip.CopiedAt.LocalDateTime.ToString("g"), clip.Kind == ClipKind.Text ? $"{clip.Text.Length:N0} characters" : "",
        }.Where(s => s.Length > 0));
        if (clip?.Kind != ClipKind.Image) return;
        try
        {
            if (await Task.Run(() => ClipboardRecorder.ReadImage(clip)) is not { } png) { PreviewInfo.Text = "This image could not be read."; return; }
            var image = new BitmapImage { DecodePixelWidth = 560 };
            using var stream = new MemoryStream(png);
            await image.SetSourceAsync(stream.AsRandomAccessStream());
            if (ReferenceEquals((List.SelectedItem as Row)?.Item, clip)) PreviewImage.Source = image;
        }
        catch (Exception e) { Log.Write(e); }
    }
}
