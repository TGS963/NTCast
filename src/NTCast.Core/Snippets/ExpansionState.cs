using System.Globalization;
using System.Text;

namespace NTCast.Core.Snippets;

/// <summary>An expansion while it is being built, shared by a snippet and everything nested in it.</summary>
internal sealed class ExpansionState(ExpansionContext context, IReadOnlyList<Snippet> snippets, IReadOnlyDictionary<string, string> arguments)
{
    // Nesting multiplies: a few snippets that each name the next many times over would freeze the app.
    private const int MaximumLength = 1_000_000, MaximumReferences = 10_000;

    public ExpansionContext Context => context;
    public IReadOnlyList<Snippet> Snippets => snippets;
    public IReadOnlyDictionary<string, string> Arguments => arguments;

    private readonly StringBuilder output = new();
    private readonly List<MissingArgument> missing = [];
    private int? cursor;
    private bool readsSelection;
    private int references;

    /// <summary>Nothing more will be written, so there is no point in reading further.</summary>
    public bool IsFull { get; private set; }

    public void Write(ReadOnlySpan<char> text)
    {
        if (IsFull) return;

        var room = MaximumLength - output.Length;
        if (text.Length <= room)
        {
            output.Append(text);
            return;
        }

        // Never cut a character in half.
        if (room > 0 && char.IsHighSurrogate(text[room - 1])) room--;
        output.Append(text[..room]);
        IsFull = true;
    }

    /// <summary>Counts one more nested snippet; false once there have been too many to expand.</summary>
    public bool TryCountReference() => ++references <= MaximumReferences;

    /// <summary>Only the first {cursor} counts.</summary>
    public void MarkCursor() => cursor ??= output.Length;

    public string ReadSelection()
    {
        readsSelection = true;
        return Context.Selection;
    }

    public void AddMissing(MissingArgument argument)
    {
        if (missing.All(m => m.Name != argument.Name)) missing.Add(argument);
    }

    public Expansion ToExpansion()
    {
        var text = output.ToString();
        int? fromEnd = cursor is { } at ? new StringInfo(text[at..]).LengthInTextElements : null;
        return new Expansion(text, fromEnd, missing, readsSelection);
    }
}
