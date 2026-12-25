using NTCast.Services;

namespace NTCast.Views;

// Hiding an app, and the page that brings hidden apps back.
public sealed partial class PaletteWindow
{
    private void HideApp(InstalledApp app)
    {
        model.Hide(app);
        Status.Text = "Hidden. Restore it from Hidden Apps.";
    }

    private List<Row> HiddenRows(string query) => model.FindHidden(query).Select(HiddenRow).ToList();

    private Row HiddenRow(InstalledApp app) => new()
    {
        Title = app.Name, Kind = "Hidden", Glyph = "\uECAA", Item = app, Key = PaletteModel.AppKey(app),
        Hint = "Show again  ↵",
        Run = _ =>
        {
            model.Unhide(app);
            Status.Text = "Back in results.";
            return Task.CompletedTask;
        },
    };
}
