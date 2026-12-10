using DualMod.AllTheCommands.Shared;
using LocalExile.Client.Sdk;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// The window's size and text size, as the server's settings give them (<see cref="LookResponse"/>): sets
/// <see cref="UiScale.Current"/> and serves this mod's .ui files scaled to it (a LECE text patch over each, which also
/// drops the game's cached copy). At the default look nothing is patched, so the window is the files as shipped.
/// </summary>
/// <remarks>
/// The game has not been seen to refuse a scaled file, but a refused layout must not cost the window: each refusal
/// steps down a level (<see cref="StepDown"/>): text boxes' fonts left at their size, then the default look, for as long
/// as the settings stay the same.
/// </remarks>
public sealed class UiLook : IDisposable
{
    public enum Level
    {
        /// <summary>Everything scaled.</summary>
        Full,
        /// <summary>Everything but the text boxes' font.</summary>
        PlainTextBoxes,
        /// <summary>The default look, whatever the settings.</summary>
        Off,
    }

    private static readonly string[] Paths =
    [
        AllTheCommandsProtocol.PanelUiPath,
        AllTheCommandsProtocol.GmTabUiPath,
        AllTheCommandsProtocol.FoulbornTabUiPath,
        AllTheCommandsProtocol.ListRowUiPath,
        AllTheCommandsProtocol.ListRowSmallUiPath,
    ];

    private readonly IClientContext _context;
    private readonly List<IDisposable> _patches = [];
    private bool _patchesUnsupported;

    public UiLook(IClientContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public int WindowScale { get; private set; } = AllTheCommandsProtocol.DefaultScale;
    public int TextScale { get; private set; } = AllTheCommandsProtocol.DefaultScale;
    public Level Current { get; private set; } = Level.Full;

    /// <summary>Whether the window is drawn bigger than its default now.</summary>
    public bool IsScaled => !UiScale.Current.IsDefault;

    /// <summary>Whether these settings are not the ones in force.</summary>
    public bool Differs(int windowScale, int textScale) =>
        AllTheCommandsProtocol.ClampWindowScale(windowScale) != WindowScale || AllTheCommandsProtocol.ClampTextScale(textScale) != TextScale;

    /// <summary>Takes the server's settings; true when the look changed (an open window has to be built again).
    /// New settings get a new try at <see cref="Level.Full"/>.</summary>
    public bool Apply(int windowScale, int textScale)
    {
        windowScale = AllTheCommandsProtocol.ClampWindowScale(windowScale);
        textScale = AllTheCommandsProtocol.ClampTextScale(textScale);
        if (windowScale == WindowScale && textScale == TextScale) return false;
        WindowScale = windowScale;
        TextScale = textScale;
        (UiFactors before, Level beforeLevel) = (UiScale.Current, Current);
        Current = Level.Full;
        Serve();
        _context.Logger.Info($"Window size {windowScale}%, text size {textScale}% " +
            $"(widths x{UiScale.Current.X:0.##}, heights and text x{UiScale.Current.Y:0.##}).");
        return UiScale.Current != before || Current != beforeLevel;
    }

    /// <summary>After the game refused a layout: one level less scaling. False when the window was already at its
    /// default look (the refusal is not the scaling's).</summary>
    public bool StepDown()
    {
        if (!IsScaled || Current == Level.Off) return false;
        Current = Current == Level.Full ? Level.PlainTextBoxes : Level.Off;
        _context.Logger.Warn(Current == Level.Off
            ? "The game refused the scaled window: showing it at its default size."
            : "The game refused the scaled window: trying again with the text boxes' text at its default size.");
        Serve();
        return true;
    }

    /// <summary>What the footer says while a step down is in force; null when there is nothing to say.</summary>
    public string? Notice => Current switch
    {
        Level.PlainTextBoxes => "The text boxes keep their default text size: the game refused them bigger.",
        Level.Off when WindowScale != AllTheCommandsProtocol.DefaultScale || TextScale != AllTheCommandsProtocol.DefaultScale =>
            "Window size and text size are not applied: the game refused the scaled window (see the client log).",
        _ => null,
    };

    private void Serve()
    {
        DropPatches();
        UiFactors factors = Current == Level.Off ? UiFactors.Default : UiFactors.From(WindowScale, TextScale);
        if (!factors.IsDefault && !_patchesUnsupported)
        {
            bool textBoxFonts = Current == Level.Full;
            try
            {
                foreach (string path in Paths)
                    _patches.Add(_context.Game.Files.RegisterTextPatch(path, ui => UiLayoutPatch.Apply(ui, factors, textBoxFonts)));
            }
            catch (NotSupportedException ex)
            {
                // A LECE without text patches: the .ui files can't follow, so the code must not either.
                _patchesUnsupported = true;
                DropPatches();
                _context.Logger.Warn($"This LECE cannot patch .ui files, so the window keeps its default size: {ex.Message}");
            }
        }
        UiScale.Current = _patches.Count > 0 ? factors : UiFactors.Default;
    }

    private void DropPatches()
    {
        foreach (IDisposable patch in _patches)
        {
            try { patch.Dispose(); }
            catch (Exception ex) { _context.Logger.Warn($"Could not remove a .ui patch: {ex.Message}"); }
        }
        _patches.Clear();
    }

    public void Dispose()
    {
        DropPatches();
        UiScale.Current = UiFactors.Default;
    }
}
