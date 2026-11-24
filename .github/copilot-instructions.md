## Project Context

- **3844723387** - Dao of Creation mod (namespace `MOD_rLvJjS`, uses ModLib)
- **GuiGuBaHuang-ModLib** (submodule) - ModLib (its build ModLib.dll used here), docs, shared scripts and tools; its own instructions: `GuiGuBaHuang-ModLib/.github/`
- **3844723387/CodeArtifacts** - third-party DLLs of ModLib copied into the build
- **Taoist** (github.com/4azuo/GuiGuBaHuang-Taoist) - the example mod

## Working Principles

### Structure
- **ModConf/** - JSON configs (name as `*_<original>.json`, reference SampleConfs)
- **ModCode/** - C# source (compiles to `debug/Mod_rLvJjS/ModCode/dll/`); every file listed in `ModMain.csproj`
- **SampleConfs/** - Templates for all config types (`GuiGuBaHuang-ModLib/3385996759/SampleConfs`)

### Guidelines
- Read instruction files before modifying matching code
- Event cache ids start with `DOC_` and are listed in `_EventOrderIndex.json`
- Use existing Helper utilities (ModLib, Taoist patterns) before creating new ones
- Check SampleConfs when working with configs
- Use `*_localText.json` for all user-facing text (keys `doc_...`, ids `-1200000000` and down)

### Workflow
- Use `3844723387/scripts/rebuild-and-deploy.ps1` for build/deploy (or `GuiGuBaHuang-ModLib/scripts/rebuild-and-deploy-all.ps1`)
- Unit tests: `GuiGuBaHuang-ModLib/scripts/run-unittests.ps1`; autotest in the game: `GuiGuBaHuang-ModLib/scripts/game/run-autotest.ps1`
- Batch independent operations when possible

## Documentation

- **docs/README.md** - map; **GuiGuBaHuang-ModLib/docs/guide/00-Getting-Started.md** - setup and structure
- **docs/DaoOfCreation/** - overview, features, configs, test scenarios, autotest/promo, backlog
- **GuiGuBaHuang-ModLib/docs/guide/** - making a mod with ModLib (ModMain, events, configs, LocalText, helpers, debug, build); Taoist (github.com/4azuo/GuiGuBaHuang-Taoist) is the reference mod
- **GuiGuBaHuang-ModLib/docs/** - ModLib architecture, event reference, cache, built-in events, UI framework, SampleConfs list

Reference appropriate docs when answering questions.
