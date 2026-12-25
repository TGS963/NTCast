// Most cases are Tinycast's own (AGPL-3.0): SnippetsTests+Templates.swift and +Keywords.swift.
using System.Globalization;
using NTCast.Core.Snippets;
using Xunit;

namespace NTCast.Core.Tests;

public class SnippetTests
{
    private static readonly ExpansionContext Context = new(["  newest  ", "older", "oldest"], "Picked",
        new DateTime(2026, 7, 24, 13, 5, 0), CultureInfo.GetCultureInfo("en-US"));

    private static Snippet S(string text, string id = "root", string? name = null, string? keyword = null, bool enabled = true) =>
        new(id, name ?? id, text, keyword, enabled);
    private static string Expand(string text, params Snippet[] others) => SnippetTemplate.Expand(S(text), others, Context).Text;

    [Theory]
    [InlineData("{day}", "Friday")] [InlineData("{day offset=-3d}", "Tuesday")]
    [InlineData("{date offset=\"-1d\" format=\"yyyy-MM-dd\"}", "2026-07-23")] [InlineData("{date format=MMMM d, yyyy}", "July 24, 2026")]
    [InlineData("{date format=MMM d offset=+1d}", "Jul 25")] [InlineData("{date offset=+1d format=MMM d}", "Jul 25")]
    [InlineData("{date offset=\"+2y +5M\" format=yyyy-MM-dd}", "2028-12-24")] [InlineData("{date format=\"yyyy|MM\"}", "2026|07")]
    [InlineData("{date format=\u201Cyyyy|MM\u201D}", "2026|07")] [InlineData("{time format=\"h:mm a\"}", "1:05 PM")]
    [InlineData("{date format=\"EEEE 'at' HH:mm\"}", "Friday at 13:05")] [InlineData("{date}", "7/24/2026")]
    [InlineData("{clipboard offset=1}|{clipboard offset=2}", "older|oldest")] [InlineData("{clipboard offset=9}", "")]
    [InlineData("{selection | uppercase}|{selection | lowercase}", "PICKED|picked")] [InlineData("{clipboard | trim | uppercase}", "NEWEST")]
    [InlineData("{clipboard | raw}", "  newest  ")] [InlineData("struct { a: {day} }", "struct { a: Friday }")] [InlineData("open { only", "open { only")]
    public void Placeholders(string template, string expected) => Assert.Equal(expected, Expand(template));

    [Theory]
    [InlineData("{date offset=\"+1w\"}")] [InlineData("{date offset=\"d\"}")] [InlineData("{date format=\"yyyy\" locale=\"fr-FR\"}")]
    [InlineData("{date format=}")] [InlineData("{clipboard offset=-1}")] [InlineData("{clipboard | shout}")] [InlineData("{cursor | uppercase}")]
    [InlineData("{argument name=\"Tone\" options=\", \"}")] [InlineData("{weather}")] [InlineData("{date style=\"long\"}")]
    [InlineData("{date offset=\"+1d\" offset=\"+2d\"}")] [InlineData("{date format=\"yyyy}")] [InlineData("{uuid offset=1}")]
    [InlineData("{date offset=+99999999d}")] [InlineData("{}")]
    public void AnythingInvalidStaysAsTyped(string template) => Assert.Equal(template, Expand(template));

    [Fact]
    public void ArgumentsAreAskedForThenFilledWithoutReExpansion()
    {
        var snippet = S("{argument name=\"First\"}|{argument}|{argument name=\"First\"}|{argument name=\"Tone\" default=\"happy\"}");
        var missing = SnippetTemplate.Expand(snippet, [], Context);
        Assert.Equal(["First", "Argument"], missing.Missing.Select(m => m.Name));
        var filled = SnippetTemplate.Expand(snippet, [], Context, new Dictionary<string, string> { ["First"] = "{clipboard}", ["Argument"] = "{cursor}" });
        Assert.Equal("{clipboard}|{cursor}|{clipboard}|happy", filled.Text);
        Assert.Null(filled.CursorFromEnd);
    }

    [Fact]
    public void ReferencesNestSafely()
    {
        Assert.Equal("A|K|{snippet:missing}", Expand("{snippet:cHiLd}|{snippet:!kEy}|{snippet:missing}",
            S("Z", "z", "Child"), S("K", "k", "Other", "!Key"), S("A", "a", "Child", "!CHILD")));
        Assert.Equal("{snippet:Off}", Expand("{snippet:Off}", S("Secret", "off", "Off", enabled: false)));
        Snippet a = S("{snippet:B}", "a", "A"), b = S("{snippet:A}", "b", "B");
        Assert.Equal("{snippet:A}", SnippetTemplate.Expand(a, [a, b], Context).Text);
    }

    [Fact]
    public void TheCursorCountsWholeCharacters()
    {
        var child = S("👨‍👩‍👧‍👦{cursor}é{cursor}", "child", "Child");
        var result = SnippetTemplate.Expand(S("🙂{snippet:Child}終{cursor}"), [child], Context);
        Assert.Equal("🙂👨‍👩‍👧‍👦é終", result.Text);
        Assert.Equal(2, result.CursorFromEnd);
    }

    [Fact]
    public void KeywordsMatchWhatWasJustTyped()
    {
        var now = DateTimeOffset.UnixEpoch;
        var matcher = new KeywordMatcher();
        matcher.Update([S("a", "short", keyword: "sig"), S("b", "long", keyword: "!sig"), S("c", "off", keyword: "zzz", enabled: false)]);
        KeywordMatch? TypeAll(string text) => text.Select(c => matcher.Type(c.ToString(), now)).Aggregate((KeywordMatch?)null, (found, m) => m ?? found);

        Assert.Equal(new KeywordMatch("long", 4), TypeAll("hello !SIG"));
        Assert.Null(matcher.Type("g", now)); // The buffer is cleared by a match.
        TypeAll("six");
        matcher.DeleteBackward(now);
        Assert.Equal("short", matcher.Type("g", now)?.SnippetId);
        TypeAll("si");
        matcher.Reset();
        Assert.Null(matcher.Type("g", now));
        TypeAll("si");
        Assert.Null(matcher.Type("g", now.AddSeconds(16)));
        Assert.Null(TypeAll("zzz"));
    }
}
