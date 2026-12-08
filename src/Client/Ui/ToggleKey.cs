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

    /// <summary>The HUD menu row's caption.</summary>
    public static string MenuLabel(string? key) => key is null ? Name : $"{Name} ({key})";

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
