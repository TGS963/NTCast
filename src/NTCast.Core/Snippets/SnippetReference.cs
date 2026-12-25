// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): SnippetTemplateEngine.swift.
namespace NTCast.Core.Snippets;

/// <summary>{snippet:…}: one snippet inside another, found by name and then by keyword.</summary>
internal static class SnippetReference
{
    private const int MaximumDepth = 5;

    /// <returns>False when no snippet is named. One that cannot be expanded stays as typed.</returns>
    public static bool Append(ExpansionState state, string key, string source, int depth, HashSet<string> visited)
    {
        if (key.Length == 0) return false;

        var target = Find(state.Snippets, key);
        var canExpand = depth < MaximumDepth && target is not null && !visited.Contains(target.Id);
        if (canExpand && state.TryCountReference()) SnippetTemplate.Append(state, target!.Text, depth + 1, [.. visited, target.Id]);
        else state.Write(source);

        return true;
    }

    private static Snippet? Find(IReadOnlyList<Snippet> snippets, string key)
    {
        // A disabled snippet is not expandable alone, so nesting must not make it so.
        var enabled = snippets.Where(s => s.Enabled).ToList();
        return enabled.Find(s => s.Name.Equals(key, StringComparison.OrdinalIgnoreCase))
            ?? enabled.Find(s => key.Equals(s.Keyword, StringComparison.OrdinalIgnoreCase));
    }
}
