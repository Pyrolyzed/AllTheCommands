using DualMod.AllTheCommands.Server;
using DualMod.AllTheCommands.Shared;
using LocalExile.Client.ServerBridge;
using Xunit;

namespace AllTheCommands.Server.Tests;

/// <summary>The window's size and text size (settings windowScale, textScale) as the server answers them.</summary>
public sealed class LookTests
{
    private sealed class NullSink : IGatewayPacketSink
    {
        public Task SendPacketAsync(string connectionId, ushort opcode, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SendChatReplyAsync(string connectionId, string text, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class Host(bool inGame) : ICommandHost
    {
        public (IReadOnlyList<CommandInfo>? Commands, string? Error) GetCommands(string connectionId) =>
            inGame ? ([new CommandInfo("help", "/help", [])], null) : (null, "The character is not in game.");

        public Task<CommandRunResult> RunAsync(string connectionId, string commandLine, CancellationToken cancellationToken) =>
            Task.FromResult(new CommandRunResult(true, []));

        public IEnumerable<ValueOption>? GetValues(string kind) => null;
    }

    private static AllTheCommandsServerMod Mod(bool inGame = true, bool enabled = true)
    {
        var host = new Host(inGame);
        return new AllTheCommandsServerMod(new ClientBridgeHost(new NullSink()), host, access: new ServerAccess(host, enabled));
    }

    [Fact]
    public void A_player_in_game_gets_the_settings()
    {
        LookResponse? look = Mod().BuildLook("c1", new LookRequest(7), 125, 110);
        Assert.Equal(new LookResponse(7, 125, 110), look);
    }

    [Theory]
    [InlineData(50, 10, 100, 100)]
    [InlineData(400, 900, AllTheCommandsProtocol.MaxWindowScale, AllTheCommandsProtocol.MaxTextScale)]
    public void Settings_out_of_range_are_kept_within_it(int window, int text, int expectedWindow, int expectedText)
    {
        LookResponse? look = Mod().BuildLook("c1", new LookRequest(1), window, text);
        Assert.Equal(expectedWindow, look?.WindowScale);
        Assert.Equal(expectedText, look?.TextScale);
    }

    [Fact]
    public void Out_of_game_or_with_the_mod_off_there_is_no_answer()
    {
        Assert.Null(Mod(inGame: false).BuildLook("c1", new LookRequest(1), 120, 120));
        Assert.Null(Mod(enabled: false).BuildLook("c1", new LookRequest(1), 120, 120));
    }

    [Fact]
    public void The_settings_file_declares_both_with_the_protocol_limits()
    {
        string? root = RepoRoot();
        if (root is null) return;
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "settings.json")));
        System.Text.Json.JsonElement settings = doc.RootElement.GetProperty("settings");
        foreach ((string key, int max) in new[] { ("windowScale", AllTheCommandsProtocol.MaxWindowScale), ("textScale", AllTheCommandsProtocol.MaxTextScale) })
        {
            System.Text.Json.JsonElement s = settings.GetProperty(key);
            Assert.Equal(AllTheCommandsProtocol.DefaultScale, s.GetProperty("default").GetInt32());
            Assert.Equal(AllTheCommandsProtocol.DefaultScale, s.GetProperty("min").GetInt32());
            Assert.Equal(max, s.GetProperty("max").GetInt32());
        }
    }

    private static string? RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "AllTheCommands.slnx"))) return dir.FullName;
        return null;
    }
}
