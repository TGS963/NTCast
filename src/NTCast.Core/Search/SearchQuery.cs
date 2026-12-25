namespace NTCast.Core.Search;

/// <summary>What was typed, folded once per search in the two forms that fields compare against.</summary>
/// <param name="Latin">For titles, subtitles, keywords and learned terms.</param>
/// <param name="Typed">For alternate names, aliases and boosts.</param>
public sealed record SearchQuery(SearchText Latin, SearchText Typed)
{
    public static SearchQuery Of(string raw)
    {
        var trimmed = raw.Trim();
        return new SearchQuery(SearchText.Romanized(trimmed), new SearchText(trimmed));
    }

    public bool IsEmpty => Typed.IsEmpty;
}
