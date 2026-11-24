"""Effect catalog of the Skill Forge (SkillForgeEvent): GuiGuBaHuang-ModLib/docs/Effects/<kind>/index.json (effect galleries of
Taoist, labels of the effect viewer) -> 3844723387/ModProject/ModConf/skillforge_effectcatalog.json.
Run after the effects of ModLib are updated (new gallery, new labels).

usage: python 3844723387/scripts/update-effect-catalog.py
"""
import json, os

here = os.path.dirname(os.path.abspath(__file__))
repo = os.path.abspath(os.path.join(here, "..", ".."))
src = os.path.join(repo, "GuiGuBaHuang-ModLib", "docs", "Effects")
out = os.path.join(repo, "3844723387", "ModProject", "ModConf", "skillforge_effectcatalog.json")


def arr(v):
    return v if isinstance(v, list) else ([] if v in (None, "") else [v])


def first(e, *keys):
    """The user's assessment first (user-*), then the AI label (ai-*)."""
    for k in keys:
        v = e.get(k)
        if v not in (None, "", []):
            return v
    return None


items = []
for kind in ("Skill", "Unit", "Scenes"):
    p = os.path.join(src, kind, "index.json")
    if not os.path.exists(p):
        continue
    for e in json.load(open(p, encoding="utf-8-sig")):
        if e.get("visible") is False:
            continue
        asset = e.get("asset") or {}
        dur = e.get("durationMs", asset.get("durationMs", -1))
        loop = e.get("loop", asset.get("loop", False))
        items.append({
            "Kind": kind,
            "Name": e["name"],
            "Path": e["path"],
            "Note": first(e, "user-note", "ai-note") or "",
            "Element": arr(first(e, "user-element", "ai-element")),
            "Usage": arr(first(e, "user-usage", "ai-usage")),
            "Tags": arr(first(e, "user-tags", "ai-tags")),
            "Ideas": arr(first(e, "user-skill-ideas", "ai-skill-ideas")),
            "DurationMs": dur if isinstance(dur, (int, float)) else -1,
            "Loop": bool(loop),
            "Size": e.get("ai-size") or "",
            # what the effect shows (world units, measured by the gallery; 0: unknown)
            "Width": e.get("width") or 0,
            "Height": e.get("height") or 0,
            # share of the screen the effect covers (AI label; -1: unknown) - screen-wide effects are not forged
            "Coverage": e.get("ai-coverage") if e.get("ai-coverage") is not None else -1,
        })

with open(out, "w", encoding="utf-8", newline="\n") as f:
    json.dump(items, f, ensure_ascii=False, separators=(",", ":"))
counts = {}
for i in items:
    counts[i["Kind"]] = counts.get(i["Kind"], 0) + 1
print(", ".join(f"{k}: {v}" for k, v in counts.items()), f"({os.path.getsize(out) // 1024} KB) ->", out)
