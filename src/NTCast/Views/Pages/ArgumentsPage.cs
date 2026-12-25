using NTCast.Core.Snippets;

namespace NTCast.Views;

// The page that asks for a snippet's arguments, one at a time.
public sealed partial class PaletteWindow
{
    private (Snippet Snippet, int Backspaces, Dictionary<string, string> Values, IReadOnlyList<MissingArgument> Missing)? prompt;

    private MissingArgument? CurrentArgument => prompt?.Missing[0];

    private List<Row> ArgumentRows(string query)
    {
        if (CurrentArgument is not { } argument) return [];
        var values = argument.Options.Where(o => o.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        if (argument.Options.Count == 0 && query.Length > 0) values = [query];
        return values.Select(value => new Row
        {
            Title = value, Kind = argument.Name, Glyph = "\uE8AC", Hint = "Use this value  ↵",
            Run = async _ =>
            {
                var (snippet, backspaces, given, _) = prompt!.Value;
                given[argument.Name] = value;
                await Expand(snippet, backspaces, values: given);
            },
        }).ToList();
    }
}
