using DualMod.AllTheCommands.Shared;

namespace DualMod.AllTheCommands.Server;

/// <summary>
/// Who may use the window, checked by every request handler: a player in game, with the chat command table a typed line
/// gets. LocalExile has no permission model of its own, so this is the same gate typing has; making an item also needs
/// that player's /item, so the window never makes items for someone who could not type /item.
/// </summary>
public sealed class ServerAccess(ICommandHost host, bool enabled = true)
{
    /// <summary>Why nobody may use the window: the server's <c>enabled</c> setting is off. Null when it is on.</summary>
    public string? Off => enabled ? null : "All The Commands is turned off on this server (setting enabled).";

    /// <summary>Why the player on this connection may not use the window, or null when they may.</summary>
    public string? Refusal(string connectionId) => Off ?? Commands(connectionId).Error;

    /// <summary>Why the player on this connection may not make items, or null when they may.</summary>
    public string? ItemRefusal(string connectionId)
    {
        if (Off is { } off) return off;
        var (commands, error) = Commands(connectionId);
        if (commands is null) return error;
        return commands.Any(c => c.Name.Equals("item", StringComparison.OrdinalIgnoreCase))
            ? null
            : "Making items needs GM Commands' /item.";
    }

    // shortcut: builds the player's command table on every request (cheap, nothing runs); cache per connection if it shows up in profiles.
    private (IReadOnlyList<CommandInfo>? Commands, string? Error) Commands(string connectionId)
    {
        var (commands, error) = host.GetCommands(connectionId);
        return (commands, commands is null ? error ?? "The commands are not available." : null);
    }
}
