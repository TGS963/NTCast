using Microsoft.UI.Xaml;
using NTCast.Core.Clipboard;
using NTCast.Services;

namespace NTCast.Views;

// Page switching, and filling the list of the page that is open.
public sealed partial class PaletteWindow
{
    private enum Page { Root, Clipboard, Snippets, Editor, Argument, Windows, Alias, Hidden }

    private const int PreviewWidth = 310;
    private Page page = Page.Root;

    private void Open(Page next, string text = "")
    {
        page = next;
        if (next != Page.Argument) prompt = null;
        ShowPartsOf(next);
        Status.Text = "";
        if (next == Page.Editor) return;

        SearchBox.PlaceholderText = Placeholder(next);
        SearchBox.Text = text;
        Refresh();
        SearchBox.Focus(FocusState.Programmatic);
    }

    /// <summary>The editor replaces the search box and list; every other page shares them.</summary>
    private void ShowPartsOf(Page next)
    {
        var isEditor = next == Page.Editor;
        Show(BackButton, next != Page.Root);
        Show(SearchBox, !isEditor);
        Show(ListArea, !isEditor);
        Show(Editor, isEditor);
        Show(EditorTitle, isEditor);
        Show(SaveButton, isEditor);
        Show(Hint, !isEditor);
        PreviewColumn.Width = new GridLength(next == Page.Clipboard ? PreviewWidth : 0);
    }

    private string Placeholder(Page next) => next switch
    {
        Page.Clipboard => "Search clipboard history",
        Page.Snippets => "Search snippets",
        Page.Windows => "Search open windows",
        Page.Hidden => "Search hidden apps",
        Page.Alias => "Alias for " + aliasTarget.Title,
        Page.Argument => CurrentArgument?.Name ?? "",
        _ => "Search apps, or type a sum",
    };

    private static void Show(UIElement element, bool visible) => element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    private void Refresh(bool keepSelection = false)
    {
        if (page == Page.Editor) return;
        var previousIndex = keepSelection ? List.SelectedIndex : 0;
        var previousKey = keepSelection ? (List.SelectedItem as Row)?.Key : null;

        var query = SearchBox.Text;
        var rows = RowsFor(query);
        List.ItemsSource = rows;
        List.SelectedIndex = SelectionFor(rows, previousIndex, previousKey);

        Show(EmptyText, rows.Count == 0);
        EmptyText.Text = EmptyMessage(query);
        if (rows.Count == 0) { Hint.Text = ""; ShowPreview(null); }
    }

    private List<Row> RowsFor(string query) => page switch
    {
        Page.Clipboard => model.History(query).Select(ClipRow).ToList(),
        Page.Snippets => SnippetRows(query),
        Page.Argument => ArgumentRows(query),
        Page.Windows => WindowRows(query),
        Page.Hidden => HiddenRows(query),
        Page.Alias => AliasRows(query),
        _ => RootRows(query),
    };

    private int SelectionFor(List<Row> rows, int previousIndex, string? previousKey)
    {
        if (rows.Count == 0) return -1;

        // A row you moved to stays selected when the list shifts. So does a clip that moved by being pinned.
        var follows = previousKey is not null && (previousIndex > 0 || page == Page.Clipboard);
        var moved = follows ? rows.FindIndex(r => r.Key == previousKey) : -1;
        if (moved >= 0) return moved;

        // A row that was deleted hands over to its neighbour.
        return Math.Clamp(previousIndex, 0, rows.Count - 1);
    }

    private string EmptyMessage(string query) => page switch
    {
        Page.Clipboard when query.Length == 0 => model.IsHistoryOn
            ? "Nothing copied yet. What you copy from now on appears here."
            : "Clipboard history is off. Turn it on in NTCast Settings.",
        Page.Argument => "Type a value, then press Enter.",
        Page.Hidden when query.Length == 0 => "No apps are hidden. Press Ctrl+H on an app in the results to hide it.",
        Page.Alias => "Type a short alias, then press Enter.",
        _ => "No results",
    };
}
