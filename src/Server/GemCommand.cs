namespace DualMod.AllTheCommands.Server;

/// <summary>The rules of this mod's <c>/gem</c> (GemGatewayCommand.cs), which takes the place of GM Commands' own: any level
/// and quality, made as close to them as a gem can be. The parts that need no Gateway types, so they can be tested.</summary>
/// <remarks>
/// A gem's level is not stored on the item: the client works it out from the gem's experience against the game's
/// ItemExperiencePerLevel table, so it stops at that table's last level (20 for most gems), and experience -1 is one past
/// it, the corrupted level (ItemCatalog.GemType.Level). Quality is one byte on the item.
/// </remarks>
public static class GemCommand
{
    public const string Name = "gem";

    public const string Usage = "/gem <name> [level] [quality] (a gem into the inventory at that level and quality, e.g. " +
        "/gem Herald of Ice 40 40; any level: past the gem's highest it is made at one past it, corrupted; quality 0 to 255)";

    public const int MaxQuality = byte.MaxValue;

    /// <summary>A gem to make: <see cref="Corrupted"/> is the level one past the gem's cap (experience -1);
    /// <see cref="Note"/> says what differs from what was asked.</summary>
    public readonly record struct Plan(string Query, int Level, bool Corrupted, int Quality, string? Note);

    /// <summary>Reads "&lt;name&gt; [level] [quality]": the trailing numbers (at most two) are the level, then the quality,
    /// as GM Commands' /gem reads them. Null with why when there is no name or a number is out of range.</summary>
    public static (string Query, int Level, int Quality)? Parse(string[] args, out string? error)
    {
        var numbers = new List<int>();
        while (args.Length > 1 && numbers.Count < 2 && int.TryParse(args[^1], out int n))
        {
            numbers.Insert(0, n);
            args = args[..^1];
        }
        error = null;
        if (args.Length == 0)
        {
            error = $"Which gem? {Usage}";
            return null;
        }
        int level = numbers.Count > 0 ? numbers[0] : 1, quality = numbers.Count > 1 ? numbers[1] : 0;
        if (level < 1) error = "The level is 1 or more.";
        else if (quality < 0) error = "The quality is 0 or more.";
        return error is null ? (string.Join(' ', args), level, quality) : null;
    }

    /// <summary>The gem as it can be made, for a gem whose experience table ends at <paramref name="cap"/>.</summary>
    public static Plan Decide(string query, int level, int quality, int cap, string gemName)
    {
        int made = Math.Clamp(level, 1, cap + 1), madeQuality = Math.Min(quality, MaxQuality);
        var notes = new List<string>();
        if (made < level) notes.Add($"{gemName} goes up to level {cap + 1} (one past its highest, corrupted)");
        if (madeQuality < quality) notes.Add($"quality goes up to {MaxQuality}%");
        return new Plan(query, made, made > cap, madeQuality, notes.Count > 0 ? string.Join("; ", notes) : null);
    }
}
