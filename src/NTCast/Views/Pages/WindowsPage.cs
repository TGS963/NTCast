using NTCast.Services;

namespace NTCast.Views;

// The "Switch Window" page, and the row for one open window.
public sealed partial class PaletteWindow
{
    private List<Row> WindowRows(string query)
    {
        // The window you are already in goes last, so that Enter takes you to the one before it.
        var current = Native.GetAncestor(Target, Native.GA_ROOTOWNER);
        return model.FindWindows(query).OrderBy(w => w.Handle == current).Select(WindowRow).ToList();
    }

    private Row WindowRow(OpenWindow window) => new()
    {
        Title = window.Title, Subtitle = window.Program, Kind = "Window", Glyph = "\uE737", Hint = "Switch  ↵",
        Key = "window:" + window.Handle, Item = window,
        Run = _ =>
        {
            if (WindowSwitcher.SwitchTo(window.Handle)) Dismiss();
            else Status.Text = "That window has closed.";
            return Task.CompletedTask;
        },
    };
}
