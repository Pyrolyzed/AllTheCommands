#nullable enable
// /gem with any level and quality, in place of GM Commands' own (levels 1 to the gem's cap, quality 0 to 20). Compiled by
// LocalExile's ModHost against the live Gateway, like AllTheCommandsLocalExileEntry.cs; the rules are GemCommand.cs.
//
// Gateway APIs used (all public):
// - GameEvents.CommandsBuilding: every connection's command table is built for each command by running the builders in the
//   order they subscribed; ChatCommands.Add replaces a command of the same name. This builder replaces /gem only in a table
//   that already has one, so the same players have it, and it keeps itself after GM Commands' builder: it subscribes again
//   when it finds a builder after its own (GameEvents.CommandsBuilding.All, Revision), checked as each table is built and
//   as a player enters an area (GameEvents.PlayerEntered).
// - Game.ItemsFor(player).FindGem / Gem + ItemCatalog.Create + Game.ItemsOf + InstanceItems.InventoryChange: the delivery
//   GM Commands' /gem uses. Experience -1 is the level one past the gem's cap (ItemCatalog.GemType.Level), as the Item
//   Creator makes it (FoulbornGatewayHost.cs).

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DualMod.AllTheCommands.Server;
using GameServer.Core;
using GameServer.Core.Protocol.Instance;
using GameServer.Modding;

public sealed class GemGatewayCommand : IDisposable
{
    private readonly string _owner;
    private readonly object _gate = new();
    private readonly Func<ChatCommands, Player, ChatCommands> _builder;
    private IDisposable? _building;
    private readonly IDisposable _entered;
    private long _settled = -1;
    private bool _disposed;

    private GemGatewayCommand(string owner)
    {
        _owner = owner;
        _builder = Build;
        _building = GameEvents.CommandsBuilding.Add(owner, _builder);
        _entered = GameEvents.PlayerEntered.Add(owner, _ =>
        {
            KeepLast();
            return Task.CompletedTask;
        });
    }

    public static IDisposable Register(string owner) => new GemGatewayCommand(owner);

    private ChatCommands Build(ChatCommands commands, Player player)
    {
        KeepLast();
        // Only where GM Commands (or another mod) gave the player a /gem: the same players have this one.
        if (player is not null && commands.Usages.Any(c => c.Name.Equals(GemCommand.Name, StringComparison.OrdinalIgnoreCase)))
            commands.Add(GemCommand.Name, GemCommand.Usage, args => GiveAsync(player, args), "gem");
        return commands;
    }

    // Subscribes the builder again when another builder comes after it, so its /gem is the one a table ends with. Once per
    // change of the subscribers: a builder that stays after it (a league's, which always runs after the mods') is left.
    private void KeepLast()
    {
        var building = GameEvents.CommandsBuilding;
        if (Volatile.Read(ref _settled) == building.Revision) return;
        lock (_gate)
        {
            if (_disposed || _settled == building.Revision) return;
            var all = building.All.ToList();
            int mine = all.IndexOf(_builder);
            if (mine >= 0 && mine < all.Count - 1)
            {
                _building?.Dispose();
                _building = building.Add(_owner, _builder);
            }
            Volatile.Write(ref _settled, building.Revision);
        }
    }

    private static async Task GiveAsync(Player player, string[] args)
    {
        if (GemCommand.Parse(args, out string? error) is not var (query, level, quality))
        {
            await player.Commands!.Reply(error!);
            return;
        }
        var types = Game.ItemsFor(player);
        if (types.Error is { } catalogError)
        {
            await player.Commands!.Reply(catalogError);
            return;
        }
        if (types.FindGem(query) is not var (type, variant) || types.Gem(type) is not { } gem)
        {
            await player.Commands!.Reply($"No gem \"{query}\"");
            return;
        }
        if (!type.Supported)
        {
            await player.Commands!.Reply($"{variant.Name} has components the server cannot write yet: " +
                string.Join(", ", type.Components.Where(c => !Item.Supported.Contains(c))));
            return;
        }
        var plan = GemCommand.Decide(query, level, quality, gem.MaxLevel, variant.Name);
        var items = Game.ItemsOf(player);
        byte main = PlayerInventories.MainInventory;
        if (items.FreeCell(main, type.Width, type.Height, Game.ShapeOf) is not { } cell)
        {
            await player.Commands!.Reply("No room in the inventory");
            return;
        }
        var created = ItemCatalog.Create(type) with
        {
            GemExperience = plan.Corrupted ? -1 : gem.ExperienceFor(plan.Level),
            GemVariant = variant.Index,
            Quality = (byte)plan.Quality,
            Corrupted = plan.Corrupted,
        };
        var added = items.Put(main, new InventoryItem(items.NewItemId(), cell.X, cell.Y, created));
        await Program.Send(player, InstanceItems.InventoryChange(PlayerInventories.InventoryId(main), items.NextRevision(main), [], [added]),
            $"0x00bf inventory 1: /gem {variant.Name} (variant {variant.Index}) level {plan.Level}" +
            $"{(plan.Corrupted ? " corrupted" : "")}, {plan.Quality}% quality, experience {created.GemExperience}");
        await player.Commands!.Reply($"{variant.Name}: level {plan.Level}{(plan.Corrupted ? " (corrupted)" : "")}, " +
            $"{plan.Quality}% quality" + (plan.Note is { } note ? $" ({note})" : ""));
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _building?.Dispose();
            _building = null;
        }
        _entered.Dispose();
    }
}
