# Dao of Creation - Test scenarios

Source of truth: `3844723387/tests/scenarios.json` (this page is generated from it: `python scripts/game/export-scenarios-doc.py`).
Latest OK/NG result of every id: `3844723387/tests/scenario-status.json` (updated by `run-autotest.ps1`, manual results with `set-scenario-status.ps1`; view: `logs/test-viewer/index.html`, tab Scenario status).

## Ids

| Prefix | Kind | Executed by |
|---|---|---|
| `TT-nn` | auto, title screen | `AutoTestEvent` before the save is loaded |
| `TP-nn` | auto, pre-test | creates the new character used by the run (Common, Sparse NPCs); skipped with an existing save |
| `TG-nn` | auto, in game | `AutoTestEvent` after the save is loaded |
| `TB-01/02` | watch, battle | `AutoTestEvent` while you play battles (`-WatchBattles`) |
| `TB-03+` | auto, battle | `AutoTestEvent` starts the battle by code, hits/kills units, ends it and goes back to the map |
| `TX-nn` | auto, time-changing | `AutoTestEvent` last (skip time, currency reform, rebirth); the save is restored after the run |
| `TZ-nn` | auto, very last | ends the character (one-life); the save is restored after the run |

Each automatic check also gets an id `<scenario id>-<nn>` (e.g. `TG-04-02`) in `results.json`, the report and the status file, so a NG can be traced to the exact assertion.
Automatic scenario code: `3844723387/ModProject/ModCode/ModMain/AutoTest/Scenarios/<Group>/<Id>_<Feature>.cs` (one file per id).

**Test data**: use a dedicated copy of a save (mid game, in or near a town, a few NPCs around, some items in storage). The scenarios call mod functions on it (most changes are reverted, NPC exp is not).

## Automatic scenarios (8)

Field `replaces`: former manual ids now covered by the scenario.

| Id | Feature | Title | Preconditions | Expected | Code |
|---|---|---|---|---|---|
| TT-01 | UITitleScreenEvent | Title screen shows the Dao of Creation button and ModLib is compatible | Game started with ModLib and Dao of Creation enabled | 1. Button 'Dao of Creation &lt;version&gt;' exists<br>2. No 'not supported in ModLib' warning (ModLib &gt;= MODLIB_REQUIRED_VERSION) | `Title/TT01_TitleScreen.cs` |
| TP-01 | Pre-test (new character) | Create a new character (Common, Sparse NPCs, intro dismissed) | Title screen, a free save slot | 1. New save loaded on the map<br>2. Grade 1, difficulty Common<br>3. Save index of ModLib: save folder -&gt; player id | `Title/TP01_NewCharacter.cs` |
| TG-01 | ModMain | Dao of Creation settings and events are loaded in the save | Test save loaded (map screen) | 1. mod_configs.json deserialized<br>2. ModMain (rLvJjS) and DOC_AutoTestEvent loaded<br>3. DOC_UITitleScreenEvent unloaded in the save (WorkOn Global: removed by ModLib when the save is entered) | `Core/TG01_ModMain.cs` |
| TG-02 | SkillForgeEvent | Dao Insight: martial art tab button, 3 pages, arena preview, damage, create, refusals | Test save loaded (world map), a new character | 1. 'Dao Insight' and 'Arts Fusion (0/100)' right of 'Unlearn'<br>2. List of 14+ rows; the comprehended effects; arena background; description with icons; effect drawn outside the battle<br>3. Each kind filter lists only effects that suit it; screen-wide / not comprehended effects / not enough basis refused<br>4. Page 2 shows the numbers of the pattern only; a passive only size and duration; power options raise the power<br>5. Page 3: the 5 projectiles hit the target figure, hit numbers rise; skill icons of the game, one chosen<br>6. The book is in the bag with its name, description, kind, realm, quality, chosen base, power options; Dao Essence paid<br>7. No Dao Essence: Create disabled with the reason | `Skill/TG02_SkillForge.cs` |
| TG-03 | SkillForgeEvent | Dao Insight: learnt and taught martial arts keep their book | Test save loaded (world map), an NPC alive | 1. The 6 methods are patched<br>2. The learnt martial art has its book<br>3. The NPC knows the taught martial art with the same effect<br>4. A martial art that is not forged is never registered | `Skill/TG03_SkillForgeLearnTeach.cs` |
| TB-03 | ForgeBattle | Forged martial arts in a battle: the shot replaced, damage, step and passive effects, comprehension | Test save loaded (world map), an NPC alive | 1. Price of the power options paid (MP, HP); desperation refused above half HP; not enough MP refused<br>2. The passive shows its effect at the start of the battle<br>3. The forged spell replaces the shot of the game and damages the NPC<br>4. NPC forged attacks held by their cooldown (no cast every frame)<br>5. Its damage is in the range of the game's attack (x the spell multiplier)<br>6. The step plays its effect; comprehension points<br>7. Effects of the battle comprehended; no cast left after the battle | `Battle/TB03_ForgedSkillBattle.cs` |
| TG-04 | SkillForgeEvent | Dao Insight rules: Dao Essence, quality, comprehension chance, NPC martial arts | Test save loaded (world map), NPCs alive | 1. Dao Essence +yearly, capped<br>2. Odds add up to 100%, rolls around the mean, better with insight<br>3. Small chance, lower for a higher realm / quality, none without a cast<br>4. The NPCs learnt and may equip their martial art (their realm); few NPCs a year | `Skill/TG04_SkillForgeRules.cs` |
| TG-05 | SkillForgeEvent | Arts Fusion: locked, story, fuse two martial arts with their stages | Test save loaded (world map); the test lowers the realm needed | 1. Locked: the requirements are shown<br>2. The story option opens Arts Fusion<br>3. Not trained: refused with the reason<br>4. Only learnt martial arts listed, with game icons; the preview plays the 2 stages on the arena<br>5. The fused martial art has both stages, the best quality, is learnt; sources forgotten; Dao Essence paid | `Skill/TG05_ArtsFusion.cs` |
