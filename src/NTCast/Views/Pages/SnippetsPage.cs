using NTCast.Core.Clipboard;
using NTCast.Core.Snippets;
using NTCast.Services;

namespace NTCast.Views;

// The snippets page: listing, inserting and deleting snippets.
public sealed partial class PaletteWindow
{
    private List<Row> SnippetRows(string query)
    {
        var rows = model.FindSnippets(query).Select(s => SnippetRow(s, null)).ToList();
        if (query.Length == 0 || rows.Count == 0)
            rows.Add(new Row { Title = "Create a snippet", Kind = "Command", Glyph = "\uE710", Hint = "Create  ↵", Run = _ => { Edit(null); return Task.CompletedTask; } });
        return rows;
    }

    private Row SnippetRow(Snippet snippet, Action? used) => new()
    {
        Title = snippet.Name, Subtitle = snippet.Keyword ?? "", Glyph = "\uE943", Item = snippet,
        Key = PaletteModel.SnippetKey(snippet), Kind = KindWithAlias("Snippet", PaletteModel.SnippetKey(snippet)),
        Hint = "Insert  ↵     Copy  Ctrl+↵     Edit  Ctrl+E     Alias  Ctrl+K" + (page == Page.Snippets ? "     Delete  Ctrl+Del" : ""),
        Run = async action =>
        {
            used?.Invoke();
            if (action == RowAction.Primary) await Expand(snippet, 0);
            else if (SystemClipboard.WriteText(model.Expand(snippet, "", null).Text)) Dismiss();
        },
    };

    /// <summary>Inserts a snippet, asking for its arguments first when it has any.</summary>
    /// <param name="mayExpand">Asked before a typed keyword is replaced: the user may have moved on.</param>
    internal async Task Expand(Snippet snippet, int backspaces, Func<Task<bool>>? mayExpand = null, Dictionary<string, string>? values = null)
    {
        var expansion = model.Expand(snippet, "", values);
        if (expansion.Missing.Count > 0)
        {
            // Asked now, as typing the arguments counts as activity.
            if (mayExpand is not null && !await mayExpand()) return;
            if (!AppWindow.IsVisible) Present();
            prompt = (snippet, backspaces, values ?? [], expansion.Missing);
            Open(Page.Argument);
            return;
        }
        var target = AppWindow.IsVisible ? Target : Native.GetForegroundWindow();
        Dismiss();
        if (!await TextInjector.Focus(target)) return;
        // A typed keyword leaves nothing selected, and Ctrl+C would interrupt a terminal.
        if (backspaces == 0 && expansion.ReadsSelection) expansion = model.Expand(snippet, await TextInjector.ReadSelection(), values);
        await TextInjector.Insert(target, expansion.Text, backspaces, expansion.CursorFromEnd ?? 0, mayExpand);
    }

    private async Task InsertText(string text)
    {
        var target = Target;
        Dismiss();
        if (await TextInjector.Focus(target)) await TextInjector.Insert(target, text, 0, 0);
    }

    private async Task Delete(Row row)
    {
        if (row.Item is Clip clip) { model.Delete(clip); return; }
        if (row.Item is not Snippet snippet) return;
        var question = new Question($"Delete “{snippet.Name}”?", "This cannot be undone.", "Delete");
        if (await Confirm(question)) model.DeleteSnippet(snippet);
    }
}
