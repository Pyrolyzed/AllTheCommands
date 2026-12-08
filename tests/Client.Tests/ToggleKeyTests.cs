using DualMod.AllTheCommands.Client.Ui;
using LocalExile.Client.Sdk.Engine;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class ToggleKeyTests
{
    [Fact]
    public void TextNamesTheBoundChord()
    {
        Assert.Equal("F8", ToggleKey.Text(KeyChord.FromKey(0x77)));
        Assert.Equal("Ctrl+F6", ToggleKey.Text(KeyChord.FromKey(0x75, KeyModifiers.Control)));
        Assert.Null(ToggleKey.Text(KeyChord.None));
        Assert.Null(ToggleKey.Text(null));
    }

    [Fact]
    public void MenuLabelAndHintFollowTheKey()
    {
        Assert.Equal("All The Commands (F9)", ToggleKey.MenuLabel("F9"));
        Assert.Equal("All The Commands", ToggleKey.MenuLabel(null));
        Assert.Equal("F9 - show or hide", ToggleKey.Hint("F9"));
        Assert.Equal("", ToggleKey.Hint(null));
    }

    [Theory]
    [InlineData(false, false, false, true)] // no text box: toggles
    [InlineData(false, true, false, true)]
    [InlineData(true, true, false, false)] // typing in the window's box (or any box): types
    [InlineData(true, true, true, false)]
    [InlineData(true, false, false, false)] // typing in the chat with the window closed: types
    [InlineData(true, false, true, true)] // the hidden box of a closed window kept the focus: opens
    public void ToggleKeyTypesInTextBoxes(bool textFocused, bool windowOpen, bool focusLeftByWindow, bool toggles) =>
        Assert.Equal(toggles, ToggleKey.Toggles(textFocused, windowOpen, focusLeftByWindow));

    [Theory]
    [InlineData(0x1B, false, true, false, true)]
    [InlineData(0x1B, true, true, false, false)] // held: one close per press
    [InlineData(0x1B, false, false, false, false)] // window closed: the game menu
    [InlineData(0x1B, false, true, true, false)] // a dropdown takes it first
    [InlineData(0x77, false, true, false, false)]
    public void EscapeClosesAnOpenWindow(int key, bool repeat, bool open, bool dropdown, bool closes) =>
        Assert.Equal(closes, ToggleKey.EscapeCloses(key, repeat, open, dropdown));
}
