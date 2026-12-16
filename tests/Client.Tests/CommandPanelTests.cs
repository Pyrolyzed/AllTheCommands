using DualMod.AllTheCommands.Client.GmCommands;
using DualMod.AllTheCommands.Client.Ui;
using DualMod.AllTheCommands.Shared;
using Xunit;

namespace AllTheCommands.Client.Tests;

/// <summary>What fills the GM Commands tab around the parameters: the console, its room and the quick list.</summary>
public sealed class CommandPanelTests
{
    private static CommandEntry Entry(string name) => CommandCatalog.Describe(new CommandInfo(name, "/" + name, []));

    public static TheoryData<string> Layouts => new("Wide", "Compact");

    /// <summary>Every command the catalog dresses fits above the Execute button, in both window widths.</summary>
    [Theory]
    [InlineData(0, 0, -1, 0, false)]
    [InlineData(3, 6, -1, 0, false)]
    [InlineData(2, 1, 10, 0, false)]
    [InlineData(3, 3, -1, 5, false)]
    [InlineData(3, 1, -1, 0, true)]
    public void The_command_flows_from_its_description_to_the_result(int description, int parameters, int rolls, int warnings, bool tall)
    {
        DetailFlow flow = DetailFlow.Lay(description, parameters, rolls, warnings, tall);
        Assert.True(flow.Parameters >= DetailFlow.DescriptionTop + description * DetailFlow.DescriptionLine);
        Assert.True(flow.Warning >= flow.Parameters + parameters * DetailFlow.ParameterPitch);
        Assert.True(flow.Preview > flow.Warning + warnings * DetailFlow.WarningLine);
        // The result bar sits right under the line, as one block.
        Assert.Equal(flow.Preview + (tall ? DetailFlow.TallPreview : DetailFlow.Well), flow.Result);
        Assert.True(flow.Result + DetailFlow.Bar <= DetailFlow.ExecuteTop, $"the result ends at {flow.Result + DetailFlow.Bar}");
    }

    [Fact]
    public void A_command_without_parameters_has_its_preview_under_the_description() =>
        Assert.True(DetailFlow.Lay(1, 0, -1, 0, false).Preview < DetailFlow.Lay(1, 1, -1, 0, false).Preview - DetailFlow.ParameterPitch);

    [Fact]
    public void Preview_pieces_tell_required_from_optional_and_read_as_the_line_sent()
    {
        CommandEntry item = Entry("item");
        string[] values = ["Death's Door", "1", "", "max"];
        var pieces = CommandLineBuilder.Pieces(item, values);
        Assert.Equal([new("/item", UsagePartKind.Command), new("Death's Door", UsagePartKind.Required),
            new("1", UsagePartKind.Optional), new UsagePart("max", UsagePartKind.Optional)], pieces);
        Assert.Equal(CommandLineBuilder.ChatLine(item, CommandLineBuilder.Build(item, values).Arguments!), string.Join(' ', pieces.Select(p => p.Text)));
    }

    [Fact]
    public void Preview_pieces_of_an_unfinished_line_end_with_what_is_missing() =>
        Assert.Equal([new("/item", UsagePartKind.Command), new UsagePart("Item is required.", UsagePartKind.Text)],
            CommandLineBuilder.Pieces(Entry("item"), ["", "", "", ""]));

    [Fact]
    public void An_optional_choice_says_so_under_its_name() => Assert.Equal("optional", Entry("item").Params.Single(p => p.Label == "Rarity").Hint);

    [Fact]
    public void A_usage_too_long_for_its_box_is_written_from_the_parameters()
    {
        CommandEntry item = CommandCatalog.Describe(new CommandInfo("item", "/item <BaseItemTypes row, Id, name or unique> [count] [magic|rare] [max]", []));
        Assert.Equal("/item <item> [count] [rarity] [rolls]", UsageText.Shown(item, 60));
        Assert.Equal(item.ShortUsage, UsageText.Shown(item, 200));
    }

    [Fact]
    public void Categories_are_open_until_they_are_closed()
    {
        CommandEntry[] entries = [Entry("item"), Entry("gem"), Entry("level")];
        Assert.Equal(5, CommandRows.Grouped(entries, new HashSet<string>(), openAll: false).Count);
        Assert.Equal(3, CommandRows.Grouped(entries, new HashSet<string> { entries[0].Category }, openAll: false).Count);
        Assert.Equal(5, CommandRows.Grouped(entries, new HashSet<string> { entries[0].Category }, openAll: true).Count);
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void Pager_is_centred_around_the_pages_it_shows(string name)
    {
        WindowLayout at = name == "Wide" ? WindowLayout.Wide : WindowLayout.Compact;
        foreach (PagerPlace place in new[] { at.CommandPager, at.SuggestionPager })
            for (int pages = 2; pages <= PagerView.Buttons; pages++)
            {
                float[] lefts = [.. Enumerable.Range(0, pages + 2).Select(i => place.Left(i, pages + 2))];
                Assert.True(lefts[0] >= place.X - 0.01f);
                Assert.Equal(lefts[0] - place.X, place.X + place.Width - (lefts[^1] + place.Each), 2);
                Assert.All(lefts.Zip(lefts.Skip(1)), p => Assert.Equal(place.Each + PagerPlace.Gap, p.Second - p.First, 2));
            }
    }

    [Fact]
    public void Switch_is_as_wide_as_its_options_need_and_never_wider_than_its_room()
    {
        float two = SegmentedSwitch.WidthFor(["Random", "Best possible"], 800f), three = SegmentedSwitch.WidthFor(["As generated", "Magic", "Rare"], 800f);
        Assert.InRange(two, 13 * TextFit.SmallCaps * 2, 500f);
        Assert.InRange(three, 12 * TextFit.SmallCaps * 3, 650f);
        Assert.Equal(300f, SegmentedSwitch.WidthFor(["As generated", "Magic", "Rare"], 300f));
    }

    [Fact]
    public void Row_text_comes_before_its_note()
    {
        Assert.Equal((100f, 400f), ScrollingList.NoteRoom(500f, 100f, 60f)); // both fit
        Assert.Equal((380f, 120f), ScrollingList.NoteRoom(500f, 380f, 240f)); // the note is cut
        Assert.Equal((500f, 0f), ScrollingList.NoteRoom(500f, 480f, 240f)); // no room worth a note
    }

    [Fact]
    public void Recent_commands_are_newest_first_without_repeats()
    {
        var recent = new RecentCommands();
        recent.Add("gold", "/gold 5", ["5"]);
        recent.Add("level", "/level 9", ["9"]);
        recent.Add("gold", "/gold 5", ["5"]);
        Assert.Equal(["/gold 5", "/level 9"], recent.All.Select(r => r.Line));
        for (int i = 0; i < 30; i++) recent.Add("gold", $"/gold {i}", [$"{i}"]);
        Assert.Equal(RecentCommands.Kept, recent.All.Count);
    }

    [Fact]
    public void Quick_list_has_recent_commands_then_others_of_the_category()
    {
        CommandEntry item = Entry("item"), gem = Entry("gem"), level = Entry("level");
        Assert.Equal(item.Category, gem.Category);
        Assert.NotEqual(item.Category, level.Category);
        var recent = new RecentCommands();
        recent.Add("level", "/level 9", ["9"]);
        recent.Add("gone", "/gone", []); // its mod was turned off

        var rows = QuickRows.Build(recent.All, [item, gem, level], item);
        Assert.Equal(["Recent", "/level 9", "More in " + item.Category, gem.Title], rows.Select(r => r.Text));
        Assert.Equal([null, level, null, gem], rows.Select(r => r.Entry));
        Assert.Equal(["9"], rows[1].Values!);
        Assert.Null(rows[3].Values);
    }

    [Fact]
    public void Quick_list_without_a_command_or_history_lists_every_category_once()
    {
        CommandEntry item = Entry("item"), level = Entry("level");
        Assert.Empty(QuickRows.Build([], [], null));
        Assert.Equal([item.Title, level.Title], QuickRows.Build([], [item, level], null).Where(r => r.Entry is not null).Select(r => r.Text));
    }

    /// <summary>Between the preview and Execute a short command left half the panel empty: the server's replies fill it.</summary>
    [Fact]
    public void Replies_fill_the_room_down_to_execute_and_give_way_to_a_long_command()
    {
        DetailFlow gold = DetailFlow.Lay(1, 1, -1, 0, false);
        RepliesPlace quiet = gold.Replies(result: false, execute: true), answered = gold.Replies(result: true, execute: true);
        Assert.Equal(DetailFlow.ExecuteTop - DetailFlow.RepliesGap, quiet.Well + quiet.Height);
        Assert.Equal(quiet.Well + quiet.Height, answered.Well + answered.Height);
        Assert.True(answered.Title >= gold.Result + DetailFlow.Bar);
        Assert.InRange(quiet.Lines, 10, DetailFlow.ReplyLines);
        Assert.Equal(0, DetailFlow.Lay(3, 6, -1, 0, false).Replies(result: true, execute: true).Lines);
        Assert.Equal(0, DetailFlow.Lay(3, 1, -1, 0, true).Replies(result: false, execute: true).Lines);
        Assert.True(DetailFlow.Lay(1, 0, -1, 0, false).Replies(result: false, execute: false).Lines <= DetailFlow.ReplyLines);
    }

    [Fact]
    public void Replies_are_newest_first_wrapped_and_cut_to_the_room()
    {
        var log = new ReplyLog();
        log.Add("/gold 5", true, ["Added 5 gold."]);
        log.Add("/nope", false, ["Unknown command."]);
        Assert.Equal([("/nope", ReplyKind.Command), ("Unknown command.", ReplyKind.Failed), ("/gold 5", ReplyKind.Command), ("Added 5 gold.", ReplyKind.Done)],
            log.Lines(10, 40));
        Assert.Equal(2, log.Lines(3, 40).Count); // no room for /gold 5's reply
        Assert.Equal(["/nope", "Unknown", "command."], log.Lines(3, 10).Select(l => l.Text));
        for (int i = 0; i < 50; i++) log.Add($"/gold {i}", true, ["ok"]);
        Assert.Equal(ReplyLog.Kept * 2, log.Lines(1000, 40).Count);
    }

    [Fact]
    public void Tabs_stand_side_by_side_as_wide_as_their_names()
    {
        string[] titles = ["GM Commands", "Item Creator", "Smart Atlas", "Vaalforged Drop"];
        var places = TabStrip.Lay(titles, 1924f);
        Assert.Equal(titles.Length, places.Count);
        Assert.All(titles.Zip(places), p => Assert.True(p.Second.Width >= TextFit.LineWidth(p.First, "NormalSC")));
        Assert.All(places.Zip(places.Skip(1)), p => Assert.Equal(p.First.X + p.First.Width + TabStrip.Gap, p.Second.X));
        // Too many for the strip: narrower, all still inside it.
        var many = TabStrip.Lay([.. Enumerable.Repeat("Vaalforged Drop", TabStrip.Most)], 1924f);
        Assert.True(many[^1].X + many[^1].Width <= 1924f);
    }
}
