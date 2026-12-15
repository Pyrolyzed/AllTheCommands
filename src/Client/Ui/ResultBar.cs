using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// A one-line green (done) or red (failed) bar, written by tools/gen_ui.py's <c>result_bar(id, ...)</c>: hidden frames
/// <c>{id}_ok</c> and <c>{id}_err</c>, each with its <c>_label</c>.
/// </summary>
public sealed class ResultBar
{
    private readonly int _chars;

    /// <summary>The characters a bar of this width holds (gen_ui.py: its label is 24 units narrower).</summary>
    public static int CharsFor(float width) => TextFit.Chars(width - 24f, TextFit.Small);

    private readonly IUiControl? _ok, _err;
    private readonly ILabel? _okLabel, _errLabel;

    public ResultBar(IUiControl layout, string id, float width)
    {
        _chars = CharsFor(width);
        _ok = layout.Find<IUiControl>($"{id}_ok");
        _err = layout.Find<IUiControl>($"{id}_err");
        _okLabel = layout.Find<ILabel>($"{id}_ok_label");
        _errLabel = layout.Find<ILabel>($"{id}_err_label");
    }

    public void Show(bool ok, string text)
    {
        if (_ok is not null) _ok.Visible = ok;
        if (_err is not null) _err.Visible = !ok;
        ILabel? label = ok ? _okLabel : _errLabel;
        if (label is not null) label.Text = Fit(text, _chars);
    }

    public void Hide()
    {
        if (_ok is not null) _ok.Visible = false;
        if (_err is not null) _err.Visible = false;
    }

    /// <summary>The first line of a text, cut with "..." to at most <paramref name="chars"/> characters.</summary>
    public static string Fit(string text, int chars)
    {
        string line = text.Split('\n')[0].TrimEnd('\r').Trim();
        return line.Length <= chars ? line : line[..Math.Max(0, chars - 3)] + "...";
    }
}
