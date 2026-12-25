using System.Diagnostics;
using System.Globalization;
using NTCast.Core.Snippets;
using Xunit;

namespace NTCast.Core.Tests;

public class ExpansionLimitTests
{
    private const int Limit = 1_000_000;

    [Theory]
    [InlineData("")] // Writes nothing, so only the number of references can stop it.
    [InlineData("twenty characters.. ")]
    public void NestedSnippetsCannotFreezeTheApp(string leaf)
    {
        // Six levels that each name the next 40 times: 100 million leaves if nothing stopped it.
        var levels = Enumerable.Range(0, 6)
            .Select(i => new Snippet($"f{i}", $"F{i}", i == 5 ? leaf : string.Concat(Enumerable.Repeat($"{{snippet:F{i + 1}}}", 40))))
            .ToList();
        var watch = Stopwatch.StartNew();

        var expansion = Expand(levels[0].Text, levels);

        Assert.True(expansion.Text.Length <= Limit);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"took {watch.Elapsed}");
    }

    [Fact]
    public void TextIsCutAtTheLimitBetweenWholeCharacters()
    {
        var expansion = Expand(new string('a', Limit - 1) + "🙂 more", []);

        Assert.Equal(new string('a', Limit - 1), expansion.Text);
    }

    private static Expansion Expand(string template, IEnumerable<Snippet> others) => SnippetTemplate.Expand(
        new("root", "root", template), others, new ExpansionContext([], "", DateTime.UnixEpoch, CultureInfo.InvariantCulture));
}
