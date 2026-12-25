using NTCast.Core.Calc;
using NTCast.Core.Clipboard;
using NTCast.Core.Search;
using NTCast.Services;

namespace NTCast.Views;

internal sealed record Entry(string Key, string Title, object Item, SearchProfile Profile, int Priority);

/// <summary>What the palette can show, and everything it remembers.</summary>
internal sealed partial class PaletteModel
{
    private const int ResultLimit = 40, SuggestionLimit = 8;
    private static readonly Entry[] NTCastEntries = NTCastCommands.All.Select((c, i) => CommandEntry(c, 5 - i)).ToArray();
    private static readonly Entry[] SystemEntries = SystemCommands.All.Select(c => CommandEntry(c, 1)).ToArray();

    private readonly AppIndex apps;
    private readonly ClipboardRecorder clipboard;
    private readonly KeywordListener listener;
    private readonly Ranking ranking = new(Storage.Load<Dictionary<string, Visit>>("ranking.json"));
    private readonly Aliases aliases = new();
    private List<Entry> entries = [];

    public event Action? Changed;

    public PaletteModel(AppIndex apps, ClipboardRecorder clipboard, KeywordListener listener)
    {
        (this.apps, this.clipboard, this.listener) = (apps, clipboard, listener);
        apps.Changed += () => { Index(); Changed?.Invoke(); };
        clipboard.Changed += () => Changed?.Invoke();
        windows.Changed += () => Changed?.Invoke();
        Index();
        listener.Update(snippets);
    }

    public bool IsHistoryOn => clipboard.IsEnabled;

    public void Refresh()
    {
        apps.Refresh();
        windows.Refresh();
        clipboard.Prune();
    }

    public List<Entry> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return Suggestions();
        var candidates = Listed().Concat(WindowEntries());
        return LauncherOrder.Ranked(candidates, query, SearchSensitivity.Medium, ResultLimit, e => e.Profile, SignalsNow());
    }

    public CalcResult? Calculate(string query) => Calculator.Evaluate(query);

    public void Used(Entry entry, string query)
    {
        ranking.Record(entry.Key, query, DateTimeOffset.Now);
        Storage.Save("ranking.json", ranking.Visits);
    }

    public string? AliasOf(string key) => aliases.Of(key);

    /// <summary>The title of the listed thing that already has this alias, or null when it is free.</summary>
    public string? AliasOwner(string alias, string exceptKey)
    {
        var key = aliases.KeyUsing(alias, exceptKey);
        return entries.Find(e => e.Key == key)?.Title;
    }

    public void SetAlias(string key, string alias) => aliases.Set(key, alias);
    public void RemoveAlias(string key) => aliases.Remove(key);

    public IReadOnlyList<Clip> History(string query) => clipboard.History.Search(query);
    public void TogglePin(Clip clip) => clipboard.TogglePin(clip);
    public void Delete(Clip clip) => clipboard.Remove(clip);
    public void Reuse(Clip clip) => clipboard.Reuse(clip);
    public void ClearHistory() => clipboard.Clear();

    /// <summary>Before anything is typed: what is used most, then NTCast's own commands.</summary>
    private List<Entry> Suggestions()
    {
        var signals = SignalsNow();
        var used = LauncherOrder.ByUsage(Listed().Where(e => signals(e).Usage.Frecency > 1), signals).Take(SuggestionLimit).ToList();
        return [.. used, .. NTCastEntries.Where(c => !used.Contains(c))];
    }

    private Func<Entry, Signals> SignalsNow()
    {
        var now = DateTimeOffset.Now;
        return e => new Signals(e.Title, ranking.UsageOf(e.Key, now), e.Priority, aliases.Of(e.Key) is { } alias ? new SearchText(alias) : null);
    }

    private void Index() => entries =
    [
        .. apps.Apps.Select(a => new Entry(AppKey(a), a.Name, a, a.Profile, 4)),
        .. NTCastEntries,
        .. SystemEntries,
        .. snippets.Select(s => new Entry(SnippetKey(s), s.Name, s, new SearchProfile(s.Name, alternates: s.Keyword is null ? null : [s.Keyword]), 3)),
    ];

    private static Entry CommandEntry(Command command, int priority) =>
        new("command:" + command.Id, command.Title, command, new SearchProfile(command.Title, keywords: command.Keywords), priority);
}
