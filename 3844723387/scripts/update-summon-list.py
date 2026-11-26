"""Summons of Dao Insight (pattern Summon): monsters of the game that can be called (named, plain - no transformation,
skill sign or object), from the SampleConfs of the ModLib submodule (BattleUnitAttr + BattleUnitBase + LocalText) ->
3844723387/ModProject/ModConf/skillforge_summons.json (id, base, model, hp, atk, move speed - 0: it stands still -, en name for the docs). Spread over the
hp range, one per name.

usage: python 3844723387/scripts/update-summon-list.py
"""
import json, os, glob

here = os.path.dirname(os.path.abspath(__file__))
out = os.path.abspath(os.path.join(here, "..", "ModProject", "ModConf", "skillforge_summons.json"))
# the SampleConfs of the ModLib submodule (the Workshop folder holds only the build output)
confs = os.path.abspath(os.path.join(here, "..", "..", "GuiGuBaHuang-ModLib", "3385996759", "SampleConfs"))
load = lambda n: json.load(open(os.path.join(confs, n + ".json"), encoding="utf-8-sig"))
attrs, bases = load("BattleUnitAttr"), {b["id"]: b for b in load("BattleUnitBase")}
texts = {t["key"]: t.get("en") for t in load("LocalText")}
MAX = 60

rows, seen = [], set()
for a in attrs:
    b = bases.get(a["baseID"])
    if a["name"] == "0" or a["unitDatas"] != "0" or b is None:
        continue
    if b["type"] != "1" or b["className"] not in ("0", "") or b["model"] in ("kong", "0") or b["immortal"] != "0":
        continue
    name = texts.get(a["name"])
    if not name or name == "0":
        continue
    if name in seen:
        continue
    try:
        hp, atk, speed = int(b["hp"]), int(b["atk"]), int(b["moveSpeed"])
    except ValueError:
        continue
    if hp <= 0 or atk <= 0:
        continue
    seen.add(name)
    rows.append({"Id": int(a["id"]), "Base": int(b["id"]), "Model": b["model"], "Hp": hp, "Atk": atk, "MoveSpeed": speed, "Name": name})

rows.sort(key=lambda r: r["Hp"])
if len(rows) > MAX:
    step = len(rows) / MAX
    rows = [rows[int(i * step)] for i in range(MAX)]
with open(out, "w", encoding="utf-8", newline="\n") as f:
    json.dump(rows, f, ensure_ascii=False, indent=1)
print(len(rows), "summons ->", out)
print([r["Name"] for r in rows[:12]])
