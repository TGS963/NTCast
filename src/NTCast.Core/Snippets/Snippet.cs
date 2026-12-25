namespace NTCast.Core.Snippets;

public sealed record Snippet(string Id, string Name, string Text, string? Keyword = null, bool Enabled = true);
