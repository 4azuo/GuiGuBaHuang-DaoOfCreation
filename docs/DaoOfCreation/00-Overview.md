# Dao of Creation - Overview

Dao of Creation (Workshop `3844723387`, mod id / CacheId `rLvJjS`, namespace `MOD_rLvJjS`) is a mod built on ModLib.
It can be loaded together with Taoist: every cache id is prefixed `DOC_`, the title screen button is one row below Taoist's.

Related docs: [01-Features](01-Features.md) · [02-Configs](02-Configs.md) · [03-Test-Scenarios](03-Test-Scenarios.md) · [04-Autotest](04-Autotest.md) · [05-Backlog](05-Backlog.md) · [06-Special-Effects-Survey](06-Special-Effects-Survey.md) · ModLib: [00-Architecture](../../GuiGuBaHuang-ModLib/docs/00-Architecture.md)

## Source layout (`3844723387/ModProject/ModCode/ModMain/`)

| Path | Content |
|---|---|
| `ModMain.cs` | `ModMain : ModChild` (`[Cache("rLvJjS")]`, `[ModOrder("_EventOrderIndex.json")]`). `OnLoadClass` loads `mod_configs.json` into `ModSettings`, logs the version, sets the crash report version. Free mod: no key (the supporter keys were removed in 1.0.03) |
| `Mod/UITitleScreenEvent.cs` | Title screen: version button (opens the cache folder of the mod), warning when ModLib is older than `MODLIB_REQUIRED_VERSION`; once per game start, the description of its Steam Workshop page (`WORKSHOP_URL`, downloaded by ModLib `HttpHelper.GetWorkshopDescription`, as Taoist) in the game's UITextInfoLong |
| `Mod/AutoTestEvent.cs` | In-game test runner (loaded only while `<game data>\mod\rLvJjS\autotest\request.json` exists) - see [04-Autotest](04-Autotest.md) |
| `Mod/SkillForgeEvent*.cs` (core, `.Window` 4 pages, `.Fusion`, `.Manuals`), `Mod/SkillForgePatches.cs`, `Mod/ForgedSkill.cs` | Dao Insight / Arts Fusion / manuals: effects, settings, show, create, fuse, forms; Harmony patches (shot replaced, effects comprehended, name, copies); forged steps |
| `Mod/ForgeHitEvent.cs` | Cap of a cast on a cultivator, after every mod (order 8000) |
| `Helper/EffectCatalogHelper.cs`, `Helper/EffectPreview.cs` | Effect catalog and skill icon tags of the mod (ModLib `EffectCatalog`, `SkillIconTags`; the rules of what is forgeable), preview of an effect / a whole cast outside battle |
| `Helper/ForgeFormula.cs`, `Helper/ForgeSim.cs`, `Helper/ForgeBattle.cs` | Numbers (cost, damage, quality, chances), one cast played by stages (battle and preview), casts in battle |
| `Helper/ForgeStatuses.cs`, `Helper/ForgeZones.cs`, `Helper/ForgePassives.cs`, `Helper/ForgeForms.cs` | Statuses, marks, reactions, resistances in battle; zones of the special effects; heart arts firing on their triggers; forms and manuals |
| `Helper/BattlePanel.cs`, `Helper/StatusIcons.cs`, `Helper/BlindOverlay.cs`, `Helper/ForgeUIHelper.cs` | Battle UI: the arts panel, the status icons, the dark screen of blind; look of the windows (text icons, colours, "?" buttons) |
| `Helper/DocApi.cs`, `Helper/DocStats.cs`, `Helper/DocAchievements.cs`, `Helper/SummonCatalogHelper.cs` | What other mods ask by reflection; balance numbers of the play; the achievements (ModLib `AchievementHelper`); monsters a Summon may call |
| `Object/ForgedBook.cs`, `Object/ForgeStage.cs`, `Object/ForgeBoosts.cs`, `Object/ForgeDraft.cs` | A forged martial art, its stages, its power options; a draft (and its share code) |
| `Enum/` | `ForgePatternEnum`, `ForgeShapeEnums` (paths, releases, layouts, arrays...), `ForgeStatusEnum`, `ForgeSealEnum`, `ForgeFlawEnum`, `ForgeTriggerEnum`, `ForgeConditionEnum` |
| `Object/ModStts.cs` | `mod_configs.json` |
| `Const/ModConst.cs` | Version (`DAO_OF_CREATION_VERSION`), required ModLib version, CacheIds of all events |
| `AutoTest/` | `Scenarios/<Group>/<Id>_<Feature>.cs` (found by ModLib `ScenarioRegistry`: `AutoTestScenarios.cs`), `SkillForgeTestHelper` (shortcuts of this mod); the runner and the shared shortcuts are ModLib's (`ModLib.AutoTest`: `AutoTestRunner`, `AutoTestHelper`, `TownTestHelper`, 2.4.2) |

ModConf (`3844723387/ModProject/ModConf/`): `mod_configs.json`, `_EventOrderIndex.json` (event order), `skillforge_effectcatalog.json` (effect catalog, made by
`3844723387/scripts/update-effect-catalog.py` from `GuiGuBaHuang-ModLib/docs/Effects`), `skillforge_icontags.json`, `skillforge_summons.json`,
`manual_itemProps.json`, `doc_options.json`, `crash_reports.json`, `*_localText.json` + translations in locale folders
(`de/ es/ fr/ ja/ la/ ru/ th/ vi/`), game config overrides `<feature>_<configName>.json` (all in [02-Configs](02-Configs.md)).

## Event order (`_EventOrderIndex.json`)

| Range | Group | Events |
|---|---|---|
| 1000-1999 | common | DOC_UITitleScreenEvent |
| 2000-2999 | skills | DOC_SkillForgeEvent |
| 3000-7999 | features | (one block of 1000 per group of features) |
| 8000-8999 | after the other mods | DOC_ForgeHitEvent (after Taoist's BattleModifyEvent 5030) |
| 9000 | tools | DOC_AutoTestEvent |
