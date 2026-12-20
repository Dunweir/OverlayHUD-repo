"""Read-only check of all Native HUD locales and the English/Russian reference tables.
Run: uv run --with UnityPy==1.25.4 python tests/localization/verify-game-tables.py GAME_DATA
"""
import argparse
import json
import re
from pathlib import Path

import UnityPy

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("game_data", type=Path)
args = parser.parse_args()
bundles = args.game_data / "StreamingAssets/aa/StandaloneWindows64"
root = Path(__file__).resolve().parents[2]


def tables(pattern):
    matches = list(bundles.glob(pattern))
    if len(matches) != 1:
        raise ValueError(f"Expected exactly one bundle for {pattern}, got {matches}")
    return matches[0], [obj.read_typetree() for obj in UnityPy.load(str(matches[0])).objects
                        if obj.type.name == "MonoBehaviour"]


_, shared_tables = tables("localization-assets-shared_assets_all.bundle")
shared = next(t for t in shared_tables if t.get("m_TableCollectionName") == "HUD")
ids = {e["m_Key"]: e["m_Id"] for e in shared["m_Entries"]}
fixtures = json.loads((root / "assets/monster-localization.json").read_text(encoding="utf-8"))
upgrades = json.loads((root / "tests/localization/upgrade-names.json").read_text(encoding="utf-8"))
fixtures.update({e["key"]: {lang: e[lang] for lang in ("en", "ru")} for e in upgrades.values()})
# The retired desktop tests still use the November fixtures. The game has
# since revised these four labels (including the capitalization in TUMBLE_CLIMB).
for key, label in {
    "LAUNCH": "Рывок в кувырке", "TUMBLE_WINGS": "Парение в кувырке",
    "EXTRA_JUMP": "Дополнительный прыжок", "TUMBLE_CLIMB": "КарабканЬе в кувырке"
}.items():
    fixtures["STATS.UPGRADE." + key]["ru"] = label

hud = root / "overlay-hud"
registry = (hud / "NativeHudLanguage.cs").read_text(encoding="utf-8")
languages = dict(re.findall(r'\["([\w-]+)"\] = \("([\w-]+)",', registry))
if set(languages) != {f.stem for f in (hud / "Languages").glob("*.json")}:
    raise ValueError("Language catalogs do not match NativeHudLanguage")
game_tables = {}
for file in bundles.glob("localization-string-tables-*.bundle"):
    _, localized_tables = tables(file.name)
    table = next(t for t in localized_tables if t.get("m_Name", "").startswith("HUD_"))
    game_tables[table["m_Name"][4:]] = table
if set(languages.values()) != set(game_tables):
    raise ValueError(f"Game/HUD locale mismatch: {set(languages.values()) ^ set(game_tables)}")
for language, locale in languages.items():
    table = game_tables[locale]
    values = {e["m_Id"]: e["m_Localized"] for e in table["m_TableData"]}
    mismatches = []
    for key, expected in fixtures.items():
        value = values.get(ids.get(key))
        if not value or not value.strip() or value == key or (language in expected and value != expected[language]):
            mismatches.append(key)
    catalog = json.loads((hud / "Languages" / f"{language}.json").read_text(encoding="utf-8"))
    if catalog["Level"] != values[ids["LEVEL.HEADER"]]:
        mismatches.append("LEVEL.HEADER")
    if mismatches:
        raise ValueError(f"Invalid or mismatched entries in HUD_{locale}: {mismatches}")
    print(f"HUD_{locale}: {len(fixtures)} name keys and level heading verified")
