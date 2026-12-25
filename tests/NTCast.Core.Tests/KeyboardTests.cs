using NTCast.Core.Snippets;
using Xunit;

namespace NTCast.Core.Tests;

public class KeyboardTests
{
    [Theory]
    [InlineData('\'', "e", "é")] [InlineData('\'', "E", "É")] [InlineData('\'', "c", "ç")] [InlineData('"', "u", "ü")]
    [InlineData('`', "a", "à")] [InlineData('^', "o", "ô")] [InlineData('~', "n", "ñ")] [InlineData('\u00B4', "n", "ń")]
    [InlineData('\u02C7', "s", "š")] [InlineData('\u00A8', "i", "ï")]
    public void AnAccentJoinsTheNextLetter(char accent, string letter, string expected)
    {
        var composer = new DeadKeyComposer();
        Assert.Equal("", composer.Accent(accent));
        Assert.True(composer.IsWaiting);
        Assert.Equal(expected, composer.Text(letter));
        Assert.False(composer.IsWaiting);
    }

    [Theory]
    [InlineData('\'', " ", "'")] [InlineData('~', " ", "~")] [InlineData('\'', "t", "'t")] [InlineData('"', "h", "\"h")]
    [InlineData('\'', ";", "';")] [InlineData('^', "1", "^1")] [InlineData('~', "e", "~e")]
    public void SpaceGivesTheAccentAndOtherPairsStayApart(char accent, string typed, string expected)
    {
        var composer = new DeadKeyComposer();
        composer.Accent(accent);
        Assert.Equal(expected, composer.Text(typed));
    }

    [Fact]
    public void TwoAccentsArePrintedAndResetForgetsOne()
    {
        var composer = new DeadKeyComposer();
        composer.Accent('^');
        Assert.Equal("^^", composer.Accent('^'));
        Assert.Equal("e", composer.Text("e"));
        composer.Accent('^');
        composer.Reset();
        Assert.Equal("e", composer.Text("e"));
    }

    [Fact]
    public void ModifiersAreToldApartFromOtherKeys()
    {
        Assert.All(new uint[] { 0x10, 0x11, 0x12, 0x14, 0x5B, 0x5C, 0xA0, 0xA2, 0xA4, 0xA5 }, key => Assert.True(ModifierKeys.IsModifier(key)));
        Assert.All(new uint[] { 0x08, 0x20, 0x41, 0x9F, 0xA6 }, key => Assert.False(ModifierKeys.IsModifier(key)));
    }

    [Fact]
    public void AltGrAloneDoesNotClearWhatWasTyped()
    {
        Assert.True(ModifierKeys.KeepsTypedText(0xA2, controlIsDown: false)); // AltGr starts with left Control.
        Assert.True(ModifierKeys.KeepsTypedText(0xA5, controlIsDown: true));
        Assert.False(ModifierKeys.KeepsTypedText(0xA5, controlIsDown: false));
        Assert.False(ModifierKeys.KeepsTypedText(0xA4, controlIsDown: true));
        Assert.False(ModifierKeys.KeepsTypedText(0x5B, controlIsDown: false));
    }
}
