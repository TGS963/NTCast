using NTCast.Services;

namespace NTCast.Views;

// Open windows, and the pictures of windows and apps.
internal sealed partial class PaletteModel
{
    private readonly WindowIndex windows = new();

    /// <summary>Null when the thing behind a row has no picture of its own.</summary>
    public Task<Pixels?>? Icon(object? item) => item switch
    {
        InstalledApp app => apps.Icon(app),
        OpenWindow { ProgramPath: { } path } => apps.FileIcon(path),
        _ => null,
    };

    /// <summary>Open windows whose title or program has every word of the query, most recently used first.</summary>
    public IEnumerable<OpenWindow> FindWindows(string query)
    {
        var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return windows.Open.Where(w => words.All(word => $"{w.Title} {w.Program}".Contains(word, StringComparison.CurrentCultureIgnoreCase)));
    }

    private IEnumerable<Entry> WindowEntries() => windows.Open.Select(w => new Entry("window:" + w.Handle, w.Title, w, w.Profile, 2));
}
