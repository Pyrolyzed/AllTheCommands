using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using DualMod.AllTheCommands.Client.GmCommands;
using DualMod.AllTheCommands.Client.Ui;
using DualMod.AllTheCommands.Shared;
using Xunit;

namespace AllTheCommands.Client.Tests;

/// <summary>Holds the .ui files (tools/gen_ui.py) to the sizes the code uses, and every control inside its parent.</summary>
public sealed partial class WindowLayoutTests
{
    private sealed record Box(string Id, float X, float Y, float Width, float Height, Box? Parent, string Font = "", string Text = "");

    public static TheoryData<string> Layouts => new("Wide", "Compact");

    private static WindowLayout Layout(string name) => name == "Wide" ? WindowLayout.Wide : WindowLayout.Compact;

    [GeneratedRegex(@"^(\w+) = (.+);$")]
    private static partial Regex Property();

    private static string Client([CallerFilePath] string here = "") =>
        Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "client");

    private static List<Box> Read(string uiPath)
    {
        var boxes = new List<Box>();
        var open = new Stack<Dictionary<string, string>>();
        var parents = new Stack<Box?>();
        parents.Push(null);
        bool pushed = true;

        void Flush()
        {
            if (pushed) return;
            pushed = true;
            Dictionary<string, string> p = open.Peek();
            float[] Pair(string key) => p.TryGetValue(key, out string? v) && v.Contains(',')
                ? [.. v.Split(',').Select(n => float.Parse(n, CultureInfo.InvariantCulture))] : [0f, 0f];
            float[] at = Pair("location"), size = Pair("size");
            var box = new Box(p["id"], at[0], at[1], size[0], size[1], parents.Peek(), p.GetValueOrDefault("font", ""),
                p.GetValueOrDefault("text", "").Trim('"'));
            boxes.Add(box);
            parents.Push(box);
        }

        foreach (string line in File.ReadLines(Path.Combine(Client(), uiPath)).Select(l => l.Trim()))
        {
            if (line.StartsWith("begin ", StringComparison.Ordinal)) { Flush(); open.Push([]); pushed = false; }
            else if (line == "end") { Flush(); open.Pop(); parents.Pop(); }
            else if (open.Count > 0 && !pushed && Property().Match(line) is { Success: true } m)
            {
                // "size = ..." only, not auto_size/min_size
                open.Peek()[m.Groups[1].Value] = m.Groups[2].Value;
            }
        }
        Assert.Empty(open);
        return boxes;
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void Every_control_is_inside_its_parent(string name)
    {
        foreach (string path in new[] { AllTheCommandsProtocol.GmTabUiPath, AllTheCommandsProtocol.FoulbornTabUiPath })
            foreach (Box b in Read(Layout(name).Ui(path)).Where(b => b.Parent is not null))
                Assert.True(b.X >= 0 && b.Y >= 0 && b.Width > 0 && b.Height > 0
                    && b.X + b.Width <= b.Parent!.Width && b.Y + b.Height <= b.Parent.Height, $"{path}: {b.Id} leaves {b.Parent!.Id}");
    }

    /// <summary>A 3.29 label too narrow for its text wraps it: "Searc / h" in 2.5.0.</summary>
    [Theory]
    [MemberData(nameof(Layouts))]
    public void Every_caption_fits_on_its_line(string name)
    {
        var narrow = new List<string>();
        foreach (string path in new[] { AllTheCommandsProtocol.PanelUiPath, AllTheCommandsProtocol.GmTabUiPath, AllTheCommandsProtocol.FoulbornTabUiPath })
            foreach (Box b in Read(Layout(name).Ui(path)).Where(b => b.Text.Length > 0 && b.Font.Length > 0))
                if (TextFit.LineWidth(b.Text, b.Font["Fonts.".Length..]) is var needed && needed > b.Width)
                    narrow.Add($"{b.Id}: \"{b.Text}\" needs {needed:0}, has {b.Width}");
        Assert.Empty(narrow);
    }

    /// <summary>Widths read off screenshots of the game: never less than what a text took, nor far more.</summary>
    [Theory]
    [InlineData("Item code", "SmallNormalSC", 115f)]
    [InlineData("Add to item", "SmallNormalSC", 137f)]
    [InlineData("name or /command", "SmallNormalSC", 231f)]
    [InlineData("Search", "NormalSC", 85f)]
    [InlineData("Category", "NormalSC", 118f)]
    [InlineData("CHOOSE A UNIQUE", "NormalSC", 237f)]
    [InlineData("0.0000951%", "NormalSC", 134f)]
    [InlineData("All The Commands", "LargeSC", 341f)]
    [InlineData("Badge of the Brotherhood", "Normal", 324f)]
    public void Line_width_is_what_the_game_draws(string text, string font, float measured) =>
        Assert.InRange(TextFit.LineWidth(text, font), measured, measured * 1.2f);

    [Theory]
    [MemberData(nameof(Layouts))]
    public void Sibling_ids_are_unique(string name)
    {
        foreach (string path in new[] { AllTheCommandsProtocol.PanelUiPath, AllTheCommandsProtocol.GmTabUiPath, AllTheCommandsProtocol.FoulbornTabUiPath })
            foreach (var group in Read(Layout(name).Ui(path)).GroupBy(b => b.Parent))
                Assert.Equal(group.Count(), group.Select(b => b.Id).Distinct().Count());
    }

    /// <summary>A list or combo made in code is centred in its host, so a host of another size shifts it.</summary>
    [Theory]
    [MemberData(nameof(Layouts))]
    public void Hosts_are_the_size_the_code_gives_what_it_makes_in_them(string name)
    {
        WindowLayout at = Layout(name);
        void Is(List<Box> file, string id, float width, float height)
        {
            Box b = Assert.Single(file, b => b.Id == id);
            Assert.True(Math.Abs(b.Width - width) < 0.6f && b.Height == height, $"{id} is {b.Width}x{b.Height}, not {width}x{height}");
        }

        List<Box> panel = Read(at.Ui(AllTheCommandsProtocol.PanelUiPath));
        Is(panel, "all_the_commands_panel", at.Window, WindowLayout.WindowHeight);
        Is(panel, "tabs_host", at.Inner, WindowLayout.TabsHeight);
        for (int i = 0; i < TabStrip.Most; i++)
        {
            Is(panel, $"tab_page_{i}", at.Inner - 2 * TabStrip.PageInset, TabStrip.PageHeight);
            Assert.Contains(panel, b => b.Id == $"tab_{i}_button" && b.Height == TabStrip.ButtonHeight);
        }
        Is(panel, "status_label", at.StatusWidth, 34f);

        List<Box> gm = Read(at.Ui(AllTheCommandsProtocol.GmTabUiPath));
        Is(gm, "gm_tab_root", at.Tab, WindowLayout.TabHeight);
        Is(gm, "list_host", at.CommandList, GmCommandsTab.ListRows * Theme.TallRowHeight);
        Is(gm, "detail_title", at.DetailWidth, 50f);
        Is(gm, "detail_panel", at.DetailWidth + 48f, DetailFlow.PanelHeight);
        Is(gm, "param_row_0", at.DetailWidth, DetailFlow.ParameterRow);
        Is(gm, "param_choice_host_0", at.ParamWidth, DetailFlow.ComboHeight);
        Is(gm, "param_switch_0", at.ParamWidth, DetailFlow.EditorHeight);
        Is(gm, "param_input_0", at.ParamWidth, DetailFlow.EditorHeight);
        Is(gm, "suggestions_host", at.SuggestionList, CommandDetailView.SuggestionRows * Theme.TallRowHeight);
        Is(gm, "suggestions_source_host", at.SideWidth, DetailFlow.ComboHeight);
        Is(gm, "suggestions_filter_host", at.SideWidth, DetailFlow.ComboHeight);
        Is(gm, "quick_host", at.SuggestionList, CommandDetailView.QuickListRows * Theme.TallRowHeight);
        Is(gm, "roll_label_0", at.DetailWidth - 96f, 36f);
        Is(gm, "line_well", at.DetailWidth, DetailFlow.Well);
        Is(gm, "preview_panel", at.DetailWidth, DetailFlow.TallPreview);
        Is(gm, "result_bar_ok", at.DetailWidth, DetailFlow.Bar);
        Is(gm, "cmd_prev_button", at.CommandPager.Each, at.CommandPager.Height);
        Is(gm, "sugg_prev_button", at.SuggestionPager.Each, at.SuggestionPager.Height);

        List<Box> items = Read(at.Ui(AllTheCommandsProtocol.FoulbornTabUiPath));
        Is(items, "source_title", at.SourceWidth - StepBadge.TitleRoom, 32f);
        Is(items, "source_list_host", at.SourceList, 24 * Theme.RowHeight);
        Is(items, "browser_list_host", at.ModifierList, 12 * Theme.RowHeight);
        Is(items, "editor_list_host", at.ModifierList, 8 * Theme.RowHeight);
        Is(items, "preview_list_host", at.PreviewList, 15 * Theme.RowHeight);
        Is(items, "preview_status", at.PreviewWidth, 34f);
        Is(items, "rarity_host", at.PreviewHalf, 36f);
        Is(items, "preset_host", at.PresetList, 36f);
        foreach (string host in new[] { "pool_host", "side_host", "tag_host" })
            Is(items, host, at.FilterWidth, 36f);
    }

    /// <summary>The three columns of GM Commands fill the tab, 18 units apart, under the toolbar; Execute is where DetailFlow ends.</summary>
    [Theory]
    [MemberData(nameof(Layouts))]
    public void Gm_commands_fills_the_tab_with_three_columns(string name)
    {
        WindowLayout at = Layout(name);
        List<Box> gm = Read(at.Ui(AllTheCommandsProtocol.GmTabUiPath));
        Box One(string id) => Assert.Single(gm, b => b.Id == id);
        Box toolbar = One("toolbar"), list = One("list_panel"), detail = One("detail_panel"), suggestions = One("suggestions_card"), quick = One("quick_card");
        Assert.Equal(toolbar.Y + toolbar.Height + 18f, list.Y);
        Assert.Equal(list.X + list.Width + 18f, detail.X);
        Assert.Equal(detail.X + detail.Width + 18f, suggestions.X);
        Assert.Equal(at.Tab, suggestions.X + suggestions.Width);
        Assert.All(new[] { list, detail, suggestions }, b => Assert.Equal(WindowLayout.TabHeight, b.Y + b.Height));
        Assert.Equal((suggestions.X, suggestions.Y, suggestions.Width, suggestions.Height), (quick.X, quick.Y, quick.Width, quick.Height));
        Assert.Equal(DetailFlow.ExecuteTop, One("execute_button").Y);
        Assert.Equal((at.CommandPager.X, at.CommandPager.Y), (One("cmd_prev_button").X, One("cmd_prev_button").Y));
        Assert.Equal((at.SuggestionPager.X, at.SuggestionPager.Y), (One("sugg_prev_button").X, One("sugg_prev_button").Y));
        Assert.DoesNotContain(gm, b => b.Id.StartsWith("console", StringComparison.Ordinal));
    }

    [Fact]
    public void Tall_rows_have_the_list_s_row_height()
    {
        List<Box> row = Read(AllTheCommandsProtocol.ListRowTallUiPath);
        Assert.Equal(Theme.TallRowHeight, row.Single(b => b.Id == "row_root").Height);
        Assert.Equal(ScrollingList.IconSize, row.Single(b => b.Id == "row_icon").Width);
        foreach (string id in new[] { "row_button", "row_highlight", "row_line", "row_label", "row_header", "row_note" })
            Assert.Contains(row, b => b.Id == id);
    }

    [Theory]
    [InlineData(2844f, "Wide")] // 16:9
    [InlineData(2560f, "Wide")] // 16:10
    [InlineData(2133f, "Compact")] // 4:3
    [InlineData(2000f, "Compact")] // 5:4
    public void The_window_fits_the_screen(float screenWidth, string expected)
    {
        Assert.Same(Layout(expected), WindowLayout.For(screenWidth));
        Assert.True(WindowLayout.For(screenWidth).Window <= screenWidth);
    }
}
