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
tags = json.load(open(src, encoding="utf-8"))["tags"]
with open(out, "w", encoding="utf-8", newline="\n") as f:
    f.write("{\n" + ",\n".join(f'  {json.dumps(k)}: {json.dumps(v)}' for k, v in sorted(tags.items())) + "\n}\n")
print(f"{len(tags)} icons -> {out}")
