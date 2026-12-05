# Dao of Creation - Backlog

Open work (no TODO notes in the code: write them here). Done work leaves this page: its behaviour goes to
[01-Features](01-Features.md), what was measured or decided on the way to [Measured and decided](#measured-and-decided).

## Open

| Item | Notes |
|---|---|
| Special effects: next phases | phase 1 made (zones, Soul Chase, rooting, clone: 01-Features, TB-10). Next (docs 06-Special-Effects-Survey section 6): warding barrier (enemy projectiles removed / reflected: `BulletBase.Destroy` / `Reflect` work), silence zone, orbiting guard, mirror images (the taunt draws only part of the attacks: TB-09); balance of their prices and upkeep after play; the existing Pull field and the summons may take any effect (the rules of `SpecialFits` could apply to them too); a clone shares the WorldUnitData of its caster: watch what the battle writes on it |
| Combos: condition value | `ConditionValue` (50 %) is not chosen by the player: a choice in the fusion window |
| Taoist: cost of a hit | measured by TB-13 with Taoist 6.4.4 (ModLib `ProfileHelper`): `BattleRewardEventV2.OnBattleUnitHit` ~3.5 ms a hit (the `while (UpProperty(e))` loop over every training property on every hit, even when the player is not in it), `BattleModifyEvent.OnBattleUnitHitDynIntHandler` ~1.3 ms (its damage pipeline); the game itself ~0.2 ms. Agreed with the Taoist session (2026-12-04): return unless the player hits / is hit, the unlocked properties and their keys cached per battle with the smallest limit of each damage total, the damage window / trace only when shown, the stats of a unit cached per battle. Fixed in the Taoist repository; then rerun TB-13 here (before / after) |

## To check in play

The mod's numbers follow the game's own numbers and the unit tests; these need the play of people or a real battle.

| Item | Notes |
|---|---|
| Dao Insight: balance | the powers (by realm), the prices of the statuses / flaws and the caps follow the game's own numbers and unit tests (`Dots_WorthTheirPoints`), not the play of people: tune with the `balance-stats.json` players send (Helper/DocStats) |
| Dao Insight: summons | the monster list is made by rules (`3844723387/scripts/update-summon-list.py`: named plain monsters, one per name, spread over the HP range); nobody played every monster of it |
| Dao Insight: lotus seed | TG-04 uses a Red Lotus Seed through the game's `CopyMartial`; a seed grown in the game (its data) is not tested |
| Forged damage on a real boss | TB-07 checks a real boss of the game (BOSS by its config: control, manual drop, no cap), but the HP a forged hit takes is only reported: a hit made by the test (`ForgeBattle.Hit`, `BattleHelper.Hit`) on a boss called at level 10 takes nothing (its defense; the duel opponent mostly too); measure it in a real boss battle |
| Preview: parts played only in a battle | the preview of an effect (Dao Insight page 1, ModLib `EffectStage`) plays its timed parts and random directions; the parts driven by the battle - `EffectTraceTargetCtrl` (following a target unit), `EffectActivedCallCtrl` (called by the battle's code: a hit, a trigger) - stay where the prefab puts them, and a note under the preview says so (`EffectPreview.BattleOnlyNote`, TG-02). Replaying them (a moving dummy target) only if players find the note not enough |

## Measured and decided

Kept for the next changes: what the game does, found by the probes and the battle tests.

| Subject | Found / decided |
|---|---|
| Autotest: monsters of the place | 2026-12-02: the start spot of a new character may hold ~35 wild monsters (some shoot from afar): their hits stopped the player's shots (TB-03 "cast not made"), fired the heart arts (TB-12) and took the shots (TB-10); the battle scenarios clear them (`SkillForgeTestHelper.ClearWildMonsters`). The game puts `LoseControl` on the player for its own needs (the mod does not read it) |
| Combos: the game (TB-11, run 20261201-184950) | the game sends no `UseSkill` event for a forged attack (only `ForgeBattle.Cast` tells the heart arts: never twice); `AddState` again on a state that lasts keeps the later end, a shorter one changes nothing, but `DelState` + `AddState` ends at the first end (never renew that way); a bound (NotMove) unit is still pushed: knockback / pull / gravity / gale move a body by its size (TB-12: a spider 2.5, a bear 1.83, the guardian shield 0.55 of 2.5) and never a boss, a unit standing firm (Stoic) or a body above `PushMaxBodySize` |
| Combos: controls | the loop of heart arts is closed (a hit of a heart art, its ticks and reactions fire no heart art: `ForgeBattle.CurrentBook`; TB-12 run 20261201-215834-s2: every hit 1 fire with the guard, 7 without); a resistance of a stance shrugs off forged effects (only those of Dao Insight: the controls of the game's own arts are not seen). Decided: the cap stays per cast; bleed doubled by a push / pull is allowed; no immunity after a control (the resistance instead) |
| Combos: stage conditions, flaws | the conditions read the enemies in reach of the stage (`ConditionReach`), a status its own art makes sure of gives half the bonus, "previous stage hit" refused after a stage that never hits; a flaw gives back by how much it hurts the art (`FlawRelevance`), beyond the 2 dearest half. Wild and Blind turn the target point too |
| Combos: stacking mixed | a plain status and stacks of the same kind are two parts (own ends), the stronger counts (`MixedStrength`; TB-12) |
| Load of a crowded battle (TB-13) | 20 monsters with heart arts, a cast every 0.4 s (~160 forged hits a second), run 20261202-113931: frame 5.6 -> 32.8 ms (p95 182), almost all the game's own work for the forged hits (`MartialTool.HitDanagePow` about 5 ms a hit, effects made about 2 ms each); the mod's own 2.97 ms a frame (p95 19). Done: at most `MaxHitsPerFrame` game hits a frame (`HitCatchUpFrames`), units read once a frame, zones look every 0.1 s; 1.2.0: one handler a value for the timed raises / cuts (`ForgeBattle.AddFor`: a handler a call stayed on the value for the whole battle, read by the game at every use), the statuses kept by target (`ForgeStatuses.Has`, `Blocks`, `OutOfControl` read the unit's own). Old books that call monsters pay `SummonMpPercent` per monster: one above 100 % MP cannot be cast (told to the player, nothing paid) |
