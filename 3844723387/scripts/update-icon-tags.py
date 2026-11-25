"""Skill icons of Dao Insight (page 4: the icon of the book): the tags of the skill icons of the game (elements / weapons
each picture shows, GuiGuBaHuang-ModLib/docs/GameAssets/SkillIcons/tags.json: made by extract-game-assets.py --skills and
reviewed by hand) -> 3844723387/ModProject/ModConf/skillforge_icontags.json (icon -> tags). Only the icons suited to the
effect of the martial art are offered (SkillIconHelper).

usage: python 3844723387/scripts/update-icon-tags.py
"""
import json, os

here = os.path.dirname(os.path.abspath(__file__))
src = os.path.abspath(os.path.join(here, "..", "..", "GuiGuBaHuang-ModLib", "docs", "GameAssets", "SkillIcons", "tags.json"))
out = os.path.abspath(os.path.join(here, "..", "ModProject", "ModConf", "skillforge_icontags.json"))
# the 12 attributes of the game only (as the effects: GuiGuBaHuang-ModLib/scripts/classify-effect-elements.py): water is
# frost, poison is wood; light, dark, spirit, blood, none are no attribute of the game
GAME = ["blade", "spear", "sword", "fist", "palm", "finger", "fire", "frost", "thunder", "wind", "earth", "wood"]
ALIAS = {"water": "frost", "poison": "wood"}
tags = {}
for k, v in json.load(open(src, encoding="utf-8"))["tags"].items():
    tags[k] = []
    for t in v:
        t = ALIAS.get(t, t)
        if t in GAME and t not in tags[k]:
            tags[k].append(t)
with open(out, "w", encoding="utf-8", newline="\n") as f:
    f.write("{\n" + ",\n".join(f'  {json.dumps(k)}: {json.dumps(v)}' for k, v in sorted(tags.items())) + "\n}\n")
print(f"{len(tags)} icons ({sum(1 for v in tags.values() if not v)} without an attribute of the game) -> {out}")
