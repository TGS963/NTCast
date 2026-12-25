using System.Globalization;
using NTCast.Core.Snippets;
using Xunit;

namespace NTCast.Core.Tests;

public class SelectionTests
{
    [Theory]
    [InlineData("{selection}", true)]
    [InlineData("{selectedText}", true)]
    [InlineData("{ selection }", true)]
    [InlineData("{selectedText | trim}", true)]
    [InlineData("{snippet:Uses}", true)]
    [InlineData("{snippet name=\"Uses\"}", true)]
    [InlineData("{snippet:Plain}", false)]
    [InlineData("{snippet:Missing}", false)]
    [InlineData("{clipboard} {date}", false)]
    [InlineData("{selection | shout}", false)]
    [InlineData("{selection offset=1}", false)]
    [InlineData("{argument default={selection}}", false)]
    public void OnlyAPlaceholderThatWasReachedReadsTheSelection(string template, bool reads)
    {
        Snippet[] others = [new("u", "Uses", "<{selection}>"), new("p", "Plain", "plain")];
        var context = new ExpansionContext([], "", DateTime.UnixEpoch, CultureInfo.InvariantCulture);

        Assert.Equal(reads, SnippetTemplate.Expand(new("r", "r", template), others, context).ReadsSelection);
    }
}
