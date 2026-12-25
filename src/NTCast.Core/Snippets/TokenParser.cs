// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): SnippetTemplateEngine.swift.
using System.Globalization;
using System.Text;

namespace NTCast.Core.Snippets;

internal sealed record Token(string Command, Dictionary<string, string> Parameters)
{
    public bool HasOnly(params string[] allowed) => Parameters.Keys.All(allowed.Contains);
}

/// <summary>Reads what is between a placeholder's braces.</summary>
internal static class TokenParser
{
    public static bool TryInteger(string text, out int value) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

    /// <summary>Splits on pipes outside a quoted value, trimming each part.</summary>
    public static List<string>? SplitOnPipes(string body)
    {
        var parts = new List<string>();
        var current = new StringBuilder();
        char? end = null;
        var escaped = false;
        foreach (var c in body)
        {
            if (escaped) escaped = false;
            else if (end is not null)
            {
                if (c == '\\') escaped = true;
                else if (c == end) end = null;
            }
            else if (c == '|')
            {
                parts.Add(current.ToString().Trim());
                current.Clear();
                continue;
            }
            else end = ClosingQuote(c);
            current.Append(c);
        }
        parts.Add(current.ToString().Trim());
        return end is not null || escaped || parts.Any(p => p.Length == 0) ? null : parts;
    }

    /// <summary>Curly quotes count too: editors substitute them for straight ones.</summary>
    private static char? ClosingQuote(char c) => c switch { '"' => '"', '\u201C' => '\u201D', _ => null };

    /// <summary>date offset="+1d" becomes a command plus parameters. Values may be quoted or bare.</summary>
    public static Token? Parse(string head)
    {
        var i = 0;
        void Skip() { while (i < head.Length && char.IsWhiteSpace(head[i])) i++; }
        string Word()
        {
            var start = i;
            while (i < head.Length && !char.IsWhiteSpace(head[i]) && head[i] != '=') i++;
            return head[start..i];
        }

        Skip();
        var command = Word().ToLowerInvariant();
        if (command.Length == 0) return null;
        var parameters = new Dictionary<string, string>();
        while (true)
        {
            Skip();
            if (i >= head.Length) return new Token(command, parameters);
            var key = Word();
            Skip();
            if (key.Length == 0 || i >= head.Length || head[i] != '=') return null;
            i++;
            Skip();
            if (i >= head.Length) return null;
            string? value;
            if (ClosingQuote(head[i]) is { } closing)
            {
                i++;
                value = DecodeQuoted(head, ref i, closing);
            }
            else value = TakeBare(head, ref i);
            if (value is null || !parameters.TryAdd(key, value)) return null;
        }
    }

    /// <summary>Runs to the next key=, so an unquoted format=MMM d, yyyy keeps its spaces.</summary>
    private static string TakeBare(string head, ref int i)
    {
        int start = i, end = i;
        while (i < head.Length)
        {
            if (!char.IsWhiteSpace(head[i])) { end = ++i; continue; }
            while (i < head.Length && char.IsWhiteSpace(head[i])) i++;
            var key = i;
            while (key < head.Length && !char.IsWhiteSpace(head[key]) && head[key] != '=') key++;
            var equals = key;
            while (equals < head.Length && char.IsWhiteSpace(head[equals])) equals++;
            if (key > i && equals < head.Length && head[equals] == '=') break;
        }
        i = end;
        return head[start..end];
    }

    private static string? DecodeQuoted(string head, ref int i, char closing)
    {
        var decoded = new StringBuilder();
        while (i < head.Length)
        {
            var c = head[i++];
            if (c == closing) return decoded.ToString();
            if (c != '\\') { decoded.Append(c); continue; }
            if (i >= head.Length) return null;
            switch (head[i++])
            {
                case '\\': decoded.Append('\\'); break;
                case '"': decoded.Append('"'); break;
                case 'n': decoded.Append('\n'); break;
                case 'r': decoded.Append('\r'); break;
                case 't': decoded.Append('\t'); break;
                default: return null;
            }
        }
        return null;
    }
}
