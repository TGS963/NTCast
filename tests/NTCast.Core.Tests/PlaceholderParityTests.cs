// Tinycast's own rows (AGPL-3.0): SnippetsTests+Templates.swift.
using System.Globalization;
using NTCast.Core.Snippets;
using Xunit;

namespace NTCast.Core.Tests;

public class PlaceholderParityTests
{
    [Theory]
    [InlineData("{selectedText}", "a b&c")]
    [InlineData("{SelectedText}", "a b&c")]
    [InlineData("{selectedText | trim | uppercase}", "A B&C")]
    [InlineData("{selectedText offset=1}", "{selectedText offset=1}")]
    [InlineData("{Query}", "hi")]
    [InlineData("{argument name=\u201CSay \"hi\"\u201D default=x}", "x")]
    public void Aliases(string template, string expected) =>
        Assert.Equal(expected, Expand(template, selection: "a b&c", arguments: new() { ["Argument"] = "hi" }).Text);

    [Theory]
    [InlineData("percent-encode", "a b/c?d&e=f~g-h", "a%20b%2Fc%3Fd%26e%3Df~g-h")]
    [InlineData("json-stringify", "a\"b\\c\nd", "a\\\"b\\\\c\\nd")]
    public void EncodingModifiers(string modifier, string typed, string expected) =>
        Assert.Equal(expected, Expand($"{{argument name=\"V\" | {modifier}}}", arguments: new() { ["V"] = typed }).Text);

    [Fact]
    public void EveryUuidIsNew()
    {
        var made = 0;
        var context = Context("") with { MakeUuid = () => $"uuid-{++made}" };

        Assert.Equal("uuid-1|uuid-2", SnippetTemplate.Expand(new("r", "r", "{uuid}|{uuid}"), [], context).Text);
    }

    [Theory]
    [InlineData("{argument name=\"Tone\" options=\"happy, sad, professional\"}", "Tone", "happy,sad,professional")]
    [InlineData("{argument options=\u201Ca@x.dev, b@x.dev\u201D}", "Argument", "a@x.dev,b@x.dev")]
    [InlineData("{argument name=\"Repository\"}", "Repository", "")]
    public void MissingArgumentsCarryTheirOptions(string template, string name, string options)
    {
        var missing = Assert.Single(Expand(template).Missing);

        Assert.Equal(name, missing.Name);
        Assert.Equal(options, string.Join(",", missing.Options));
    }

    [Fact]
    public void ASnippetCanBeNamedByParameter() =>
        Assert.Equal("nested", Expand("{snippet name=\"Child\"}", others: [new("c", "Child", "nested")]).Text);

    [Fact]
    public void NestingStopsAtFiveLevels()
    {
        var chain = Enumerable.Range(0, 7)
            .Select(i => new Snippet($"d{i}", $"S{i}", i == 6 ? "End" : $"{{snippet:S{i + 1}}}"))
            .ToList();

        Assert.Equal("{snippet:S6}", Expand(chain[0].Text, others: chain.Skip(1)).Text);
    }

    [Fact]
    public void NestedArgumentsAreAskedForInReadingOrderOnce()
    {
        var child = new Snippet("n", "N", "{argument name=\"Nested\"}|{argument name=\"Root\"}");

        var expansion = Expand("{argument name=\"Root\"}|{snippet:N}|{argument name=\"Last\"}", others: [child]);

        Assert.Equal(["Root", "Nested", "Last"], expansion.Missing.Select(m => m.Name));
    }

    private static ExpansionContext Context(string selection) =>
        new([], selection, new DateTime(2026, 7, 24, 13, 5, 0), CultureInfo.GetCultureInfo("en-US"));

    private static Expansion Expand(string template, string selection = "", Dictionary<string, string>? arguments = null,
        IEnumerable<Snippet>? others = null) =>
        SnippetTemplate.Expand(new("root", "root", template), others ?? [], Context(selection), arguments);
}
