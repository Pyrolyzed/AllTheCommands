namespace DualMod.AllTheCommands.Client.GmCommands;

/// <summary>A command run from the window, with the values its parameters had.</summary>
public sealed record RecentCommand(string Name, string Line, string[] Values);

/// <summary>The commands run last, newest first, each line once.</summary>
public sealed class RecentCommands
{
    public const int Kept = 10;

    private readonly List<RecentCommand> _all = [];

    public IReadOnlyList<RecentCommand> All => _all;

    public void Add(string name, string line, string[] values)
    {
        _all.RemoveAll(r => r.Line == line);
        _all.Insert(0, new RecentCommand(name, line, values));
        if (_all.Count > Kept) _all.RemoveRange(Kept, _all.Count - Kept);
    }
}

/// <summary>A row of the quick list: a heading (no entry), or a command to open, with the values to put in it.</summary>
public sealed record QuickRow(string Text, CommandEntry? Entry, string[]? Values = null);

/// <summary>The right column of a command that has no suggestions: what was run last, then more of the same category.</summary>
public static class QuickRows
{
    public static IReadOnlyList<QuickRow> Build(IReadOnlyList<RecentCommand> recent, IReadOnlyList<CommandEntry> entries, CommandEntry? current)
    {
        var rows = new List<QuickRow>();
        void Section(string heading, IEnumerable<QuickRow> section)
        {
            List<QuickRow> found = [.. section];
            if (found.Count == 0) return;
            rows.Add(new QuickRow(heading, null));
            rows.AddRange(found);
        }

        Section("Recent", recent.Select(r => new QuickRow(r.Line, entries.FirstOrDefault(e => e.Name == r.Name), r.Values))
            .Where(r => r.Entry is not null));
        if (current is null)
            Section("From each category", entries.DistinctBy(e => e.Category).Select(e => new QuickRow(e.Title, e)));
        else
            Section($"More in {current.Category}", entries.Where(e => e.Category == current.Category && e.Name != current.Name)
                .Select(e => new QuickRow(e.Title, e)));
        return rows;
    }
}
