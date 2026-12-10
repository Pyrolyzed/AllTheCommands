using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// Rewrites one of this mod's .ui files for a <see cref="UiFactors"/>: every number of a size, location, min_size,
/// margin, x or y is multiplied by the factor of its axis (constants are widths), and every font gets an explicit size,
/// the game's own syntax for it (<c>font = Fonts.NormalSC, 50, false, false;</c> in its credits and connecting screen).
/// Only for the files of this mod, whose shape it knows: its constants are all widths ($w, $inner), its expressions sums
/// of them and numbers, so scaling each number scales the expression. Lines it does not know are left as they are.
/// A label with a fixed text ("Clear", "Search commands") gets its font only as big as that text still fits its width
/// (when text grows more than the window, widths do not follow), and never smaller than the window's own factor.
/// </summary>
public static partial class UiLayoutPatch
{
    /// <summary>The sizes of the game's named fonts (Metadata/UI/uisettings.xml, 3.29). Fonts[ "TextBox" ].Normal has
    /// no size of its own there; it is taken as the Normal size.</summary>
    private static readonly Dictionary<string, int> FontSizes = new(StringComparer.Ordinal)
    {
        ["Fonts.Small"] = 26,
        ["Fonts.SmallSC"] = 26,
        ["Fonts.SmallNormal"] = 29,
        ["Fonts.SmallNormalSC"] = 29,
        ["Fonts.Normal"] = 33,
        ["Fonts.NormalSC"] = 33,
        ["Fonts.LargeNormal"] = 39,
        ["Fonts.LargeNormalSC"] = 39,
        ["Fonts.Large"] = 45,
        ["Fonts.LargeSC"] = 45,
        [TextBoxFont] = 33,
    };

    private const string TextBoxFont = "Fonts[ \"TextBox\" ].Normal";

    /// <summary>Width of one character per unit of font size, on the generous side (from <see cref="TextFit"/>'s
    /// measurements: Fonts.Normal 15 per 33, Fonts.SmallNormalSC 14 per 29; small caps letters are wider).</summary>
    private const float CharPerSize = 0.46f;
    private const float CharPerSizeCaps = 0.52f;

    [GeneratedRegex(@"^\s*begin\s+(?<type>\w+)")]
    private static partial Regex Begin();

    [GeneratedRegex(@"^\s*end\s*$")]
    private static partial Regex End();

    [GeneratedRegex(@"^\s*text\s*=\s*""(?<text>[^""]*)""\s*;")]
    private static partial Regex Text();

    [GeneratedRegex(@"^\s*size\s*=\s*(?<width>[^,;]+),")]
    private static partial Regex Width();

    [GeneratedRegex(@"^(?<indent>\s*)(?<name>size|location|min_size|margin|x|y|font)\s*=\s*(?<value>.*?)\s*;\s*$")]
    private static partial Regex Property();

    [GeneratedRegex(@"^(?<indent>\s*)const\s+(?<name>\$\w+)\s*=\s*(?<value>.*?)\s*;\s*$")]
    private static partial Regex Constant();

    // A number on its own: not part of a name ($w2, Fonts) or of another number.
    [GeneratedRegex(@"(?<![\w$.])\d+(?:\.\d+)?(?![\w.])")]
    private static partial Regex Number();

    /// <summary><paramref name="ui"/> drawn at <paramref name="factors"/>; unchanged at the default look.</summary>
    /// <param name="textBoxFonts">Also size the text boxes' font. Off is the fallback for a game that refuses a sized
    /// text box font: their text then stays the default size.</param>
    public static string Apply(string ui, UiFactors factors, bool textBoxFonts = true)
    {
        ArgumentNullException.ThrowIfNull(ui);
        if (factors.IsDefault) return ui;

        var lines = new List<(string Content, string Ending)>();
        int start = 0;
        while (start < ui.Length)
        {
            int end = ui.IndexOf('\n', start);
            int next = end < 0 ? ui.Length : end + 1;
            int contentEnd = end < 0 ? ui.Length : end;
            if (contentEnd > start && ui[contentEnd - 1] == '\r') contentEnd--;
            lines.Add((ui[start..contentEnd], ui[contentEnd..next]));
            start = next;
        }

        Dictionary<int, (float Width, int Chars)> captions = Captions(lines.Select(l => l.Content).ToList());
        var result = new StringBuilder(ui.Length + ui.Length / 8);
        for (int i = 0; i < lines.Count; i++)
        {
            (float Width, int Chars)? caption = captions.TryGetValue(i, out var c) ? c : null;
            result.Append(Line(lines[i].Content, factors, textBoxFonts, caption)).Append(lines[i].Ending);
        }
        return result.ToString();
    }

    /// <summary>The font lines of labels with a fixed text, with the label's design width and the text's length.</summary>
    private static Dictionary<int, (float Width, int Chars)> Captions(List<string> lines)
    {
        var constants = new Dictionary<string, float>(StringComparer.Ordinal);
        var captions = new Dictionary<int, (float, int)>();
        var blocks = new Stack<(string Type, int Font, string? Width, string? Text)>();
        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i];
            if (line.TrimStart().StartsWith("//", StringComparison.Ordinal)) continue;
            if (Constant().Match(line) is { Success: true } c && Evaluate(c.Groups["value"].Value, constants) is { } value)
                constants[c.Groups["name"].Value] = value;
            else if (Begin().Match(line) is { Success: true } b)
                blocks.Push((b.Groups["type"].Value, -1, null, null));
            else if (End().IsMatch(line) && blocks.Count > 0)
            {
                var block = blocks.Pop();
                if (block.Type == "Label" && block.Font >= 0 && block.Text is { Length: > 0 } text
                    && block.Width is { } width && Evaluate(width, constants) is { } w and > 0f)
                    captions[block.Font] = (w, text.Length);
            }
            else if (blocks.Count > 0)
            {
                var top = blocks.Pop();
                if (Property().Match(line) is { Success: true } p && p.Groups["name"].Value == "font") top.Font = i;
                else if (Width().Match(line) is { Success: true } s) top.Width = s.Groups["width"].Value;
                else if (Text().Match(line) is { Success: true } t) top.Text = t.Groups["text"].Value;
                blocks.Push(top);
            }
        }
        return captions;
    }

    /// <summary>A sum of numbers and constants (<c>$inner - 42</c>); null for anything else.</summary>
    private static float? Evaluate(string expression, Dictionary<string, float> constants)
    {
        float total = 0f;
        int sign = 1;
        bool expectTerm = true;
        foreach (string token in Regex.Split(expression.Trim(), @"\s*([+-])\s*").Where(t => t.Length > 0))
        {
            if (!expectTerm && token is "+" or "-") { sign = token == "+" ? 1 : -1; expectTerm = true; continue; }
            if (!expectTerm) return null;
            float term;
            if (constants.TryGetValue(token, out float constant)) term = constant;
            else if (!float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out term)) return null;
            total += sign * term;
            expectTerm = false;
        }
        return expectTerm ? null : total;
    }

    private static string Line(string line, UiFactors f, bool textBoxFonts, (float Width, int Chars)? caption)
    {
        if (line.TrimStart().StartsWith("//", StringComparison.Ordinal)) return line;

        if (Constant().Match(line) is { Success: true } c)
            return $"{c.Groups["indent"].Value}const {c.Groups["name"].Value} = {Scale(c.Groups["value"].Value, f.X)};";

        if (Property().Match(line) is not { Success: true } m) return line;
        string indent = m.Groups["indent"].Value, name = m.Groups["name"].Value, value = m.Groups["value"].Value;
        string? scaled = name switch
        {
            "x" => Scale(value, f.X),
            "y" => Scale(value, f.Y),
            "size" or "location" or "min_size" => Axes(value, [f.X, f.Y]),
            "margin" => Axes(value, [f.X, f.Y, f.X, f.Y]),
            "font" => Font(value, f, textBoxFonts, caption),
            _ => null,
        };
        return scaled is null ? line : $"{indent}{name} = {scaled};";
    }

    /// <summary>Each comma-separated part scaled by its axis; null (left alone) when the parts are not as many.</summary>
    private static string? Axes(string value, float[] factors)
    {
        string[] parts = value.Split(',');
        if (parts.Length != factors.Length) return null;
        return string.Join(", ", parts.Select((p, i) => Scale(p.Trim(), factors[i])));
    }

    private static string Scale(string expression, float factor) =>
        Number().Replace(expression, n => Format(double.Parse(n.Value, CultureInfo.InvariantCulture) * factor));

    /// <summary>A named font at its size times the text factor, or for a fixed <paramref name="caption"/> as much of it
    /// as the text fits its label's width (not under the window's factor); anything else (a font that already has a
    /// size, or one not in the table) is left alone.</summary>
    private static string? Font(string value, UiFactors f, bool textBoxFonts, (float Width, int Chars)? caption)
    {
        if (!FontSizes.TryGetValue(value, out int size)) return null;
        if (value == TextBoxFont && !textBoxFonts) return null;
        float target = size * f.Font;
        if (caption is { } c)
        {
            float perSize = value.EndsWith("SC", StringComparison.Ordinal) ? CharPerSizeCaps : CharPerSize;
            float fits = c.Width * f.X / (c.Chars * perSize);
            target = Math.Max(size * Math.Min(f.X, f.Font), Math.Min(target, fits));
        }
        int scaled = Math.Max(1, (int)Math.Round(target, MidpointRounding.AwayFromZero));
        return $"{value}, {scaled}, false, false";
    }

    private static string Format(double value) =>
        Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
}
