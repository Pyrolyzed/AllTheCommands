using DualMod.AllTheCommands.Shared;

namespace DualMod.AllTheCommands.Server;

/// <summary>
/// Who may use the window, checked by every request handler: a player in game, with the chat command table a typed line
/// gets. LocalExile has no permission model of its own, so this is the same gate typing has; making an item also needs
/// that player's /item, so the window never makes items for someone who could not type /item.
/// </summary>
public sealed class ServerAccess(ICommandHost host, bool enabled = true, Action<string>? log = null)
{
    public const string CheckFailed = "The server could not check your commands; see the server log.";

    /// <summary>Why nobody may use the window: the server's <c>enabled</c> setting is off. Null when it is on.</summary>
    public string? Off => enabled ? null : "All The Commands is turned off on this server (setting enabled).";

    /// <summary>Why the player on this connection may not use the window, or null when they may.</summary>
    public string? Refusal(string connectionId) => Off ?? Table(connectionId).Error;

    /// <summary>Why the player on this connection may not make items, or null when they may.</summary>
    public string? ItemRefusal(string connectionId)
    {
        if (Off is { } off) return off;
        var (commands, error) = Table(connectionId);
        if (commands is null) return error;
        return commands.Any(c => c.Name.Equals("item", StringComparison.OrdinalIgnoreCase))
            ? null
            : "Making items needs GM Commands' /item.";
    }

    // shortcut: builds the player's command table on every request (cheap, nothing runs); cache per connection if it shows up in profiles.
    // Building the table runs every mod's command builder for the player: one that throws refuses the request instead
    // of failing the handler with no reply.
    /// <summary>The player's chat command table on this connection, or why there is none.</summary>
    public (IReadOnlyList<CommandInfo>? Commands, string? Error) Table(string connectionId)
    {
        try
        {
            var (commands, error) = host.GetCommands(connectionId);
            return (commands, commands is null ? error ?? "The commands are not available." : null);
        }
        catch (Exception ex)
        {
            log?.Invoke($"all-the-commands: checking the commands of {connectionId} failed: {ex}");
            return (null, CheckFailed);
        }
    }
}
