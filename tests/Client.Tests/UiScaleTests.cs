using System.Text.RegularExpressions;
using DualMod.AllTheCommands.Client.Ui;
using DualMod.AllTheCommands.Shared;
using Xunit;

namespace AllTheCommands.Client.Tests;

/// <summary>The window size and text size settings: the factors they make and the .ui files scaled by them.</summary>
public sealed class UiScaleTests
{
    [Fact]
    public void The_defaults_are_the_look_the_window_always_had()
    {
        Assert.True(UiFactors.From(100, 100).IsDefault);
        Assert.Equal(1f, UiFactors.Default.TextPerWidth);
    }

    [Fact]
    public void Window_size_scales_everything_alike()
    {
        UiFactors f = UiFactors.From(125, 100);
        Assert.Equal(new UiFactors(1.25f, 1.25f, 1.25f), f);
        Assert.Equal(1f, f.TextPerWidth); // as many characters per line as before
    }

    [Fact]
    public void Text_size_grows_the_text_and_every_height_but_not_the_widths()
    {
        UiFactors f = UiFactors.From(100, 130);
        Assert.Equal(1f, f.X);
        Assert.Equal(1.3f, f.Y, 3);
        Assert.Equal(f.Y, f.Font);
        Assert.Equal(1.3f, f.TextPerWidth, 3);
    }

    [Fact]
    public void Heights_and_text_stop_where_the_window_still_fits_the_screen()
    {
        UiFactors f = UiFactors.From(AllTheCommandsProtocol.MaxWindowScale, AllTheCommandsProtocol.MaxTextScale);
        Assert.Equal(1.5f, f.X);
        Assert.Equal(UiFactors.MaxVertical, f.Y);
        Assert.Equal(UiFactors.MaxVertical, f.Font);
    }

    [Fact]
    public void Settings_out_of_range_are_kept_within_it()
    {
        Assert.True(UiFactors.From(10, 0).IsDefault);
        Assert.Equal(UiFactors.From(AllTheCommandsProtocol.MaxWindowScale, 100), UiFactors.From(999, 100));
    }

    [Fact]
    public void The_default_look_leaves_a_file_as_it_is()
    {
        const string ui = "begin Frame\r\n\tsize = 10, 20;\r\nend\r\n";
        Assert.Same(ui, UiLayoutPatch.Apply(ui, UiFactors.Default));
    }

    [Fact]
    public void Geometry_scales_by_axis_and_constants_as_widths()
    {
        var f = new UiFactors(1.5f, 2f, 2f);
        string ui = string.Join("\r\n",
            "const $inner = 1424;",
            "\tsize = $inner - 20, 8;",
            "\tlocation = 6, 38;",
            "\tmin_size = $w, 980;",
            "\tmargin = 18, 12, 18, 12;",
            "\ty = 70;",
            "\tx = 5;",
            "\tforeground_colour = rgb( 96, 76, 50 );",
            "\ttext = \"F8 - 10 show\";",
            "// size = 1, 1;",
            "");
        string[] lines = UiLayoutPatch.Apply(ui, f).Split("\r\n");
        Assert.Equal("const $inner = 2136;", lines[0]);
        Assert.Equal("\tsize = $inner - 30, 16;", lines[1]);
        Assert.Equal("\tlocation = 9, 76;", lines[2]);
        Assert.Equal("\tmin_size = $w, 1960;", lines[3]);
        Assert.Equal("\tmargin = 27, 24, 27, 24;", lines[4]);
        Assert.Equal("\ty = 140;", lines[5]);
        Assert.Equal("\tx = 7.5;", lines[6]);
        Assert.Equal("\tforeground_colour = rgb( 96, 76, 50 );", lines[7]);
        Assert.Equal("\ttext = \"F8 - 10 show\";", lines[8]);
        Assert.Equal("// size = 1, 1;", lines[9]);
        Assert.Equal("", lines[10]);
    }

    [Fact]
    public void Fonts_get_an_explicit_size()
    {
        var f = new UiFactors(1f, 1.2f, 1.2f);
        Assert.Equal("\tfont = Fonts.SmallNormal, 35, false, false;", UiLayoutPatch.Apply("\tfont = Fonts.SmallNormal;", f));
        Assert.Equal("\tfont = Fonts.LargeSC, 54, false, false;", UiLayoutPatch.Apply("\tfont = Fonts.LargeSC;", f));
        Assert.Equal("\tfont = Fonts[ \"TextBox\" ].Normal, 40, false, false;", UiLayoutPatch.Apply("\tfont = Fonts[ \"TextBox\" ].Normal;", f));
        // The fallback keeps the text boxes' font, and a font that has a size already is left alone.
        Assert.Equal("\tfont = Fonts[ \"TextBox\" ].Normal;", UiLayoutPatch.Apply("\tfont = Fonts[ \"TextBox\" ].Normal;", f, textBoxFonts: false));
        Assert.Equal("\tfont = Fonts.NormalSC, 50, false, false;", UiLayoutPatch.Apply("\tfont = Fonts.NormalSC, 50, false, false;", f));
    }

    [Fact]
    public void A_fixed_caption_grows_only_as_far_as_it_fits_its_label()
    {
        string ui = string.Join("\r\n",
            "const $w = 200;",
            "begin Label",
            "\tsize = 92, 34;",
            "\tfont = Fonts.SmallNormalSC;",
            "\ttext = \"Clear\";",
            "end",
            "begin Label",
            "\tsize = $w - 174, 34;",
            "\tfont = Fonts.SmallNormalSC;",
            "\ttext = \"v\";",
            "end",
            "begin Label",
            "\tsize = 92, 34;",
            "\tfont = Fonts.SmallNormal;",
            "\ttext = \"\";",
            "end");
        string[] text = UiLayoutPatch.Apply(ui, UiFactors.From(100, 150)).Split("\r\n");
        // 92 units hold "Clear" at about 35, not the 44 the text size asks; the 26-wide arrow and an empty
        // (code-filled, TextFit-cut) label grow all the way.
        Assert.Equal("\tfont = Fonts.SmallNormalSC, 35, false, false;", text[3]);
        Assert.Equal("\tfont = Fonts.SmallNormalSC, 44, false, false;", text[8]);
        Assert.Equal("\tfont = Fonts.SmallNormal, 44, false, false;", text[13]);
        // Grown with the window alike, the caption keeps at least the window's factor.
        Assert.Equal("\tfont = Fonts.SmallNormalSC, 44, false, false;", UiLayoutPatch.Apply(ui, UiFactors.From(150, 100)).Split("\r\n")[3]);
    }

    public static TheoryData<string> ShippedFiles() =>
        ["Panel.ui", "GmCommandsTab.ui", "FoulbornTab.ui", "ListRow.ui", "ListRowSmall.ui"];

    [Theory]
    [MemberData(nameof(ShippedFiles))]
    public void Every_size_and_font_of_a_shipped_file_is_scaled_and_nothing_else(string file)
    {
        string? path = UiFile(file);
        if (path is null) return;
        string original = File.ReadAllText(path);
        string scaled = UiLayoutPatch.Apply(original, new UiFactors(1.25f, 1.5f, 1.5f));
        string[] before = original.Split('\n'), after = scaled.Split('\n');
        Assert.Equal(before.Length, after.Length);

        var geometry = new Regex(@"^\s*(size|location|min_size|margin|x|y)\s*=");
        var font = new Regex(@"^\s*font\s*=");
        for (int i = 0; i < before.Length; i++)
        {
            string line = before[i].TrimEnd('\r');
            Assert.Equal(before[i].EndsWith('\r'), after[i].EndsWith('\r')); // CRLF kept
            if (line.TrimStart().StartsWith("//", StringComparison.Ordinal) || !(geometry.IsMatch(line) || font.IsMatch(line) || line.TrimStart().StartsWith("const ", StringComparison.Ordinal)))
                Assert.Equal(before[i], after[i]);
            else if (font.IsMatch(line))
                Assert.Matches(@", \d+, false, false;\r?$", after[i]); // every font of the file is in the size table
            else if (Regex.IsMatch(line, @"[1-9]"))
                Assert.NotEqual(before[i], after[i]); // no size or position left at its default
        }
    }

    [Theory]
    [MemberData(nameof(ShippedFiles))]
    public void Constants_of_a_shipped_file_are_only_used_as_widths(string file)
    {
        // UiLayoutPatch scales every constant by the horizontal factor.
        string? path = UiFile(file);
        if (path is null) return;
        foreach (string line in File.ReadLines(path))
        {
            int dollar = line.IndexOf('$');
            if (dollar < 0 || line.TrimStart().StartsWith("const ", StringComparison.Ordinal)) continue;
            int comma = line.IndexOf(',');
            Assert.True(comma < 0 || dollar < comma, $"{file}: a constant in a height: {line.Trim()}");
        }
    }

    [Fact]
    public void Text_widths_follow_the_text_size_but_not_the_window_size()
    {
        // TextFit takes design widths: a window grown alike fits as many characters, bigger text fewer.
        Assert.Equal(1f, UiFactors.From(150, 100).TextPerWidth);
        Assert.True(UiFactors.From(100, 150).TextPerWidth > 1f);
    }

    private static string? UiFile(string name)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string candidate = Path.Combine(dir.FullName, "client", "Metadata", "UI", "Mods", "all-the-commands", name);
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }
}
