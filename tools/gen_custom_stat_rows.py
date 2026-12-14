"""Writes client/patches/all-the-commands.datpatch.json: one Mods row for each stat description no stock Mods row has
all the stats of, so the Item Creator's free mode can put any stat the game can word on an item.

    py tools/gen_custom_stat_rows.py [--localexile D:\\Games\\LocalExile\\LocalExile-Dev]

Reads the install's data/client.db (Stats, Mods, stat_descriptions). Each row carries the description's stats (all of
them: "Adds # to # Fire Damage" needs both), referenced by Stats Id ($lookup), with a 1-100 range (1-1 for a flag), no
spawn weights (nothing rolls it), Domain 1 (items), GenerationType 3 (unique). LECE's merger appends the rows to
Mods.datc64 and gives each a HASH16 (content-row-map.json); the server half registers the same rows
(CustomStatRowsGatewayHost.cs). Run it again after a client update.
"""
import argparse
import json
import re
import sqlite3
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
OUT = REPO / 'client' / 'patches' / 'all-the-commands.datpatch.json'
CLONE = 'LocalNoAttributeRequirementsUnique__1'   # a plain one-stat unique row, as Foreknowledge clones
MAX_STATS = 8
FLAG = 4                                          # Stats.Semantics


def scaling(stat):
    # FoulbornProtocol.IsScalingStat: free mode refuses these, so no row is made for them.
    return (stat in ('local_item_quality_+', 'local_implicit_modifier_magnitudes_doubled',
                     'local_implicit_modifier_magnitudes_tripled')
            or stat.endswith('_stat_magnitude_+%')
            or (stat.startswith('heist_enchantment_') and stat.endswith('_mod_effect_+%'))
            or ('_per_' in stat and stat.endswith('%_quality')))


# Mods known to append Mods rows (LocalExile-Mods' excitingitems, Foreknowledge); installed ones are found as well.
KNOWN_MODS_APPENDERS = ['excitingitems', 'foreknowledge']


def installed_mods_appenders(root):
    for patch in (root / 'Client' / 'Mods').glob('*/files/patches/*.datpatch.json'):
        try:
            doc = json.loads(patch.read_text(encoding='utf-8-sig'))
        except (OSError, ValueError):
            continue
        mod_id = doc.get('modId') or patch.parts[-4]
        if mod_id != 'all-the-commands' and 'Mods' in (doc.get('tables') or {}):
            yield mod_id


def descriptions(db):
    for (block,) in db.execute('select block from stat_descriptions'):
        lines = block.replace('\r', '').split('\n')
        for i, line in enumerate(lines):
            if line.strip() != 'description' or i + 1 >= len(lines):
                continue
            head = lines[i + 1].split()
            if len(head) >= 2 and head[0].isdigit():
                yield tuple(head[1:1 + int(head[0])])


def name_of(stats, used):
    base = 'AllTheCommandsStat_' + re.sub(r'[^A-Za-z0-9]+', '_', stats[0].replace('+%', '_pct').replace('%', '_pct')
                                          .replace('+', '_plus')).strip('_')
    name, n = base, 2
    while name.lower() in used:
        name, n = f'{base}_{n}', n + 1
    used.add(name.lower())
    return name


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--localexile', default=r'D:\Games\LocalExile\LocalExile-Dev')
    args = parser.parse_args()
    db = sqlite3.connect(f"file:{Path(args.localexile) / 'data' / 'client.db'}?mode=ro", uri=True)

    stat_by_row, semantics = {}, {}
    for row, stat_id, sem in db.execute('select _row, Id, Semantics from Stats'):
        stat_by_row[row] = stat_id
        semantics[stat_id] = sem
    keys = ', '.join(f'StatsKey{i}' for i in range(1, 9))
    carried = {}
    for row in db.execute(f'select {keys} from Mods'):
        stats = frozenset(stat_by_row[k] for k in row if k is not None and k in stat_by_row)
        for stat in stats:
            carried.setdefault(stat, []).append(stats)

    rows, seen, used = [], set(), set()
    for description in descriptions(db):
        if description in seen:
            continue
        seen.add(description)
        if len(description) > MAX_STATS or any(s not in semantics or scaling(s) for s in description):
            continue
        if any(all(s in have for s in description) for have in carried.get(description[0], [])):
            continue
        name = name_of(description, used)
        fields = {'Id': name, 'Name': '', 'Level': 1, 'Domain': 1, 'GenerationType': 3}
        for i in range(MAX_STATS):
            if i < len(description):
                flag = semantics[description[i]] == FLAG
                fields[f'StatsKey{i + 1}'] = f'$lookup:Stats:{description[i]}'
                fields[f'Stat{i + 1}Min'] = 1
                fields[f'Stat{i + 1}Max'] = 1 if flag else 100
            else:
                fields[f'StatsKey{i + 1}'] = None
        fields.update({'Families': [], 'TagsKeys': [], 'ImplicitTagsKeys': [], 'GrantedEffectsPerLevelKeys': [],
                       'SpawnWeight_TagsKeys': [], 'SpawnWeight_Values': [], 'GenerationWeight_TagsKeys': [],
                       'GenerationWeight_Values': [], 'CraftingItemClassRestrictions': []})
        rows.append({'key': 'atc_stat_' + name[len('AllTheCommandsStat_'):].lower(), 'cloneFromId': CLONE, 'fields': fields})

    # LECE's merger appends mods' rows in dependency order, then by mod id, and gives each row the next free HASH16.
    # Rows of mods merged before these would get new row indices and hashes, and items saved with them would change:
    # depending on every installed mod that appends Mods rows merges these last. Run this again after installing one.
    depends = sorted(set(KNOWN_MODS_APPENDERS) | set(installed_mods_appenders(Path(args.localexile))))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    patch = {'schemaVersion': 1, 'modId': 'all-the-commands', 'depends': depends, 'tables': {'Mods': {'append': rows}}}
    OUT.write_text(json.dumps(patch, indent=1) + '\n', encoding='utf-8', newline='\n')
    print(f'depends on {depends}; {len(rows)} rows ({sum(1 for r in rows if r["fields"]["StatsKey2"])} with several stats) -> {OUT}')


if __name__ == '__main__':
    main()
