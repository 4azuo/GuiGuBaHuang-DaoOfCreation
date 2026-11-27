# Getting started

Dao of Creation is a ModLib mod. ModLib (Workshop `3385996759`) provides `ModLib.dll`: the build committed in the
`GuiGuBaHuang-ModLib` submodule (`3385996759/debug/Mod_flQrxq/ModCode/dll/`), with the shared tools and the guide of
writing a mod with ModLib ([GuiGuBaHuang-ModLib/docs/guide](../GuiGuBaHuang-ModLib/docs/guide/00-Getting-Started.md)). Taoist (`3161035078`, [GuiGuBaHuang-Taoist](https://github.com/4azuo/GuiGuBaHuang-Taoist)) is the example mod: copy its patterns.

Setting up a new machine: [INSTALLATION.md](../INSTALLATION.md).

## Ids

| What | Value |
|---|---|
| Steam Workshop id (project folder) | `3844723387` |
| Mod id (`soleID` of `ModProject.cache`), CacheId of `ModMain` | `rLvJjS` |
| Namespace / assembly | `MOD_rLvJjS` (`MOD_rLvJjS.dll`) |
| Build folder (loaded by the game) | `3844723387/debug/Mod_rLvJjS/` |
| Event cache ids | `DOC_<Name>` (shared with every loaded mod: never a plain `AutoTestEvent`...) |
| LocalText | keys `doc_...`, ids `-1200000000` and down (one block of 1000 per file) |

## Project structure

```
3844723387/
├── ModProject/                     the game's mod project (ModProject.cache, ModData.cache: editor data)
│   ├── ModCode/ModMain/            C# (ModMain.sln, ModMain.csproj lists every file)
│   │   ├── ModMain.cs              entry class (ModChild)
│   │   ├── Const/ModConst.cs       version, required ModLib version, event cache ids
│   │   ├── Mod/                    one ModEvent per feature (+ AutoTestEvent: subclass of ModLib's test runner)
│   │   ├── Object/ Enum/ Helper/   data classes, enums, helpers
│   │   └── AutoTest/               helpers + Scenarios/<Group>/<Id>_<Feature>.cs (runner: ModLib.AutoTest)
│   ├── ModConf/                    mod_configs.json, _EventOrderIndex.json, *_localText.json (+ vi/ ...), game config overrides
│   ├── ModImg/                     images of the mod
│   ├── ModAssets/                  exported with the mod as they are
│   └── SteamImg/                   Workshop pictures (Preview.png, promo-<version>/)
├── debug/Mod_rLvJjS/               build output: ModCode/dll (committed), ModConf/ModImg (copied by the build)
├── scripts/                        settings.json + wrappers of the shared build / deploy scripts of ModLib
└── tests/                          scenarios.json, scenario-status.json
```

## Adding a feature

1. **Event**: `Mod/<Name>Event.cs`, a `ModEvent` with `[Cache(ModConst.<NAME>_EVENT, ...)]`
   ([guide/02-Events.md](../GuiGuBaHuang-ModLib/docs/guide/02-Events.md): CacheType Global/Local, WorkOn). Add the constant (`"DOC_<Name>Event"`) to
   `ModConst`, the file to `ModMain.csproj` and the id to `ModConf/_EventOrderIndex.json`.
2. **Settings**: a section of `mod_configs.json` + the same properties in `Object/ModStts.cs`, or an own config file
   (`<feature>_configs.json`, see Taoist's `JsonConfig<T>`).
3. **Texts**: `ModConf/<feature>_localText.json` (`en`, `ch`, `tc`, `kr`) and the locale folders (`vi/`...): `GuiGuBaHuang-ModLib/Translate/run.py`
   or by hand. Code: `GameTool.LS("doc_...")` / `LocalTextHelper.LSF("doc_...", args)` (ModLib).
4. **Game configs**: start from `GuiGuBaHuang-ModLib/3385996759/SampleConfs/<Config>.json`, file `<feature>_<config>.json`.
5. **Tests**: a scenario class in `AutoTest/Scenarios/<Group>/` (`IScenarioDefinition`) + its entry in
   `3844723387/tests/scenarios.json` (`"promo"` for a Workshop picture); unit tests in `tests/UnitTests/DaoOfCreation/`
   for code without the game.
6. **Docs**: a row in `docs/DaoOfCreation/01-Features.md`.

Then: `3844723387/scripts/rebuild-and-deploy.ps1`, `GuiGuBaHuang-ModLib/scripts/run-unittests.ps1`,
`GuiGuBaHuang-ModLib/scripts/game/run-autotest.ps1 -Scenario <ids>` (run from this repository).

## Version and release

- Version: `DAO_OF_CREATION_VERSION` in `Const/ModConst.cs` (read by the release scripts and the title screen button).
- `MODLIB_REQUIRED_VERSION`: lowest ModLib version; the title screen warns when the installed ModLib is older.
- Release: VS Code task "Release: Tag DaoOfCreation" (`GuiGuBaHuang-ModLib/scripts/release/create-release-tag.ps1`): the CI
  zips `debug/Mod_rLvJjS` and attaches the zip to a GitHub Release of the tag (private repository: only visible to its
  members; download it from Releases and publish it by hand).
  ModLib is released by its own repository: release it first when the mod needs a new ModLib.
- Steam Workshop: deploy (`rebuild-and-deploy.ps1` copies `3844723387/` to the Workshop folder), then upload from the
  game's mod editor.
