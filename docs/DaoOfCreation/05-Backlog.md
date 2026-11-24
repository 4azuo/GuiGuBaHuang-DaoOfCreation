# Dao of Creation - Backlog

Open work (no TODO notes in the code: write them here).

| Item | Notes |
|---|---|
| Design the features of Dao of Creation | write them in [01-Features](01-Features.md) with their scenarios |
| Workshop description | `marketing/workshop-description.bbcode` once the first features exist |
| First promotion pictures | `"promo"` entries in `3844723387/tests/scenarios.json`, then `GuiGuBaHuang-ModLib/scripts/game/run-promo.ps1` |
| Dao Insight: preview limits | the scripts of an effect are removed outside the battle (EffectCmdCtrl...): parts shown one after the other play at once |
| Dao Insight: aim | the stages aim along the direction of the shot of the game (mouse for the player): an NPC's aim, homing projectiles, pierce |
| Dao Insight: books of the dead | `Books` keeps the books of dead NPCs (NpcMaxBooks caps them): clean books nobody owns |
| Dao Insight: other copies | `LotusSwordSeed1001.CopyMartial` (lotus sword seed) is not patched: its copies lose their book |
| Dao Insight: Unit effects | only Skill effects have notes/tags (AI labels) in ModLib `docs/Effects`; label Unit effects too (Scenes are never forged) |
| Dao Insight: balance | damage measured once (TB-03, realm 1): check at higher realms, steps do no damage |
| Dao Insight: summons | the monster list (`3844723387/scripts/update-summon-list.py`) is picked by hand; the monsters follow the AI of the game (no order to stay near the caster) |
| Dao Insight: heart arts of NPCs | NPCs create heart arts with the battle start trigger only (`NpcCreate`): draw other triggers |
| Dao Insight: arena | the arena is a drama background of the game (ink picture); a real battle map (tiles) would need a battle scene |
