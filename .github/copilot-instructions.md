## Project Context

- **3844723387** - Dao of Creation mod (namespace `MOD_rLvJjS`, uses ModLib)
- **GuiGuBaHuang-ModLib** (submodule) - ModLib source and docs; built with the mod (ModLib.dll)
- **3844723387/CodeArtifacts** - third-party DLLs of ModLib copied into the build
- **Taoist** (github.com/4azuo/GuiGuBaHuang-Taoist) - the example mod

## Working Principles

### Structure
- **ModConf/** - JSON configs (name as `*_<original>.json`, reference SampleConfs)
- **ModCode/** - C# source (compiles to `debug/Mod_rLvJjS/ModCode/dll/`); every file listed in `ModMain.csproj`
- **SampleConfs/** - Templates for all config types (`<steamapps>/workshop/content/1468810/3385996759/SampleConfs`)

### Guidelines
- Read instruction files before modifying matching code
- Event cache ids start with `DOC_` and are listed in `_EventOrderIndex.json`
- Use existing Helper utilities (ModLib, Taoist patterns) before creating new ones
- Check SampleConfs when working with configs
- Use `*_localText.json` for all user-facing text (keys `doc_...`, ids `-1200000000` and down)

### Workflow
- Use `3844723387/scripts/rebuild-and-deploy.ps1` for build/deploy (or `scripts/rebuild-and-deploy-all.ps1`)
- Unit tests: `scripts/run-unittests.ps1`; autotest in the game: `scripts/game/run-autotest.ps1`
- Batch independent operations when possible

## Documentation

- **docs/README.md** - map; **docs/00-Getting-Started.md** - setup and structure
- **docs/DaoOfCreation/** - overview, features, configs, test scenarios, autotest/promo, backlog
- **Taoist repository docs/** (github.com/4azuo/GuiGuBaHuang-Taoist) - making a mod with ModLib (ModMain, events, configs, LocalText, helpers, debug, build)
- **GuiGuBaHuang-ModLib/docs/** - ModLib architecture, event reference, cache, built-in events, UI framework, SampleConfs list

Reference appropriate docs when answering questions.
