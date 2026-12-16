using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class TextFitTests
{
    [Fact]
    public void FitLine_keeps_a_text_that_fits_by_its_own_letters_and_cuts_a_longer_one()
    {
        Assert.Equal("/item_mods", TextFit.FitLine("/item_mods", 124f, TextFit.Small));
        Assert.Equal(TextFit.Fit("/add_passive_points", 124f, TextFit.Small), TextFit.FitLine("/add_passive_points", 124f, TextFit.Small));
    }

    [Fact]
    public void In_the_narrow_window_a_command_row_shows_its_whole_command()
    {
        const string Title = "Show Held Item Mods", Command = "/item_mods";
        // A compact list row: 432 wide, 16 in from both edges.
        var (_, note) = ScrollingList.NoteRoom(400f, TextFit.Width(Title, TextFit.Normal) + 8f, TextFit.Width(Command, TextFit.Small) + 8f);
        Assert.Equal(Command, TextFit.FitLine(Command, note, TextFit.Small));
    }

    [Fact]
    public void Width_counts_narrow_letters_as_narrower_but_not_below_the_measured_average()
    {
        Assert.Equal(4 * TextFit.Normal, TextFit.Width("name", TextFit.Normal));
        Assert.True(TextFit.Width("[rarity]", TextFit.Normal) < 7f * TextFit.Normal);
        // Measured in game: Fonts.Normal fits at most 52 characters of running text in 660 units.
        const string Text = "Puts an item into the inventory by base type, Id, name or unique name.";
        Assert.True(TextFit.Width(Text, TextFit.Normal) >= Text.Length * 660f / 52f);
    }

    /// <summary>2.7.0 gave "God Mode" 124 units in a list row and the game wrapped it.</summary>
    [Fact]
    public void A_capital_M_counts_as_wide() => Assert.True(TextFit.Width("God Mode", TextFit.Normal) + 20f > 135f);

    [Fact]
    public void ShortTextIsKept() => Assert.Equal("type to search", TextFit.Fit("type to search", 20));

    [Fact]
    public void LongTextIsCutWithEllipsis()
    {
        string fitted = TextFit.Fit("[passives] [sockets] [theme] [mods]", 17);
        Assert.Equal(17, fitted.Length);
        Assert.EndsWith("...", fitted);
    }

    [Fact]
    public void LineBreaksBecomeSpaces() => Assert.Equal("a b", TextFit.Fit("a\nb", 10));

    [Fact]
    public void EmptyStaysEmpty() => Assert.Equal(string.Empty, TextFit.Fit(null, 10));

    [Fact]
    public void WidthBecomesCharacterCount() => Assert.Equal(16, TextFit.Chars(200f, TextFit.Small));

    [Fact]
    public void Wrap_breaks_at_spaces_and_cuts_long_words()
    {
        Assert.Equal(["Adds 10 to 20", "Physical Damage"], TextFit.Wrap("Adds 10 to 20 Physical Damage", 15));
        Assert.Equal(["abcdef", "ghij"], TextFit.Wrap("abcdefghij", 6));
        Assert.Empty(TextFit.Wrap("  ", 10));
    }

    [Fact]
    public void Wrapped_list_entry_keeps_every_word_and_indents_continuations()
    {
        string text = "32% increased Life Reservation Efficiency of Skills";
        Assert.Equal([text], ScrollingList.Lines(text, 20, wrap: false));
        var lines = ScrollingList.Lines(text, 20, wrap: true);
        Assert.True(lines.Count > 1);
        Assert.All(lines, l => Assert.True(l.Length <= 20));
        Assert.All(lines.Skip(1), l => Assert.StartsWith("   ", l));
        Assert.Equal(text, string.Join(" ", lines.Select(l => l.Trim())));
        Assert.Equal(["short"], ScrollingList.Lines("short", 20, wrap: true));
    }

    [Fact]
    public void WrapKeepsToMaxLinesEndingInEllipsis()
    {
        IReadOnlyList<string> lines = TextFit.Wrap(new string('x', 50), 10, 3);
        Assert.Equal(3, lines.Count);
        Assert.Equal("xxxxxxxxxx", lines[0]);
        Assert.Equal("xxxxxxx...", lines[2]);
        Assert.Equal(["abcd", "efgh"], TextFit.Wrap("abcdefgh", 4, 2));
    }
}
