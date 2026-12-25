using NTCast.Core.Calc;
using NTCast.Services;
using Windows.System;

namespace NTCast.Views;

// The first page: a sum, then whatever matches, then a web search.
public sealed partial class PaletteWindow
{
    private List<Row> RootRows(string query)
    {
        var rows = new List<Row>();
        if (model.Calculate(query) is { } sum) rows.Add(SumRow(sum, query));

        rows.AddRange(model.Search(query).Select(entry => ResultRow(entry, query)));

        if (query.Trim() is { Length: > 0 } text) rows.Add(WebSearchRow(text));
        return rows;
    }

    private Row SumRow(CalcResult sum, string query) => new()
    {
        Title = sum.Display, Subtitle = sum.IsError ? "" : $"= {query.Trim()}", Kind = sum.Detail, Glyph = "\uE8EF",
        Hint = sum.IsError ? "" : "Copy  ↵     Paste  Ctrl+↵",
        Run = sum.IsError ? null : async action =>
        {
            if (action == RowAction.Alternate) await InsertText(sum.Copy);
            else if (SystemClipboard.WriteText(sum.Copy)) Dismiss();
        },
    };

    private Row WebSearchRow(string text) => new()
    {
        Title = $"Search the web for “{text}”", Kind = "Google", Glyph = "\uE774", Hint = "Open  ↵",
        Run = async _ =>
        {
            Dismiss();
            await Launcher.LaunchUriAsync(new Uri("https://www.google.com/search?q=" + Uri.EscapeDataString(text)));
        },
    };
}
