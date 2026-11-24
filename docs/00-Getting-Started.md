# Getting started

Dao of Creation is a ModLib mod. ModLib (Workshop `3385996759`) provides `ModLib.dll`; the build compiles it from the
`GuiGuBaHuang-ModLib` submodule. Taoist (`3161035078`, [GuiGuBaHuang-Taoist](https://github.com/4azuo/GuiGuBaHuang-Taoist)) is the example mod: copy its patterns.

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
│   │   ├── Mod/                    one ModEvent per feature (+ AutoTestEvent: the in-game test runner)
│   │   ├── Object/ Enum/ Helper/   data classes, enums, helpers
│   │   └── AutoTest/               test framework + Scenarios/<Group>/<Id>_<Feature>.cs
│   ├── ModConf/                    mod_configs.json, _EventOrderIndex.json, *_localText.json (+ vi/ ...), game config overrides
│   ├── ModImg/                     images of the mod
│   ├── ModAssets/                  exported with the mod as they are
│   └── SteamImg/                   Workshop pictures (Preview.png, promo-<version>/)
├── debug/Mod_rLvJjS/               build output: ModCode/dll (committed), ModConf/ModImg (copied by the build)
├── scripts/                        build / deploy / compress / auto-build + settings.json
└── tests/                          scenarios.json, scenario-status.json
```

## Adding a feature

1. **Event**: `Mod/<Name>Event.cs`, a `ModEvent` with `[Cache(ModConst.<NAME>_EVENT, ...)]`
   ([Taoist docs/02-Events.md](https://github.com/4azuo/GuiGuBaHuang-Taoist/blob/main/docs/02-Events.md): CacheType Global/Local, WorkOn). Add the constant (`"DOC_<Name>Event"`) to
   `ModConst`, the file to `ModMain.csproj` and the id to `ModConf/_EventOrderIndex.json`.
2. **Settings**: a section of `mod_configs.json` + the same properties in `Object/ModStts.cs`, or an own config file
   (`<feature>_configs.json`, see Taoist's `JsonConfig<T>`).
3. **Texts**: `ModConf/<feature>_localText.json` (`en`, `ch`, `tc`, `kr`) and the locale folders (`vi/`...): `Translate/run.py`
   or by hand. Code: `GameTool.LS("doc_...")` / `ModTextHelper.LSF("doc_...", args)`.
4. **Game configs**: start from `<steamapps>/workshop/content/1468810/3385996759/SampleConfs/<Config>.json`, file `<feature>_<config>.json`.
5. **Tests**: a scenario class in `AutoTest/Scenarios/<Group>/` (`IScenarioDefinition`) + its entry in
   `3844723387/tests/scenarios.json` (`"promo"` for a Workshop picture); unit tests in `tests/UnitTests/DaoOfCreation/`
   for code without the game.
6. **Docs**: a row in `docs/DaoOfCreation/01-Features.md`.

Then: `3844723387/scripts/rebuild-and-deploy.ps1`, `scripts/run-unittests.ps1`, `scripts/game/run-autotest.ps1 -Scenario <ids>`.

## Version and release

- Version: `DAO_OF_CREATION_VERSION` in `Const/ModConst.cs` (read by the release scripts and the title screen button).
- `MODLIB_REQUIRED_VERSION`: lowest ModLib version; the title screen warns when the installed ModLib is older.
- Release: VS Code task "Release: Tag DaoOfCreation" (`scripts/create-release-tag.ps1`): the CI zips `debug/Mod_rLvJjS`
  into a GitHub release (and Nexus Mods when set up: `scripts/setup/setup-nexus.ps1`).
- Steam Workshop: deploy (`rebuild-and-deploy.ps1` copies `3844723387/` to the Workshop folder), then upload from the
  game's mod editor.
