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
| Dao Insight: balance of the trade-offs | points / Dao Essence / damage cut of the statuses and flaws are first guesses (insight of a new character ~70): tune after play |
| Dao Insight: statuses on bosses | the states of the game (freeze, stun) may be ignored by bosses (Stoic): check, maybe shorter |
| Dao Insight: arena | the arena is a drama background of the game (ink picture); a real battle map (tiles) would need a battle scene |
| Effect preview in ModLib | `Helper/EffectPreview` (an effect shown outside the battle: own camera -> RenderTexture, frame, background) could be a ModLib helper for any mod (effect galleries, skill previews); its simulation is tied to `ForgeSim` / `ForgeStage`: split a generic stage (camera, frame, spawn by path, replay) from the cast of Dao Insight first |
| Options of the player need ModLib 2.2.39 in every mod | Each mod folder ships its own ModLib.dll and the first loaded wins: until Taoist (and any other ModLib mod) ships 2.2.39, `ModOptionsHelper` is missing and Dao of Creation leaves its options out (logged "DaoOfCreation-Options: not applied"); then: release ModLib 2.2.39, check the options in a run with Taoist |
| Taoist S&M Configs page for the options of the mods | Taoist side (its session): `ModOptionsHelper.LoadedOptions()` + `ModOptionsPage.AddPages` after page 4 of S&M Configs, `WriteValues` on OK |
| Damage of a forged hit before Taoist | TB-05: the game passes on far less than the hit value of a forged art (478 -> 7 for a new character); find how `MartialTool.HitDanagePow` reduces it, then check the balance with Taoist at higher realms |
