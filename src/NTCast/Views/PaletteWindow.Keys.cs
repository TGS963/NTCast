using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using NTCast.Core.Clipboard;
using NTCast.Core.Snippets;
using NTCast.Services;
using Windows.System;
using Windows.UI.Core;

namespace NTCast.Views;

// Keyboard and mouse input.
public sealed partial class PaletteWindow
{
    private const int PageStep = 8;

    private static bool IsDown(VirtualKey key) => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (IsDialogOpen) return;
        e.Handled = HandleKey(e.Key, IsDown(VirtualKey.Control));
    }

    private bool HandleKey(VirtualKey key, bool control)
    {
        if (key == VirtualKey.Escape) Back();
        else if (page == Page.Editor) return HandleEditorKey(key, control);
        else return HandleMovementKey(key, control) || HandleRowKey(key, control);
        return true;
    }

    private bool HandleEditorKey(VirtualKey key, bool control)
    {
        if (!control || key != VirtualKey.S) return false;
        SaveSnippet();
        return true;
    }

    private bool HandleMovementKey(VirtualKey key, bool control)
    {
        // Ctrl+N moves down, except on the snippets page where it makes a new one.
        if (key == VirtualKey.Down || (control && key == VirtualKey.N && page != Page.Snippets)) Move(1);
        else if (key == VirtualKey.Up) Move(-1);
        else if (key == VirtualKey.PageDown) Move(PageStep, wrap: false);
        else if (key == VirtualKey.PageUp) Move(-PageStep, wrap: false);
        else if (key == VirtualKey.Back && SearchBox.Text.Length == 0 && page != Page.Root) Back();
        else return false;
        return true;
    }

    /// <summary>Keys that act on the selected row.</summary>
    private bool HandleRowKey(VirtualKey key, bool control)
    {
        var row = List.SelectedItem as Row;
        if (key == VirtualKey.Enter) Run(row, control ? RowAction.Alternate : RowAction.Primary);
        else if (!control) return false;
        else if (key == VirtualKey.N) Edit(null);
        else if (key == VirtualKey.E && row?.Item is Snippet snippet) Edit(snippet);
        else if (key == VirtualKey.K && row is not null && CanHaveAlias(row)) AskForAlias(row);
        else if (key == VirtualKey.H && page == Page.Root && row?.Item is InstalledApp app) HideApp(app);
        else if (key == VirtualKey.P && row?.Item is Clip clip) model.TogglePin(clip);
        else if (key == VirtualKey.Delete && row is not null && page is Page.Clipboard or Page.Snippets) _ = Delete(row);
        else return false;
        return true;
    }

    private bool CanHaveAlias(Row row) => page != Page.Hidden && row.Item is InstalledApp or Command or Snippet;

    private void OnBack(object sender, RoutedEventArgs e) => Back();

    private void Back()
    {
        if (page == Page.Editor) Open(Page.Snippets);
        else if (page == Page.Alias) Open(aliasTarget.From);
        else if (page != Page.Root) Open(Page.Root);
        else if (SearchBox.Text.Length > 0) SearchBox.Text = "";
        else { Dismiss(); Native.SetForegroundWindow(Target); }
    }

    private void Move(int step, bool wrap = true)
    {
        var count = List.Items.Count;
        if (count == 0) return;
        var next = List.SelectedIndex + step;
        List.SelectedIndex = wrap ? (next + count) % count : Math.Clamp(next, 0, count - 1);
        List.ScrollIntoView(List.SelectedItem);
    }

    private async void Run(Row? row, RowAction action)
    {
        if (row?.Run is not { } run) return;
        try { await run(action); }
        // Declining the administrator prompt is a choice, not a failure.
        catch (System.ComponentModel.Win32Exception e) when (e.NativeErrorCode == 1223) { }
        catch (Exception e)
        {
            Log.Write(e);
            Present();
            Status.Text = $"“{row.Title}” did not work.";
        }
    }

    private void OnItemClick(object sender, ItemClickEventArgs e) => Run(e.ClickedItem as Row, IsDown(VirtualKey.Control) ? RowAction.Alternate : RowAction.Primary);

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        // A refused alias stops being true once it is retyped.
        if (page == Page.Alias) Status.Text = "";
        Refresh();
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var row = List.SelectedItem as Row;
        Hint.Text = row?.Hint ?? "";
        if (page == Page.Clipboard) ShowPreview(row?.Item as Clip);
    }
}
