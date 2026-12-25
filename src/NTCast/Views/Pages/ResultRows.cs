using NTCast.Core.Snippets;
using NTCast.Services;

namespace NTCast.Views;

// The row for each kind of thing a search can find.
public sealed partial class PaletteWindow
{
    private Row ResultRow(Entry entry, string query) => entry.Item switch
    {
        InstalledApp app => AppRow(app, entry, query),
        Command command => CommandRow(command, entry, query),
        Snippet snippet => SnippetRow(snippet, () => model.Used(entry, query)),
        // Not counted as used: a window is gone once it closes.
        OpenWindow window => WindowRow(window),
        _ => throw new InvalidOperationException(),
    };

    private Row AppRow(InstalledApp app, Entry entry, string query) => new()
    {
        Title = app.Name, Kind = KindWithAlias("App", entry.Key), Glyph = "\uECAA", Item = app, Key = entry.Key,
        Hint = "Open  ↵     Run as administrator  Ctrl+↵     Alias  Ctrl+K     Hide  Ctrl+H",
        Run = action =>
        {
            model.Used(entry, query);
            Dismiss();
            return Task.Run(() => AppIndex.Launch(app, action == RowAction.Alternate));
        },
    };

    private Row CommandRow(Command command, Entry entry, string query) => new()
    {
        Title = command.Title, Kind = KindWithAlias("Command", entry.Key), Glyph = command.Glyph, Item = command, Key = entry.Key,
        Hint = "Run  ↵     Alias  Ctrl+K",
        Run = async _ =>
        {
            model.Used(entry, query);
            await RunCommand(command);
        },
    };

    private string KindWithAlias(string kind, string key) => model.AliasOf(key) is { } alias ? $"{alias} · {kind}" : kind;
}
