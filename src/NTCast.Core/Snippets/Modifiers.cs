// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): SnippetTemplateEngine.swift.
using System.Text;

namespace NTCast.Core.Snippets;

/// <summary>What may follow a pipe, as in {clipboard | trim}.</summary>
internal static class Modifiers
{
    public static bool IsKnown(string modifier) =>
        modifier is "uppercase" or "lowercase" or "trim" or "percent-encode" or "json-stringify" or "raw";

    public static string Apply(string value, string modifier) => modifier switch
    {
        "uppercase" => value.ToUpperInvariant(),
        "lowercase" => value.ToLowerInvariant(),
        "trim" => value.Trim(),
        "percent-encode" => Uri.EscapeDataString(value),
        "json-stringify" => JsonEscape(value),
        _ => value,
    };

    /// <summary>Escapes for use inside a JSON string; the surrounding quotes stay the template's job.</summary>
    private static string JsonEscape(string value)
    {
        var escaped = new StringBuilder();
        foreach (var c in value)
            escaped.Append(c switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                < ' ' => $"\\u{(int)c:x4}",
                _ => c.ToString(),
            });
        return escaped.ToString();
    }
}
