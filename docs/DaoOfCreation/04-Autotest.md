# Dao of Creation - Autotest, unit tests and promotion pictures

The runner is ModLib's (`ModLib.AutoTest.AutoTestRunner`, [06-Shared-Tools](../../GuiGuBaHuang-ModLib/docs/06-Shared-Tools.md#autotest-in-the-game));
`Mod/AutoTestEvent.cs` is its Dao of Creation subclass. The details of the runner, the evidence and the parallel runs are
in [Taoist 04-Autotest](https://github.com/4azuo/GuiGuBaHuang-Taoist/blob/main/docs/Taoist/04-Autotest.md) (the reference mod). Differences:

- request file: `<game data>\mod\rLvJjS\autotest\request.json` (the Taoist runner, `nE7UL2`, is never started by our runs);
- `-Deploy` rebuilds `3844723387` and copies it with the ModLib build of the submodule (`"dependencies"` of `scripts/settings.json`) to the Workshop folder;
- TP-01 (new character) uses the `Common` difficulty (`TP01_NewCharacter.DIFFICULTY_NAME`), Sparse NPCs, no Taoist options;
- the baseline restored before every game scenario (`AutoTestRunner.KeepAlive.cs` of ModLib) has no Dao of Creation data yet:
  the player records of new features go into `CaptureModState` / `RestoreModState` of `AutoTestEvent` (see the Taoist runner);
- the effect galleries TE-01..03 of ModLib can run here too (`-Scenario TE-01`), they are not in `scenarios.json`;
- error reports of a run never reach the server of the players' reports: `AutoTestEvent.OnRequestLoaded` points
  `CrashReportHelper.ServerUrlOverride` (BugSplat) and the `Endpoint` of every mod (fpage.site) at a local `MockBugSplatServer`
  (TB-03 reports a banned effect of Dao Insight on purpose; before 1.0.04 these reports went to the players' BugSplat
  database `daoofcreation-ggbh`).

## Pieces

| Piece | Where |
|---|---|
| Scenario definitions (source of truth) | `3844723387/tests/scenarios.json` |
| Latest OK/NG per id | `3844723387/tests/scenario-status.json` |
| Scenario code | `3844723387/ModProject/ModCode/ModMain/AutoTest/Scenarios/<Group>/<Id>_<Feature>.cs`; shortcuts: `using static ModLib.AutoTest.AutoTestHelper;` / `TownTestHelper;` (ModLib 2.4.2: dramas, screen texts, Player, Npcs, towns, battles; `Store` = the ParameterStore of the mod), `AutoTest/SkillForgeTestHelper.cs` for this mod |
| Runner (game side) | `GuiGuBaHuang-ModLib/ModLib/AutoTest/` (`AutoTestRunner`, `AutoTestContext`, `ScenarioRegistry`), `Mod/AutoTestEvent.cs` (subclass) |
| Runner (script side) | `GuiGuBaHuang-ModLib/scripts/game/run-autotest.ps1`, `run-autotest-parallel.ps1`, `_autotest.ps1`, `_game.ps1`, `_slots.ps1` |
| Evidence | `logs/autotest/<yyyyMMdd-HHmmss>/` (results.json, screens, game-run logs, report.json) |
| Viewer | `logs/test-viewer/index.html` (`GuiGuBaHuang-ModLib/test-viewer/update-data.ps1 -Open`) |

## Running

```powershell
.\GuiGuBaHuang-ModLib\scripts\game\run-autotest.ps1 -Deploy                    # build + deploy, new character (TP-01), every auto scenario
.\GuiGuBaHuang-ModLib\scripts\game\run-autotest.ps1 -Save "AutoTest"           # on an existing save (no TP-01)
.\GuiGuBaHuang-ModLib\scripts\game\run-autotest.ps1 -Scenario TT-01,TG-01      # a subset
.\GuiGuBaHuang-ModLib\scripts\game\run-autotest.ps1 -Failed                    # only NG / NOT RUN ids
.\GuiGuBaHuang-ModLib\scripts\game\set-scenario-status.ps1 -Id TG-01 -Result OK -Note "checked by hand"
python scripts\game\export-scenarios-doc.py                # docs/DaoOfCreation/03-Test-Scenarios.md from scenarios.json
```

## Adding a scenario

1. `AutoTest/Scenarios/<Group>/<Id>_<Feature>.cs`: a class implementing `IScenarioDefinition` (`Id`, `Create()` returning a
   `Scenario` with `.Step(...)` / `.Wait(...)`); add it to `ModMain.csproj`.
2. Its entry in `3844723387/tests/scenarios.json` (`id`, `kind`, `feature`, `title`, `description`, `preconditions`,
   `steps`, `expected`).
3. `GuiGuBaHuang-ModLib/scripts/run-unittests.ps1` checks that the ids of the json and the classes match (`ConfigTests.Scenarios_JsonMatchesScenarioClasses`).

Id prefixes (run order): `TT` title screen, `TP` pre-test (new character), `TG` game, `TB` code-started battles,
`TX` time-changing, `TZ` ends the character; `kind: "tool"` scenarios run only when asked by id.

## Promotion pictures (Steam Workshop)

A scenario step can be a Workshop picture: a `"promo"` entry on the scenario in `scenarios.json`:

```json
"promoVersion": "1.0.00",
"promo": [ { "step": "title-buttons", "nth": 1, "name": "title-screen", "caption": "Dao of Creation on the title screen" } ]
```

`step` = the step label in lower case with `-` for spaces, `nth` = the n-th screenshot of that step.

```powershell
.\GuiGuBaHuang-ModLib\scripts\game\run-promo.ps1 -Deploy                       # runs the scenarios with promo pictures (no check panels, 1600x900)
python GuiGuBaHuang-ModLib\promo-viewer\update-data.py --open               # logs/promo-viewer/index.html: the pictures with their captions
```

The pictures go to `3844723387/ModProject/SteamImg/promo-<promoVersion>/promo_<scenario>_<name>.jpg` (Git LFS), then are
uploaded with the mod editor of the game. The description of the Workshop page (also shown on the title screen): `marketing/workshop-description-doc.bbcode`.
Preview images: `marketing/preview/preview.html` rendered by `marketing/preview/render.ps1` (Edge headless, 2x, as Taoist):
`ModProject/SteamImg/Preview.png` (1024 square, Steam Workshop) and `ModProject/ModProjectPreview.png` (1092 x 300, the title in the game's mod list).

Video clips: a step can film the game with `c.Clip(name, ms)` (ModLib `AutoTestContext.Clip`: ~30 frames a second, the scenario waits for "started"
in the frame folder before it plays the effect, see `Film` of `TR01_Promo.cs`) and a `"promo"` entry `{ "name": "clip-<name>", "clip": true }`:
collect-promo.ps1 encodes it to `logs/promo-clips/promo-<promoVersion>/promo_<scenario>_clip-<name>.mp4` (not deployed, not in git),
the footage of the marketing video (`marketing/video-1.0.0`, `npm run render`).

## Unit tests

`tests/UnitTests` (MSTest, net472): code that does not need the running game, plus consistency checks of the configs
(`DaoOfCreation/ConfigTests.cs`: JSON valid, `mod_configs.json` = `ModStts`, cache ids unique and prefixed, event order,
LocalText keys used in code exist, scenario ids). Run: `GuiGuBaHuang-ModLib\scripts\run-unittests.ps1` (builds first; `-NoBuild`, `-Filter`).
Results in `logs/unittests/<time>/`, shown by the test viewer (tab Unit tests).
