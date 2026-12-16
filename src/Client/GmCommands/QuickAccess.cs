using System.Text.Json;

namespace DualMod.AllTheCommands.Client.GmCommands;

/// <summary>
/// The commands the player put in Quick access, by name in the order they were added, in one JSON file outside the mod's
/// folder (a reinstall replaces that folder): %LOCALAPPDATA%\LocalExile\all-the-commands\quick-access.json.
/// </summary>
public sealed class QuickAccess(string path)
{
    private List<string>? _names;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LocalExile", "all-the-commands", "quick-access.json");

    /// <summary>The last load or save problem, or null.</summary>
    public string? LastError { get; private set; }

    public IReadOnlyList<string> Names => _names ??= Read();

    public bool Has(string name) => Names.Contains(name);

    /// <summary>The chosen commands the server has. One of a mod that is off now stays in the file.</summary>
    public IReadOnlyList<CommandEntry> Of(IReadOnlyList<CommandEntry> commands) =>
        [.. Names.Select(n => commands.FirstOrDefault(c => c.Name == n)).OfType<CommandEntry>()];

    /// <summary>Adds the command at the end, or takes it out. False when it could not be saved (nothing changes then).</summary>
    public bool Toggle(string name) => Write(Has(name) ? [.. Names.Where(n => n != name)] : [.. Names, name]);

    private List<string> Read()
    {
        try
        {
            if (!File.Exists(path)) return [];
            return [.. (JsonSerializer.Deserialize<List<string?>>(File.ReadAllText(path)) ?? []).OfType<string>().Distinct()];
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            LastError = $"Quick access could not be read: {ex.Message}";
            return [];
        }
    }

    private bool Write(List<string> names)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(names));
            File.Move(temp, path, overwrite: true);
            _names = names;
            LastError = null;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LastError = $"Quick access could not be saved: {ex.Message}";
            return false;
        }
    }
}
