using DualMod.AllTheCommands.Client.Ui;

namespace DualMod.AllTheCommands.Client.GmCommands;

/// <summary>What a console line is, for colouring it.</summary>
public enum ConsoleLineKind { Command, Reply, Error }

/// <summary>A line of the console.</summary>
public sealed record ConsoleLine(string Text, ConsoleLineKind Kind);

/// <summary>The commands run from the window and what the server answered, newest last.</summary>
public sealed class ConsoleLog
{
    /// <summary>The lines kept; older ones are dropped.</summary>
    public const int Kept = 200;

    private readonly List<ConsoleLine> _lines = [];

    public void Add(string commandLine, IReadOnlyList<string> replies, bool success)
    {
        _lines.Add(new ConsoleLine("> " + commandLine, ConsoleLineKind.Command));
        foreach (string reply in replies.Where(r => !string.IsNullOrWhiteSpace(r)))
            _lines.Add(new ConsoleLine(reply, success ? ConsoleLineKind.Reply : ConsoleLineKind.Error));
        if (_lines.Count > Kept) _lines.RemoveRange(0, _lines.Count - Kept);
    }

    /// <summary>The last <paramref name="count"/> lines as shown, oldest first: a command is cut to
    /// <paramref name="chars"/>, a reply wrapped to it.</summary>
    public IReadOnlyList<ConsoleLine> Tail(int count, int chars)
    {
        var shown = new List<ConsoleLine>();
        for (int i = _lines.Count - 1; i >= 0 && shown.Count < count; i--)
        {
            ConsoleLine line = _lines[i];
            IReadOnlyList<string> texts = line.Kind == ConsoleLineKind.Command ? [TextFit.Fit(line.Text, chars)] : TextFit.Wrap(line.Text, chars);
            for (int k = texts.Count - 1; k >= 0; k--) shown.Add(line with { Text = texts[k] });
        }
        shown.Reverse();
        return shown.Count > count ? shown.GetRange(shown.Count - count, count) : shown;
    }
}

/// <summary>
/// Where the console is in detail_panel (tools/gen_ui.py: gm_tab draws the same places): it ends above the command line
/// and starts under whatever the command shows, so the panel has no gap. Its lines stay where the .ui puts them, from
/// the bottom up; only the well behind them and the caption move.
/// </summary>
public static class ConsoleRoom
{
    public const float PanelHeight = 1144f;
    public const float ParamsTop = 278f;
    public const float ParamPitch = 58f;
    /// <summary>The first line of a command's note, under up to <see cref="CommandMeta.MaxParamsWithWarning"/> parameters.</summary>
    public const float WarningTop = 458f;
    public const float WarningPitch = 28f;
    /// <summary>The roll editor's first row, and the height of each.</summary>
    public const float RollsTop = 372f;
    public const float RollPitch = 40f;
    /// <summary>Where the long-text preview ends; the longest roll editor ends above it.</summary>
    public const float TallContentEnd = 822f;

    public const float Bottom = 956f;
    public const float LineHeight = 26f;
    public const float Padding = 8f;
    public const float CaptionHeight = 26f;
    public const int MaxLines = 24;

    /// <summary>The lines that fit between a command's content and the command line.</summary>
    public static int Lines(float contentEnd) =>
        Math.Clamp((int)((Bottom - 2 * Padding - CaptionHeight - 4f - contentEnd) / LineHeight), 0, MaxLines);

    public static float WellHeight(int lines) => lines * LineHeight + 2 * Padding;
    public static float WellTop(int lines) => Bottom - WellHeight(lines);
    public static float CaptionTop(int lines) => WellTop(lines) - CaptionHeight - 4f;
}
