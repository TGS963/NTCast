// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): SnippetTemplateEngine.swift.
using System.Globalization;

namespace NTCast.Core.Snippets;

public sealed record ExpansionContext(IReadOnlyList<string> Clipboard, string Selection, DateTime Now, CultureInfo Culture)
{
    public Func<string> MakeUuid { get; init; } = () => Guid.NewGuid().ToString();
}

public sealed record MissingArgument(string Name, IReadOnlyList<string> Options);

/// <param name="CursorFromEnd">Caret steps left from the end, or null when the template has no {cursor}.</param>
/// <param name="ReadsSelection">A selection placeholder was reached, so the selection is worth copying.</param>
public sealed record Expansion(string Text, int? CursorFromEnd, IReadOnlyList<MissingArgument> Missing, bool ReadsSelection);

/// <summary>Expands {clipboard}, {selection}, {date}, {argument}, {cursor}, {uuid} and {snippet:…}. Anything malformed stays as typed.</summary>
public static class SnippetTemplate
{
    public static Expansion Expand(Snippet snippet, IEnumerable<Snippet> all, ExpansionContext context, IReadOnlyDictionary<string, string>? arguments = null)
    {
        var ordered = all.OrderBy(s => s.Id, StringComparer.Ordinal).ToList();
        var state = new ExpansionState(context, ordered, arguments ?? new Dictionary<string, string>());
        Append(state, snippet.Text, 0, [snippet.Id]);
        return state.ToExpansion();
    }

    /// <summary>Copies the text across, replacing each placeholder.</summary>
    internal static void Append(ExpansionState state, string source, int depth, HashSet<string> visited)
    {
        var position = 0;
        while (position < source.Length && !state.IsFull)
        {
            var open = source.IndexOf('{', position);
            var close = open < 0 ? -1 : source.IndexOf('}', open + 1);
            if (close < 0) break;

            state.Write(source.AsSpan(position, open - position));
            if (AppendToken(state, source[(open + 1)..close], source[open..(close + 1)], depth, visited)) position = close + 1;
            else
            {
                state.Write("{");
                position = open + 1;
            }
        }
        state.Write(source.AsSpan(position));
    }

    /// <returns>False when the braces hold no valid placeholder.</returns>
    private static bool AppendToken(ExpansionState state, string body, string source, int depth, HashSet<string> visited)
    {
        if (TokenParser.SplitOnPipes(body) is not { } parts) return false;
        var (head, modifiers) = (parts[0], parts[1..]);
        if (!modifiers.All(Modifiers.IsKnown)) return false;

        if (head == "cursor")
        {
            if (modifiers.Count > 0) return false;
            state.MarkCursor();
            return true;
        }
        if (head.StartsWith("snippet:", StringComparison.Ordinal))
            return modifiers.Count == 0 && SnippetReference.Append(state, head["snippet:".Length..].Trim(), source, depth, visited);

        if (TokenParser.Parse(head) is not { } token) return false;
        if (token.Command is "argument" or "query") return ArgumentPlaceholder.Append(state, token, source, modifiers);
        if (token.Command == "snippet")
        {
            if (!token.HasOnly("name") || modifiers.Count > 0) return false;
            return SnippetReference.Append(state, token.Parameters.GetValueOrDefault("name", "").Trim(), source, depth, visited);
        }

        if (ValueOf(state, token) is not { } value) return false;
        state.Write(modifiers.Aggregate(value, Modifiers.Apply));
        return true;
    }

    /// <returns>Null when the placeholder is unknown or has parameters it does not take.</returns>
    private static string? ValueOf(ExpansionState state, Token token) => token.Command switch
    {
        "clipboard" => ClipboardValue(state.Context, token),
        "selection" or "selectedtext" when token.Parameters.Count == 0 => state.ReadSelection(),
        "uuid" when token.Parameters.Count == 0 => state.Context.MakeUuid(),
        "date" or "time" or "datetime" or "day" => DatePlaceholder.Format(token, state.Context),
        _ => null,
    };

    private static string? ClipboardValue(ExpansionContext context, Token token)
    {
        if (!token.HasOnly("offset")) return null;

        var offset = 0;
        if (token.Parameters.TryGetValue("offset", out var raw) && !TokenParser.TryInteger(raw, out offset)) return null;

        return offset < 0 ? null : context.Clipboard.ElementAtOrDefault(offset) ?? "";
    }
}
