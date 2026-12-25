// Tinycast's own rows (AGPL-3.0): SnippetsTests+Keywords.swift.
using NTCast.Core.Snippets;
using Xunit;

namespace NTCast.Core.Tests;

public class KeywordParityTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;

    [Fact]
    public void TheLongestKeywordWins() => Assert.Equal("long", Matcher().Type("abc", Now)?.SnippetId);

    [Fact]
    public void ATieGoesToTheFirstIdWhateverTheCase() => Assert.Equal("a-dup", Matcher().Type("!DuP", Now)?.SnippetId);

    [Fact]
    public void SpacesAroundAKeywordAreNotDeleted() => Assert.Equal(new KeywordMatch("trim", 5), Matcher().Type("!trim", Now));

    [Fact]
    public void APauseForgetsWhatWasTyped()
    {
        var matcher = Matcher();
        matcher.Type("a", Now);

        Assert.Equal("short", matcher.Type("bc", Now.AddSeconds(16))?.SnippetId);
    }

    [Fact]
    public void BackspaceCorrectsATypo()
    {
        var matcher = Matcher();
        matcher.Type("!dux", Now);
        matcher.DeleteBackward(Now);

        Assert.Equal("a-dup", matcher.Type("p", Now)?.SnippetId);
    }

    private static KeywordMatcher Matcher()
    {
        var matcher = new KeywordMatcher();
        matcher.Update([new("short", "n", "", "bc"), new("long", "n", "", "abc"), new("z-dup", "n", "", "!dup"),
            new("a-dup", "n", "", "!DUP"), new("trim", "n", "", "  !trim  "), new("big", "n", "", new string('x', 257))]);
        return matcher;
    }
}
