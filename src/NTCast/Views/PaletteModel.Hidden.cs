using NTCast.Services;

namespace NTCast.Views;

// Apps left out of results at the user's request.
internal sealed partial class PaletteModel
{
    private readonly HiddenApps hidden = new();

    public static string AppKey(InstalledApp app) => "app:" + app.Id;

    public void Hide(InstalledApp app)
    {
        hidden.Hide(AppKey(app));
        Changed?.Invoke();
    }

    public void Unhide(InstalledApp app)
    {
        hidden.Show(AppKey(app));
        Changed?.Invoke();
    }

    public IEnumerable<InstalledApp> FindHidden(string query) => apps.Apps
        .Where(app => hidden.Contains(AppKey(app)))
        .Where(app => app.Name.Contains(query.Trim(), StringComparison.CurrentCultureIgnoreCase));

    /// <summary>Everything that can turn up in results.</summary>
    private IEnumerable<Entry> Listed() => entries.Where(e => !hidden.Contains(e.Key));
}
