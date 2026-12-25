using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace NTCast.Views;

public enum RowAction { Primary, Alternate }

/// <summary>One line in the palette and what it does.</summary>
public sealed partial class Row : INotifyPropertyChanged
{
    public required string Title { get; init; }
    public string Subtitle { get; init; } = "";
    /// <summary>What sort of thing this is, shown at the right edge.</summary>
    public string Kind { get; init; } = "";
    public string Glyph { get; init; } = "";
    /// <summary>What Enter and Ctrl+Enter do, for the footer.</summary>
    public string Hint { get; init; } = "";
    public Func<RowAction, Task>? Run { get; init; }
    /// <summary>Names the thing behind the row, so it stays selected when the list changes around it.</summary>
    public string? Key { get; init; }
    /// <summary>The clip, snippet, app or window behind the row.</summary>
    internal object? Item { get; init; }

    private ImageSource? icon;
    public ImageSource? Icon
    {
        get => icon;
        set
        {
            icon = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Icon)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(GlyphVisibility)));
        }
    }

    public Visibility GlyphVisibility => icon is null ? Visibility.Visible : Visibility.Collapsed;
    public Visibility SubtitleVisibility => Subtitle.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>What a screen reader says for the row.</summary>
    public override string ToString() => string.Join(", ", new[] { Title, Subtitle, Kind }.Where(s => s.Length > 0));
}
