# Dao of Creation - Backlog

Open work (no TODO notes in the code: write them here).

| Item | Notes |
|---|---|
| Dao Insight: balance after play | the powers (by realm), the prices of the statuses / flaws and the caps follow the game's own numbers and unit tests (`Dots_WorthTheirPoints`), not the play of people: tune with the `balance-stats.json` players send (Helper/DocStats) |
| Dao Insight: summons | the monster list is made by rules (`3844723387/scripts/update-summon-list.py`: named plain monsters, one per name, spread over the HP range); nobody played every monster of it |
| Dao Insight: lotus seed | TG-04 uses a Red Lotus Seed through the game's `CopyMartial`; a seed grown in the game (its data) is not tested |
| Preview: other scripts | timed (`DelayActiveSubobject`) and random directions (`EffectRandomDireCtrl`) are played (ModLib `EffectStage`); `EffectTraceTargetCtrl` / `EffectActivedCallCtrl` need the battle (a target unit, callbacks of its code): their parts stay where the prefab puts them; the scripts removed are logged by TG-02 (`EffectStage.RemovedScripts`): look there for one worth replaying |
| TB-03: cast not made | once (run 20261126-010724) the forged spell was not cast in 20 s; the step now logs every try (`tries of the forged spell`: shots seen by the patch, slot, cooldown, MP/HP, heart art fires): read it at the next failure |
| Forged damage on a real boss | TB-07 checks a real boss of the game (BOSS by its config: control, manual drop, no cap), but the HP a forged hit takes is only reported: a hit made by the test (`ForgeBattle.Hit`, `BattleHelper.Hit`) on a boss called at level 10 takes nothing (its defense; the duel opponent mostly too); measure it in a real boss battle |
| Supporter key: in the game | not seen in the game yet: the key window (layout, QR, Paste, Save), the description window (supporter block at the top right, License key link), the share notice, a renewal from the game (Mono HttpClient); TT-01 checks the description window |
| Supporter key: saves without key | a save with forged arts loaded once the key ended (DOC not loaded, its configs not loaded): check what the game does with the forged books and skills |
