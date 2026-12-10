# AllTheCommands

A mod for **LocalExile** (Path of Exile 3.29), built on **LECE** (LocalExile Client Extender) as a dual-side mod (Tier 2: server + client). It adds an in-game window that runs LocalExile commands with one click, and an Item Creator for Foulborn uniques and base items.

## Installing (players)

You need LocalExile 0.7.3-beta (Path of Exile client 3.29.3c or 3.29.3d) and, for most of the GM Commands tab, the `gm-commands` mod.

1. In Waypoint open **Mods → Browse**, add the repository `epitqvistor/AllTheCommands` and install **All The Commands**.

   Or install from a folder: download `all-the-commands-<version>.zip` from the [latest release](https://github.com/epitqvistor/AllTheCommands/releases/latest), unzip it, then in Waypoint open **Mods → My Mods**, click **⋮ More** next to the search box and choose **Install from folder**. Pick the unzipped folder, the one with `mod.json` in it.
2. When Waypoint asks, install and enable **LECE** (LocalExile Client Extender) and approve **raw access**. If LECE is off, turn on **Settings → Enable LECE client extender**. Without LECE only the server half runs and no window appears.
3. Close the game completely and start it again from Waypoint.

In game, the HUD menu (the menu holding Options and Social) has an **All The Commands** row, and **F8** opens the window. To make the window or its text bigger, see [Window size and text size](#window-size-and-text-size). If neither shows up, check that LECE is enabled and look in `logs\nativemods-shim.log`. To use another key, rebind "Toggle All The Commands" in the Pause Menu under Mods, in Options > Input, or in `Client/Mods/keybinds.json`; the menu row and the window's footer show the key bound now. The mod needs LECE 1.6.11 or later (HUD menu entries).

You don't need to copy the `Metadata/UI` files by hand: the installer puts them in `Client/Mods/all-the-commands/`.

## Requirements (building)

- .NET 10 SDK
- A clone of [LECE](https://github.com/LocalExile/LocalExile-ClientExtender) 1.6.11 or later next to this repository: `..\LocalExile-ClientExtender`. Pass a different path with `-p:LeceRoot=...`.
- LocalExile with client 3.29.3c or 3.29.3d and LECE enabled in Waypoint; without it the client does not load the mod's client half.

## Layout

```text
mod.json, settings.json   Waypoint manifest + settings
src/Shared/               protocol (message records, constants)
src/Server/               server half -> all-the-commands.dll (ServerBridge)
src/Client/               client half -> all-the-commands.Client.dll (Client.Sdk)
client/                   .ui files loaded into the client
tools/Installer/          installer (WaypointModInstaller from LECE)
scripts/deploy.ps1        build + validation + install
```

## Building and installing

```powershell
./scripts/deploy.ps1 -AuditOnly   # build and validate only, no changes to the game
./scripts/deploy.ps1              # install into D:\LocalExile-src (the LECE-enabled install, asks before granting raw access) + restart its game
./scripts/deploy.ps1 -NoRestart   # install without closing the game
./scripts/deploy.ps1 -AllowRawAccess   # same, without the raw-access question (unattended runs)
```

The server reloads the mod by itself (hot reload), so the script only restarts the client (`Game.patched.exe`) with the same `--patching-server` as the running game.

In game, open the window from the HUD menu (**All The Commands** row) or with its key (**F8** unless rebound). Insert is not used: LECE 1.5.0 reserves it for its own overlay.

## Window size and text size

Two settings in Waypoint, in the mod's settings, make the window bigger. Both are in percent, from 100 (the window as it always was, and the default) to 150, in steps of 5:

- **Window size** (`windowScale`): the whole window grows alike: panels, lists, rows, buttons and text. A line holds as many characters as before.
- **Text size** (`textScale`): the text grows by this much more, on top of the window size. Rows, lines, panels and the window grow taller with it so no line runs into the next, but not wider, so a line holds fewer characters; a text cut short shows in full when hovered. A fixed caption ("Clear", "Search commands") grows only as far as it still fits its box.

The window has to fit the screen: window size times text size stops at 150% for heights and text (the window is then about 1470 of the screen's 1600 UI units high), so at a window size of 150% a bigger text size changes nothing. At 150% the window is about 2190 units wide, which fits a 16:9 or 16:10 screen; on a 4:3 screen keep the window size at 145% or less.

They are the server's settings, so Waypoint shows them; the client half asks for them (`LookRequest`, which any player in game may send) each time an area is entered and each time the window opens. Changing one in Waypoint reloads the server half, and an open window is built again at the new size, on the tab it was showing. A server half older than 1.6.0 does not answer, and the window keeps its default look. With **Enable All The Commands** off the server answers nothing, so the window keeps the look it has.

How it works: at the default look nothing changes. Otherwise the client half serves its five `.ui` files through a LECE text patch (`IFileOverlayService.RegisterTextPatch`, [UiLayoutPatch.cs](src/Client/Ui/UiLayoutPatch.cs)) that multiplies every size, location and margin by the window's factor for its axis and gives every font an explicit size (`font = Fonts.SmallNormal, 35, false, false;`, the game's own syntax); the layout code sizes what it makes at runtime the same way ([UiScale.cs](src/Client/Ui/UiScale.cs)). Controls LECE makes itself (the tab strip, the drop-down lists, scrollbars) keep their own size and font. If the game ever refuses a scaled layout, the window opens again with the text boxes' text at its default size, then at the default look, and says so; changing a setting tries again in full.

## GM Commands tab

- The command list comes from the server: every chat command the character can type, from the `gm-commands` mod, the server's own modules (Atlas, Pantheon, Tattoos, Delve, vendors, the player commands such as `/played`), the Gateway's (`/mod`, `/reload` ...) and other mods (State Control, Zoom, PoB, Expanded Currencies, LE.trade, Vaalforged Scarabs). Clicking runs a command the same way as typing it in chat, and the reply shows in the window, in chat and as a notification.
- Commands are grouped into categories, with search, a category filter and hover tooltips.
- Parameters are set in text boxes and dropdowns. Item, monster, area, gem, stat, NPC and quest flag fields suggest values from the server's catalogues.
- Unique and radius jewels have a roll editor for choosing each modifier's value.
- Destructive commands (passive reset, kill, despawn, etc.) need a second click.
- `/gem` takes any level and quality (`/gem Herald of Ice 40 40`), in place of GM Commands' own (levels 1 to the gem's cap, quality 0 to 20); see [GemGatewayCommand.cs](src/Server/GemGatewayCommand.cs). A gem's level is worked out by the client from its experience, so it stops at the last level of the game's experience table for that gem (20 for most) plus one corrupted level: a higher level makes the gem at that level, corrupted, and says so. Quality is one byte, 0 to 255. It replaces `/gem` only for players who already have it, and only with **Enable All The Commands** on.
- How commands look and what parameters they take is described in [CommandCatalog.cs](src/Client/GmCommands/CommandCatalog.cs). A command missing from it still shows up, under "Other".

## Item Creator tab

- **Unique** mode starts from a unique (optionally only those with a Foulborn version); **Base** mode starts from an item base.
- The unique list's toggle also shows **legacy versions**: how a unique was before a patch changed it, with its old modifiers and roll ranges (for example "The Anvil (Pre 2.6.0)"). They come from [Path of Building Community](https://github.com/PathOfBuildingCommunity/PathOfBuilding)'s export data (MIT; item data © Grinding Gear Games), shipped in [legacy-uniques.tsv](src/Server/Foulborn/legacy-uniques.tsv). `python -I tools/gen_legacy_uniques.py --mods-db <LocalExile>/data/client.db` rewrites that table. The server offers only the versions this game's data can make, and it logs how many those are when the Creator first loads. Uniques whose versions depend on more than one choice (such as Eyes of the Greatwolf) and versions with a modifier the game no longer has are left out.
- **Legacy Foulborn modifiers**: a Foulborn modifier a patch made weaker is also listed with its old values, marked "(legacy, before 3.28.0)" (for example Choir of the Storm's "Mana is increased by 50% of Overcapped Lightning Resistance" or Deidbell's (25-50)% increased Warcry Buff Effect). They come from the PoE Wiki's unique pages, shipped in [foulborn-legacy-values.tsv](src/Server/Foulborn/foulborn-legacy-values.tsv).
- Offers only the modifiers the item can really have: Foulborn mutations, up to 3 unique implicits and affixes. Each value can be set by hand, at its minimum, maximum or at random, and one modifier can be empowered past its range.
- More pools in the modifier browser: **Essence mods** (the modifier each essence forces on the base's item class, any item level; they count as prefixes and suffixes), **Eldritch implicits** (Searing Exarch and Eater of Worlds, tiers 1-6, one of each, on normal, magic and rare helmets, body armours, gloves and boots) and **Corruption implicits** (the base's Vaal implicits at the item level, up to 2, only while the item is corrupted). The item keeps its own implicits next to them.
- A text cut to fit its place shows in full when hovered.
- Item level, quality, rarity, corruption and a Volatile Vaal toggle; presets can be saved and loaded.
- **Free mode** (the **Free: off/ON** button, off by default) is for testing and theorycrafting items the game's rules would refuse. It adds **ALL mods** pools (every modifier of the game data, as an explicit, an implicit or an enchantment, Foulborn ones included, and the scourge modifiers as scourge: LocalExile has no Blacksmith's Anvil) and lifts the limits on how many modifiers, families, duplicates and values. The item's own modifiers can be removed, any explicit can be fractured, quality goes up to 255, a base can be made unique, and the **Vestigial** and **Foulborn** flags are set by hand. The server still checks that the item and every modifier exist, and keeps each value within ±500,000 and the item's modifier-effect stats (explicit, prefix, suffix, unveiled) to 100% together, so stats summed over many items cannot overflow. The server only builds free-mode items, item codes included, when its **Allow Item Creator free mode** setting (`freeMode`, off by default) is on. With free mode off nothing changes.
- The window does only what the player could type in chat: each server request needs a chat command in the player's own table (`src/Server/ServerAccess.cs`, one table for every request). Making items and reading the Item Creator's and unique rolls' data need `/item`; free-mode items and item codes need `/item_give`; the command list and values need only to be in game, and a command runs only if it is in the player's table. This mod's own chat commands, `/voidstones` and `/atlas_all`, typed or run from the window, also need `/item`. A request without an entry, or a table the server cannot build, is refused.
- **Item codes** (free mode): **Export** copies the item as a text code (`ATC:{json}`: the unique or base, rarity, level, quality, flags, states, sockets and every enchantment, implicit and explicit by its Mods.dat id and values). **Import** reads one code onto the item, or many (one per line, for example a whole character) straight into the inventory; gem codes (`{"gem":"Precision","level":21,"quality":20}`) and plain items work too, and slash commands pasted with them are listed first and run, after the items, only once Import is clicked again (**Confirm**). Items that do not fit wait for the next Import. With nothing usable on the clipboard, Import reads `import.txt` next to the presets (`%LOCALAPPDATA%\LocalExile\all-the-commands\`). **Edit** loads the item held on the cursor; Generate then replaces it (only after the new item is in the inventory, starting from the held item so that everything a code does not carry is kept, such as scourge modifiers, the defence roll, a catalyst quality or socketed gems; the preview lists what is kept). An item with a modifier that has no Mods.dat id cannot be edited, and sockets are limited to what the base holds.
- The server's **Enable All The Commands** setting (`enabled`) off makes the server refuse every request of the window; the window shows why.
- The server checks every item against LocalExile's data and rules and builds it with the game's own code, so the preview and the generated item are the same.

## Adding a tab

Implement `ITabPage` ([src/Client/Ui/ITabPage.cs](src/Client/Ui/ITabPage.cs)) and add its factory to `TabFactories` in [AllTheCommandsClientMod.cs](src/Client/AllTheCommandsClientMod.cs).

## Tabs from other mods

Another client mod can add its own tab to the window without referencing this mod's assembly (every client mod loads in its own AssemblyLoadContext). The contract, `AllTheCommands.ExternalTabs.v1`, uses only BCL and LocalExile.Client.Sdk types ([src/Client/Ui/ExternalTabs.cs](src/Client/Ui/ExternalTabs.cs)):

- `AppDomain.CurrentDomain.GetData("AllTheCommands.ExternalTabs.v1")` is a `ConcurrentDictionary<string, object>`. Whoever comes first creates it under `lock (AppDomain.CurrentDomain)` and sets it with `SetData`; it is never removed.
- Entry `"tabs"` is a `ConcurrentDictionary<string, object>` from your mod id to `(string Title, Action<IUiControl> Build, Action Shown, Action<float> Frame, Action Closed)`. Add it in `Load`, remove it in `Unload`.
- Entry `"host"` is an `Action<string>` that shows a line in the window's footer. It is there while All The Commands is loaded.

The window reads the tabs each time it opens and puts them after its own, ordered by mod id. `Build` gets the tab's content container the first time the tab is selected (so a window opens without building every tab); `Shown` runs when the tab is selected, `Frame` once per game frame while the window is open and the tab has been built, and `Closed` when the window closes (only for a tab that was built). If a call throws, the error is logged, the tab shows "This tab failed: …" and the rest of the window keeps working. Put `"all-the-commands"` in your `nativeClient.depends` so your mod loads after this one.

## Debugging .ui files

When the game fails to load a layout, `logs\nativemods-shim.log` only shows `0xE06D7363`, with no line number. Then:

1. Split the file into pieces in `client/Metadata/UI/Mods/all-the-commands/probe/<name>.ui`. Each piece needs its own root id.
2. Install: `./scripts/deploy.ps1 -NoRestart`.
3. Start the game with the environment variable `ATC_UI_PROBE=<name1>,<name2>`. On the login screen the mod loads each piece and logs `[probe] OK/FAIL`.

Known 3.29 pitfalls: `max_length` on a `TextBox` breaks the parser, so set the limit in code with `ITextBox.MaxLength`. Declare text boxes as in the LECE examples: `font = Fonts[ "TextBox" ].Normal;` and `caret_colour = Colours.White;`.

## Contributing and license

Pull requests are welcome. [CONTRIBUTING.md](CONTRIBUTING.md) explains how to prepare one. The project is licensed under [MIT](LICENSE).
