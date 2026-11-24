# Dao of Creation - Autotest, unit tests and promotion pictures

The autotest framework is the one of Taoist (ported to `MOD_rLvJjS`): the details of the runner, the evidence and the
parallel runs are in [Taoist 04-Autotest](https://github.com/4azuo/GuiGuBaHuang-Taoist/blob/main/docs/Taoist/04-Autotest.md). Differences:

- request file: `<game data>\mod\rLvJjS\autotest\request.json` (the Taoist runner, `nE7UL2`, is never started by our runs);
- `-Deploy` copies only `3844723387` to the Workshop folder (ModLib comes from its Workshop subscription);
- TP-01 (new character) uses the `Common` difficulty (`TP01_NewCharacter.DIFFICULTY_NAME`), Sparse NPCs, no Taoist options;
- the baseline restored before every game scenario (`AutoTestEvent.KeepAlive.cs`) has no Taoist data: add the player
  records of new features to `PATH_DATA`.

## Pieces

| Piece | Where |
|---|---|
| Scenario definitions (source of truth) | `3844723387/tests/scenarios.json` |
| Latest OK/NG per id | `3844723387/tests/scenario-status.json` |
| Scenario code | `3844723387/ModProject/ModCode/ModMain/AutoTest/Scenarios/<Group>/<Id>_<Feature>.cs` |
| Runner (game side) | `Mod/AutoTestEvent.cs`, `AutoTest/AutoTestContext.cs` |
| Runner (script side) | `scripts/game/run-autotest.ps1`, `run-autotest-parallel.ps1`, `_autotest.ps1`, `_game.ps1`, `_slots.ps1` |
| Evidence | `logs/autotest/<yyyyMMdd-HHmmss>/` (results.json, screens, game-run logs, report.json) |
| Viewer | `test-viewer/index.html` (`scripts/update-test-viewer.ps1 -Open`) |

## Running

```powershell
.\scripts\game\run-autotest.ps1 -Deploy                    # build + deploy, new character (TP-01), every auto scenario
.\scripts\game\run-autotest.ps1 -Save "AutoTest"           # on an existing save (no TP-01)
.\scripts\game\run-autotest.ps1 -Scenario TT-01,TG-01      # a subset
.\scripts\game\run-autotest.ps1 -Failed                    # only NG / NOT RUN ids
.\scripts\game\set-scenario-status.ps1 -Id TG-01 -Result OK -Note "checked by hand"
python scripts\game\export-scenarios-doc.py                # docs/DaoOfCreation/03-Test-Scenarios.md from scenarios.json
```

## Adding a scenario

1. `AutoTest/Scenarios/<Group>/<Id>_<Feature>.cs`: a class implementing `IScenarioDefinition` (`Id`, `Create()` returning a
   `Scenario` with `.Step(...)` / `.Wait(...)`); add it to `ModMain.csproj`.
2. Its entry in `3844723387/tests/scenarios.json` (`id`, `kind`, `feature`, `title`, `description`, `preconditions`,
   `steps`, `expected`).
3. `scripts/run-unittests.ps1` checks that the ids of the json and the classes match (`ConfigTests.Scenarios_JsonMatchesScenarioClasses`).

Id prefixes (run order): `TT` title screen, `TP` pre-test (new character), `TG` game, `TB` code-started battles,
`TX` time-changing, `TZ` ends the character; `kind: "tool"` scenarios run only when asked by id.

## Promotion pictures (Steam Workshop)

A scenario step can be a Workshop picture: a `"promo"` entry on the scenario in `scenarios.json`:

```json
"promoVersion": "0.0.1",
"promo": [ { "step": "login", "nth": 1, "name": "title-screen", "caption": "Dao of Creation on the title screen" } ]
```

`step` = the step label in lower case with `-` for spaces, `nth` = the n-th screenshot of that step.

```powershell
.\scripts\game\run-promo.ps1 -Deploy                       # runs the scenarios with promo pictures (no check panels, 1600x900)
python scripts\update-promo-viewer.py --open               # promo-viewer/index.html: the pictures with their captions
```

The pictures go to `3844723387/ModProject/SteamImg/promo-<promoVersion>/promo_<scenario>_<name>.jpg` (Git LFS), then are
uploaded with the mod editor of the game. The Workshop text: `marketing/workshop-description.bbcode`.

## Unit tests

`tests/UnitTests` (MSTest, net472): code that does not need the running game, plus consistency checks of the configs
(`DaoOfCreation/ConfigTests.cs`: JSON valid, `mod_configs.json` = `ModStts`, cache ids unique and prefixed, event order,
LocalText keys used in code exist, scenario ids). Run: `scripts\run-unittests.ps1` (builds first; `-NoBuild`, `-Filter`).
Results in `logs/unittests/<time>/`, shown by the test viewer (tab Unit tests).
