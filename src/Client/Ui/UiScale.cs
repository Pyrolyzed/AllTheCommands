using DualMod.AllTheCommands.Shared;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// How much bigger than its default the window is drawn: <see cref="X"/> for widths and horizontal positions,
/// <see cref="Y"/> for heights and vertical positions, <see cref="Font"/> for text.
/// </summary>
/// <remarks>
/// From the server's settings (percent): windowScale makes everything bigger alike; textScale makes the text bigger
/// and, so that no line runs into the next, every height with it (rows, lines, panels and the window grow taller, not
/// wider, and a line holds fewer characters). The window has to fit the 1600-high UI space, so heights and text stop
/// growing at <see cref="MaxVertical"/>.
/// </remarks>
public readonly record struct UiFactors(float X, float Y, float Font)
{
    /// <summary>The look the window always had.</summary>
    public static readonly UiFactors Default = new(1f, 1f, 1f);

    /// <summary>The tallest the window gets: about 980 units at 100%, so 1470 of the screen's 1600 with its offset.</summary>
    public const float MaxVertical = 1.5f;

    public bool IsDefault => this == Default;

    /// <summary>How much wider a character is, for the same design width: text grown more than the window holds fewer
    /// characters per line.</summary>
    public float TextPerWidth => Font / X;

    public static UiFactors From(int windowPercent, int textPercent)
    {
        float window = AllTheCommandsProtocol.ClampWindowScale(windowPercent) / 100f;
        float text = AllTheCommandsProtocol.ClampTextScale(textPercent) / 100f;
        float vertical = Math.Min(window * text, MaxVertical);
        return new UiFactors(window, vertical, vertical);
    }
}

/// <summary>
/// The window's current <see cref="UiFactors"/>. Layout code works in design units (the numbers of the .ui files as
/// shipped) and converts at the boundary: what goes to SetSize/SetPosition through <see cref="X(float)"/> and
/// <see cref="Y(float)"/>; widths given to <see cref="TextFit"/> stay design units (its character widths follow
/// <see cref="UiFactors.TextPerWidth"/>). The .ui files themselves are scaled by <see cref="UiLayoutPatch"/>.
/// Set on the game thread, only while no window is open.
/// </summary>
public static class UiScale
{
    private static UiFactors _current = UiFactors.Default;

    public static UiFactors Current
    {
        get => _current;
        set => _current = value;
    }

    /// <summary>A design width or horizontal position in the window's layout units now.</summary>
    public static float X(float design) => design * _current.X;

    /// <summary>A design height or vertical position in the window's layout units now.</summary>
    public static float Y(float design) => design * _current.Y;

    /// <summary>Raised with a .ui path the game would not load while the window is scaled (<see cref="UiLook"/> then
    /// scales less). Game thread.</summary>
    public static event Action<string>? LayoutRefused;

    /// <summary>A layout of this mod failed to load: reported only while the window is scaled, as only then can less
    /// scaling help.</summary>
    public static void ReportRefused(string path)
    {
        if (!_current.IsDefault) LayoutRefused?.Invoke(path);
    }
}
