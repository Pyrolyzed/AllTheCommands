using DualMod.AllTheCommands.Shared;
using LocalExile.Client.Sdk;
using LocalExile.Client.Sdk.Engine;

namespace DualMod.AllTheCommands.Client.Ui;

/// <summary>
/// The window's toggle key as the player sees it. Read from LECE's keybind registry every time, so a rebind in the
/// Pause Menu (Mods page) or in keybinds.json shows up without a restart.
/// </summary>
public static class ToggleKey
{
    public const string Name = "All The Commands";

    /// <summary>The key's text (for example <c>F8</c> or <c>Ctrl+K</c>), or null when it is unbound.</summary>
    public static string? Text(KeyChord? chord) => chord is { IsEmpty: false } c ? c.ToString() : null;

    public static string? Current(IClientContext context)
    {
        try
        {
            return Text(context.Game.Input.Keybinds.GetBinding(AllTheCommandsProtocol.ToggleKeybindId));
        }
        catch (Exception)
        {
            return null; // a missing key hint is not worth an error
        }
    }

    /// <summary>The HUD button's tooltip.</summary>
    public static string Tooltip(string? key) => key is null ? Name : $"{Name} ({key})";

    /// <summary>The window's footer hint (hotkey_hint_label in Panel.ui).</summary>
    public static string Hint(string? key) => key is null ? "" : $"{key} - show or hide";

    /// <summary>Whether the toggle key toggles the window (true) or goes to the game as typing (false). In a text box it
    /// types (it may be bound to a key that types, like Numpad 0), except when the focus is the one a closed window left
    /// behind: the game keeps it on the hidden box, and the key must still open the window then.</summary>
    public static bool Toggles(bool textFocused, bool windowOpen, bool focusLeftByWindow) =>
        !textFocused || (!windowOpen && focusLeftByWindow);

    /// <summary>Whether a key-down closes the window: Escape (not a held repeat) while it is open and no dropdown of it is open.</summary>
    public static bool EscapeCloses(int virtualKey, bool isRepeat, bool windowOpen, bool dropdownOpen) =>
        virtualKey == 0x1B && !isRepeat && windowOpen && !dropdownOpen;
}

/// <summary>
/// The HUD button's tooltip, attached by this mod instead of through <see cref="SlotAttachmentOptions.Tooltip"/>:
/// LECE copies that text once per mount, so after a rebind it named the old key. LECE remounts the button on area
/// changes, so the tooltip follows the button's handle. Game thread.
/// </summary>
public sealed class SlotButtonTooltip(ITooltipService tooltips, ISlotAttachment slot, Func<string> text) : IDisposable
{
    private IDisposable? _binding;
    private IUiControl? _mountedControl;
    private nint _mounted;

    /// <summary>Call each frame: attaches the tooltip to the button the slot has now.</summary>
    public void OnFrame()
    {
        IUiControl? window = slot.Control;
        nint handle = window?.NativeHandle ?? 0;
        // A remount within one LECE tick can reuse the address, but always comes with a new wrapper.
        if (handle == _mounted && ReferenceEquals(window, _mountedControl)) return;
        Release();
        _mounted = handle;
        _mountedControl = window;
        if (window is null || handle == 0) return;
        // The button itself is what the hover reports (as LECE does for its own slot tooltips).
        IUiControl target = (IUiControl?)window.Find<IButton>("btn") ?? window;
        _binding = tooltips.AttachTooltip(target, () => TooltipContent.FromLines(text(), []));
    }

    private void Release()
    {
        _binding?.Dispose();
        _binding = null;
    }

    public void Dispose()
    {
        Release();
        _mounted = 0;
        _mountedControl = null;
    }
}
