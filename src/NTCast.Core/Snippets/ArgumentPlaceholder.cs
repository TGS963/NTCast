// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): SnippetTemplateEngine.swift.
namespace NTCast.Core.Snippets;

/// <summary>{argument} and {query}: filled from what the person typed, or asked for.</summary>
internal static class ArgumentPlaceholder
{
    /// <returns>False when the placeholder is not valid.</returns>
    public static bool Append(ExpansionState state, Token token, string source, IReadOnlyList<string> modifiers)
    {
        if (!token.HasOnly("name", "default", "options")) return false;

        var name = token.Parameters.GetValueOrDefault("name", "Argument").Trim();
        var options = token.Parameters.GetValueOrDefault("options", "")
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (name.Length == 0 || (token.Parameters.ContainsKey("options") && options.Length == 0)) return false;

        if ((state.Arguments.GetValueOrDefault(name) ?? token.Parameters.GetValueOrDefault("default")) is { } value)
        {
            state.Write(modifiers.Aggregate(value, Modifiers.Apply));
            return true;
        }

        // Still unfilled: it stays as typed until the person answers.
        state.Write(source);
        state.AddMissing(new MissingArgument(name, options));
        return true;
    }
}
