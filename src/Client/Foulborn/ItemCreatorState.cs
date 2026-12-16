using DualMod.AllTheCommands.Client.Ui;
using DualMod.AllTheCommands.Shared;

namespace DualMod.AllTheCommands.Client.Foulborn;

/// <summary>Which of the Item Creator's numbered steps are done.</summary>
public static class ItemSteps
{
    /// <summary>Step 1 is done once a unique or base is chosen, step 2 once the player added a modifier.</summary>
    public static (bool Chosen, bool HasMods) Of(FoulbornDraft draft)
    {
        bool chosen = draft.Unique is not null || draft.Base is not null;
        return (chosen, chosen && draft.Mods.Any(m => m.Added));
    }
}

/// <summary>A modifier's short tag and its colour, as the game's tooltips colour that kind of line.</summary>
public sealed record ModTagInfo(string Text, string Colour)
{
    /// <summary>The tag as the item's own list shows it: a prefix or a suffix by its letter.</summary>
    public ModTagInfo Short => Text is "Prefix" or "Suffix" ? this with { Text = Text[..1] } : this;

    /// <summary>Which of the row's frames it goes in (<see cref="ModTag.Kinds"/>): each has a border of its colour.</summary>
    public string Kind => ModTag.Kinds[Math.Max(0, Array.IndexOf(ModTag.Colours, Colour))];
}

public static class ModTag
{
    /// <summary>gen_ui.py: modifier_row's row_tag_{kind} frames.</summary>
    public static readonly string[] Kinds = ["prefix", "suffix", "implicit", "fractured", "foulborn"];

    public const string PrefixColour = "rgb(127, 176, 255)";
    public const string SuffixColour = "rgb(155, 227, 143)";

    /// <summary>The colour of each of <see cref="Kinds"/>.</summary>
    public static readonly string[] Colours = [PrefixColour, SuffixColour, Theme.UniqueItem, Theme.FracturedMod, Theme.FoulbornMod];

    /// <summary>The tag of a modifier in the browser: what it would be on the item.</summary>
    public static ModTagInfo? OfPool(string pool, FbModInfo info) => pool switch
    {
        FoulbornPool.Mutated => new("Foulborn", Theme.FoulbornMod),
        FoulbornPool.UniqueImplicit or FoulbornPool.Corrupted or FoulbornPool.Eldritch or FoulbornPool.AnyImplicit => new("Implicit", Theme.UniqueItem),
        _ when info.Id.StartsWith("MutatedUnique", StringComparison.Ordinal) => new("Foulborn", Theme.FoulbornMod),
        _ => OfGeneration(info.Generation),
    };

    /// <summary>The tag of a modifier on the item; null for a unique's own explicits.</summary>
    public static ModTagInfo? Of(DraftMod mod)
    {
        if (mod.Fractured) return new("Fractured", Theme.FracturedMod);
        return mod.Role switch
        {
            FoulbornRole.Mutated => new("Foulborn", Theme.FoulbornMod),
            FoulbornRole.OwnImplicit or FoulbornRole.UniqueImplicit or FoulbornRole.CorruptedImplicit
                or FoulbornRole.EldritchImplicit or FoulbornRole.FreeImplicit => new("Implicit", Theme.UniqueItem),
            FoulbornRole.Affix or FoulbornRole.FreeExplicit => OfGeneration(mod.Info.Generation),
            _ => null,
        };
    }

    /// <summary>"Prefix" or "Suffix" for an affix generation; null for any other.</summary>
    public static ModTagInfo? OfGeneration(int generation) => generation switch
    {
        1 => new("Prefix", PrefixColour),
        2 => new("Suffix", SuffixColour),
        _ => null,
    };
}

/// <summary>How many of a side's affix slots are used, out of how many the item may have.</summary>
public sealed record SlotUse(int Used, int Max);

public static class SlotCount
{
    /// <summary>The item's prefixes and suffixes against its limits (1 each when magic), and its fractured and Foulborn
    /// modifiers. Free mode may go past a limit: Used is then over Max.</summary>
    public static (SlotUse Prefixes, SlotUse Suffixes, int Fractured, int Foulborn) Of(FoulbornDraft draft)
    {
        bool magic = draft.Rarity == "magic";
        int Count(int generation) => draft.Mods.Count(m => m.Role is FoulbornRole.Affix or FoulbornRole.FreeExplicit && m.Info.Generation == generation);
        return (new SlotUse(Count(1), magic ? 1 : draft.MaxPrefixes),
                new SlotUse(Count(2), magic ? 1 : draft.MaxSuffixes),
                draft.Mods.Count(m => m.Fractured),
                draft.Mods.Count(m => m.Role == FoulbornRole.Mutated));
    }
}
