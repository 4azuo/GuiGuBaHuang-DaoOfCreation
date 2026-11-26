# Dao of Creation - Backlog

Open work (no TODO notes in the code: write them here).

| Item | Notes |
|---|---|
| Dao Insight: balance after play | the powers (by realm), the prices of the statuses / flaws and the caps follow the game's own numbers and unit tests (`Dots_WorthTheirPoints`), not the play of people: tune with feedback |
| Dao Insight: Unit effects | their attributes and uses come from the words of their names (ModLib `scripts/game/label_unit_effects.py`), 344 of 1157 have one; nobody looked at them |
| Dao Insight: summons | the monster list (`3844723387/scripts/update-summon-list.py`) is picked by hand |
| Dao Insight: lotus seed | `LotusSwordSeed1001.CopyMartial` is patched and tested with a copy made by the test, not with a seed used in the game |
| Preview: other scripts | the parts timed by `DelayActiveSubobject` play in time (ModLib `EffectStage`); parts moved or shown by other scripts (`EffectTraceTargetCtrl`, `EffectActivedCallCtrl`...) are still shown at once |
| TB-03: cast not made | once (run 20261126-010724) the forged spell was not cast in 20 s; the same build passed twice after: cause not found |
| Boss drop in play | tested on a monster taken as a boss (TB-04), not on a real boss; controls on a real boss too |
