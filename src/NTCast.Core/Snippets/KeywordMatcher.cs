// Ported from Tinycast (AGPL-3.0, Copyright (C) 2026 Abue Ammar): SnippetKeywordPolicy.swift.
namespace NTCast.Core.Snippets;

public readonly record struct KeywordMatch(string SnippetId, int DeletionCount)
{
    /// <summary>The listener's count of key and mouse presses when this matched.</summary>
    public int Activity { get; init; }
}

/// <summary>
/// Matches what was just typed against snippet keywords. Holds a short in-memory buffer only,
/// cleared on any match, reset key, focus change or pause.
/// </summary>
public sealed class KeywordMatcher
{
    public const int MaximumBufferLength = 256;
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private List<(string Id, string Value)> keywords = [];
    private string buffer = "";
    private DateTimeOffset? lastInputAt;

    public bool HasKeywords => keywords.Count > 0;

    public void Update(IEnumerable<Snippet> snippets)
    {
        keywords = snippets.Where(s => s.Enabled && !string.IsNullOrWhiteSpace(s.Keyword))
            .Select(s => (s.Id, Value: s.Keyword!.Trim()))
            .Where(k => k.Value.Length <= MaximumBufferLength)
            .OrderByDescending(k => k.Value.Length).ThenBy(k => k.Id, StringComparer.Ordinal).ToList();
        Reset();
    }

    public KeywordMatch? Type(string text, DateTimeOffset now)
    {
        Expire(now);
        buffer += text;
        if (buffer.Length > MaximumBufferLength) buffer = buffer[^MaximumBufferLength..];
        foreach (var (id, value) in keywords)
        {
            if (!buffer.EndsWith(value, StringComparison.OrdinalIgnoreCase)) continue;
            Reset();
            return new KeywordMatch(id, value.Length);
        }
        return null;
    }

    public void DeleteBackward(DateTimeOffset now)
    {
        Expire(now);
        if (buffer.Length > 0) buffer = buffer[..^1];
    }

    public void Reset() => (buffer, lastInputAt) = ("", null);

    private void Expire(DateTimeOffset now)
    {
        if (now - lastInputAt > Timeout) Reset();
        lastInputAt = now;
    }
}
