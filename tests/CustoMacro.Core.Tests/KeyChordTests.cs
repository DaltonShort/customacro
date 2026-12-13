using CustoMacro.Core.Input;

namespace CustoMacro.Core.Tests;

public class KeyChordTests
{
    [Theory]
    [InlineData("Ctrl+Shift+F1", Modifiers.Ctrl | Modifiers.Shift, Key.F1)]
    [InlineData("ctrl + a", Modifiers.Ctrl, Key.A)]
    [InlineData("Alt+1", Modifiers.Alt, Key.D1)]
    [InlineData("Win+Space", Modifiers.Win, Key.Space)]
    [InlineData("Esc", Modifiers.None, Key.Escape)]
    [InlineData("Control+Shift+Alt+Win+Delete", Modifiers.Ctrl | Modifiers.Shift | Modifiers.Alt | Modifiers.Win, Key.Delete)]
    [InlineData("Shift+NumPad5", Modifiers.Shift, Key.NumPad5)]
    public void Parse_ReadsModifiersAndKey(string text, Modifiers modifiers, Key key)
    {
        var chord = KeyChord.Parse(text);
        Assert.Equal(modifiers, chord.Modifiers);
        Assert.Equal(key, chord.Key);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Shift")]
    [InlineData("A+B")]
    [InlineData("Ctrl+NotAKey")]
    public void TryParse_RejectsInvalid(string text)
    {
        Assert.False(KeyChord.TryParse(text, out _));
        Assert.Throws<FormatException>(() => KeyChord.Parse(text));
    }

    [Fact]
    public void ToString_UsesCanonicalOrderAndNames()
    {
        var chord = new KeyChord(Modifiers.Win | Modifiers.Alt | Modifiers.Shift | Modifiers.Ctrl, Key.D1);
        Assert.Equal("Ctrl+Shift+Alt+Win+1", chord.ToString());
        Assert.Equal("Esc", new KeyChord(Modifiers.None, Key.Escape).ToString());
    }

    [Theory]
    [InlineData("Ctrl+Shift+F12")]
    [InlineData("A")]
    [InlineData("Alt+Left")]
    [InlineData("Ctrl+NumPad0")]
    public void ToString_RoundTripsThroughParse(string text)
    {
        Assert.Equal(text, KeyChord.Parse(text).ToString());
    }

    [Fact]
    public void ChordKeyCannotBeAModifier()
    {
        Assert.Throws<ArgumentException>(() => new KeyChord(Modifiers.Ctrl, Key.LeftShift));
    }

    [Theory]
    [InlineData(Key.LeftCtrl, Modifiers.Ctrl)]
    [InlineData(Key.RightCtrl, Modifiers.Ctrl)]
    [InlineData(Key.Control, Modifiers.Ctrl)]
    [InlineData(Key.LeftShift, Modifiers.Shift)]
    [InlineData(Key.RightAlt, Modifiers.Alt)]
    [InlineData(Key.LeftWin, Modifiers.Win)]
    [InlineData(Key.A, Modifiers.None)]
    public void KeyInfo_ModifierOf(Key key, Modifiers expected)
    {
        Assert.Equal(expected, KeyInfo.ModifierOf(key));
        Assert.Equal(expected != Modifiers.None, KeyInfo.IsModifier(key));
    }

    [Fact]
    public void KeyInfo_UnnamedVirtualKeys_RoundTrip()
    {
        var browserBack = (Key)0xA6;
        Assert.Equal("VK_A6", KeyInfo.GetName(browserBack));
        Assert.True(KeyInfo.TryParse("VK_A6", out var parsed));
        Assert.Equal(browserBack, parsed);
        Assert.Equal(new KeyChord(Modifiers.Ctrl, browserBack), KeyChord.Parse(new KeyChord(Modifiers.Ctrl, browserBack).ToString()));
    }

    [Theory]
    [InlineData("VK_00")]
    [InlineData("VK_100")]
    [InlineData("VK_ZZ")]
    public void KeyInfo_RejectsOutOfRangeVirtualKeys(string text) => Assert.False(KeyInfo.TryParse(text, out _));
}
