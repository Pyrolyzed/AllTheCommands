using DualMod.AllTheCommands.Client.GmCommands;
using DualMod.AllTheCommands.Client.Ui;
using DualMod.AllTheCommands.Shared;
using Xunit;

namespace AllTheCommands.Client.Tests;

/// <summary>What fills the GM Commands tab around the parameters: the console, its room and the quick list.</summary>
public sealed class CommandPanelTests
{
    private static CommandEntry Entry(string name) => CommandCatalog.Describe(new CommandInfo(name, "/" + name, []));

    [Fact]
    public void Console_shows_the_newest_lines_oldest_first()
    {
        var log = new ConsoleLog();
        log.Add("/gold 5", ["Gold: 5"], true);
        log.Add("/level 900", ["Level 1-100 only"], false);
        Assert.Equal([ConsoleLineKind.Command, ConsoleLineKind.Reply, ConsoleLineKind.Command, ConsoleLineKind.Error],
            log.Tail(10, 40).Select(l => l.Kind));
        Assert.Equal(["> /level 900", "Level 1-100 only"], log.Tail(2, 40).Select(l => l.Text));
    }

    [Fact]
    public void Console_wraps_long_replies_and_keeps_a_bounded_history()
    {
        var log = new ConsoleLog();
        log.Add("/x", ["one two three four"], true);
        Assert.Equal(["> /x", "one two", "three four"], log.Tail(10, 10).Select(l => l.Text));
        for (int i = 0; i < 500; i++) log.Add($"/x {i}", ["ok"], true);
        Assert.Equal(ConsoleLog.Kept, log.Tail(10_000, 40).Count);
        Assert.Equal("> /x 499", log.Tail(2, 40)[0].Text);
    }

    [Fact]
    public void Console_takes_the_room_the_parameters_leave()
    {
        int last = int.MaxValue;
        for (int rows = 0; rows <= CommandDetailView.SlotCount; rows++)
        {
            float end = ConsoleRoom.ParamsTop + rows * ConsoleRoom.ParamPitch;
            int lines = ConsoleRoom.Lines(end);
            Assert.InRange(lines, 3, ConsoleRoom.MaxLines);
            Assert.True(lines <= last && ConsoleRoom.CaptionTop(lines) >= end, $"{rows} parameters: the console covers them");
            last = lines;
        }
        Assert.Equal(ConsoleRoom.MaxLines, ConsoleRoom.Lines(ConsoleRoom.ParamsTop));
        Assert.True(ConsoleRoom.Lines(ConsoleRoom.TallContentEnd) >= 3); // the roll editor and the JSON preview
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
}
