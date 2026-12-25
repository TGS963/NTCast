using System.Globalization;
using NTCast.Core.Clipboard;
using NTCast.Core.Snippets;
using NTCast.Services;

namespace NTCast.Views;

// Snippets: finding, saving and expanding them.
internal sealed partial class PaletteModel
{
    private List<Snippet> snippets = Storage.Load<List<Snippet>>("snippets.json") ?? [];

    public static string SnippetKey(Snippet snippet) => "snippet:" + snippet.Id;

    public Snippet? FindSnippet(string id) => snippets.Find(s => s.Id == id);
    public Snippet? KeywordOwner(string keyword, Snippet? except) =>
        keyword.Length == 0 ? null : snippets.Find(s => s.Id != except?.Id && keyword.Equals(s.Keyword, StringComparison.OrdinalIgnoreCase));

    public IEnumerable<Snippet> FindSnippets(string query) => snippets
        .Where(s => new[] { s.Name, s.Keyword ?? "", s.Text }.Any(t => t.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)))
        .OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase);

    public void SaveSnippet(Snippet snippet) => Store([.. snippets.Where(s => s.Id != snippet.Id), snippet]);
    public void DeleteSnippet(Snippet snippet) => Store([.. snippets.Where(s => s.Id != snippet.Id)]);

    private void Store(List<Snippet> updated)
    {
        Storage.Save("snippets.json", updated);
        snippets = updated;
        Index();
        listener.Update(snippets);
        Changed?.Invoke();
    }

    /// <summary>{clipboard} reads what is on the clipboard now, then the history behind it.</summary>
    public Expansion Expand(Snippet snippet, string selection, IReadOnlyDictionary<string, string>? values)
    {
        var history = clipboard.History.Clips.Where(c => c.Kind == ClipKind.Text).Select(c => c.Text).ToList();
        if (SystemClipboard.ReadText() is { } current)
        {
            history.Remove(current);
            history.Insert(0, current);
        }
        return SnippetTemplate.Expand(snippet, snippets, new ExpansionContext(history, selection, DateTime.Now, CultureInfo.CurrentCulture), values);
    }
}
