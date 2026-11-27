# GuiGuBaHuang-DaoOfCreation

Dao of Creation, a mod for Gui Gu Ba Huang (鬼谷八荒), C# (.NET Framework 4.7.2) + MelonLoader/Harmony, built on ModLib.
Steam Workshop id 3844723387, mod id (soleID) `rLvJjS`: namespace `MOD_rLvJjS`, build folder `debug/Mod_rLvJjS`.

## Projects

- **3844723387** - Dao of Creation mod (this repository)
- **GuiGuBaHuang-ModLib** - submodule (public repo `4azuo/GuiGuBaHuang-ModLib`): ModLib sources `ModLib/`, its Workshop project
  `3385996759/` (SampleConfs, build output: the **ModLib.dll** referenced here, `3385996759/debug/Mod_flQrxq/ModCode/dll/`),
  docs (`docs/guide/`: writing a mod with ModLib) and the tools shared by the mods (scripts, viewers, Translate, unit test
  setup, the autotest runner `ModLib/AutoTest/`). ModLib is built and released in its own repository; a change there is
  committed and pushed in the submodule, then the new submodule commit is committed here (read `GuiGuBaHuang-ModLib/CLAUDE.md` first)
- **3844723387/CodeArtifacts/** - third-party DLLs of ModLib (MonoMod, Mono.Cecil, Newtonsoft...: Git LFS) copied into our build
- **GuiGuBaHuang-Taoist** - submodule (public repo `4azuo/GuiGuBaHuang-Taoist`, mod Taoist `3161035078`), read only here: the example mod to follow for features,
  configs, texts, autotest scenarios
- **SampleConfs** (templates of all game config types): `GuiGuBaHuang-ModLib/3385996759/SampleConfs`

## Structure

- **3844723387/ModProject/ModCode/ModMain/** - C# source (solution `ModMain.sln`): `Mod/` events, `Const/`, `Enum/`, `Helper/`,
  `Object/`, `AutoTest/` (`Scenarios/<Group>/<Id>_<Feature>.cs`, helpers; the runner is ModLib's `AutoTestRunner`, `Mod/AutoTestEvent.cs` is its Dao of Creation subclass)
- **3844723387/ModProject/ModConf/** - JSON configs (name as `<feature>_<original>.json`, reference SampleConfs),
  `mod_configs.json` (= `Object/ModStts.cs`), `_EventOrderIndex.json` (order of every event), `*_localText.json` + locale folders
- **3844723387/ModProject/ModImg/** - Assets; **SteamImg/** - Workshop pictures (promo)
- **3844723387/debug/Mod_rLvJjS/** - Build output (`ModCode/dll/` committed, `ModConf/`, `ModImg/` copied by the build)
- **3844723387/tests/** - `scenarios.json` (test scenarios + promo pictures), `scenario-status.json` (latest OK/NG)
- **3844723387/scripts/** - `settings.json` + 3-line wrappers of the shared build/deploy scripts (`GuiGuBaHuang-ModLib/scripts/project/`), `update-effect-catalog.py`, `update-summon-list.py`
- **scripts/** - `settings.json` (projects, dependencies: the ModLib of the submodule, and the mod for the shared tools: `modProject`, `modName`, `modId`), `setup/` (install, clone), `game/export-scenarios-doc.py`; every other script is shared in `GuiGuBaHuang-ModLib/scripts/` (run from this repository: it works on the git repository of the current folder)
- **license-worker/** - Cloudflare Worker of the supporter keys (Ko-fi webhook, claim page, renewal, share detection, revocation;
  `wrangler.toml`, `README.md`); ModLib `LicenseHelper` checks the keys, the private key never goes into the repository
- **tests/UnitTests/** - Unit tests (no game; shared setup `GuiGuBaHuang-ModLib/tests/UnitTests.props`); viewers generated into `logs/test-viewer/`, `logs/promo-viewer/`; translation: `GuiGuBaHuang-ModLib/Translate/` (cache `.translate-cache/` here)

## Guidelines

- Folder-specific rules live in `.claude/rules/` (Dao of Creation) and load automatically for matching files; for a change in ModLib, read `GuiGuBaHuang-ModLib/CLAUDE.md` and its `.claude/rules/` first
- Every event cache id starts with `DOC_` (cache ids are shared by all loaded mods: Taoist has its own `AutoTestEvent`,
  `UITitleScreenEvent`...) and has an entry in `_EventOrderIndex.json` (checked by the unit tests)
- New C# file: add it to `ModMain.csproj` (`<Compile Include=...>`, the project lists every file)
- Use ModLib helpers and the Taoist patterns before creating new ones; check SampleConfs when working with configs
- All user-facing text in `*_localText.json` (ids `-1200000000` and down, one block of 1000 per file, keys prefixed `doc_`)
- No TODO notes in code: write open work in `docs/DaoOfCreation/05-Backlog.md`
- Scenario `Create()` must not touch Il2Cpp game types (it also runs in the unit tests): game enums/types only inside steps

## Build & Deploy

Always build in Release. Run scripts with `powershell -NoProfile -ExecutionPolicy Bypass -File <script>`.

- Build: `3844723387/scripts/build-project.ps1` (clean + build: `rebuild-project.ps1`)
- Build + deploy to Steam Workshop: `3844723387/scripts/rebuild-and-deploy.ps1`; all projects: `GuiGuBaHuang-ModLib/scripts/rebuild-and-deploy-all.ps1`
- Auto-build watcher writes failures to `3844723387/scripts/auto-built-errors.log` (use `/fix-build-errors`)
- ModLib.dll: the build committed in the submodule (`git submodule update --init`; the DLLs are Git LFS files: `git lfs pull`). After a ModLib change: build it in the submodule (`GuiGuBaHuang-ModLib/3385996759/scripts/build-project.ps1`), commit its DLLs there, then build Dao of Creation; `MODLIB_REQUIRED_VERSION` of `Const/ModConst.cs` follows the ModLib version the mod needs
- Same scripts are exposed as VS Code tasks in `.vscode/tasks.json`
- Environment check: `GuiGuBaHuang-ModLib/scripts/setup/04-verify-environment.ps1` (many "missing type/member" build errors after a game
  update = stale `MelonLoader\Managed`, not code bugs)
- Release (each repository releases its own mod, ModLib first when the mod needs a new one): `GuiGuBaHuang-ModLib/scripts/release/create-release-tag.ps1` (tag `DaoOfCreation-<DAO_OF_CREATION_VERSION>` -> CI
  `.github/workflows/release.yml` zips `debug/Mod_rLvJjS`)

## Testing

- Unit tests (no game): `GuiGuBaHuang-ModLib/scripts/run-unittests.ps1` (`tests/UnitTests`; `-IncludeKnownIssues` runs the tests reproducing open bugs)
- Run the game and collect logs: `GuiGuBaHuang-ModLib/scripts/game/run-game.ps1` (e.g. `-UntilModLoaded -StopGame -Duration 600`); read
  `logs/game-runs/<latest>/summary.json` first, then `timeline.log`
- Autotest (scenarios + evidence): `GuiGuBaHuang-ModLib/scripts/game/run-autotest.ps1 -Deploy` -> evidence in `logs/autotest/<time>/`; OK/NG per
  scenario id in `3844723387/tests/scenario-status.json`. All results: `logs/test-viewer/index.html` (`GuiGuBaHuang-ModLib/test-viewer/update-data.ps1`).
  Prefer `-Scenario` / `-Failed` over full runs. New scenario = a class in `AutoTest/Scenarios/<Group>/` + an entry in `scenarios.json`
- Promo pictures (Steam Workshop): `"promo"` entries of `scenarios.json` taken by `GuiGuBaHuang-ModLib/scripts/game/run-promo.ps1` into
  `ModProject/SteamImg/promo-<version>/`; view: `logs/promo-viewer/index.html` (`GuiGuBaHuang-ModLib/promo-viewer/update-data.py --open`)
- Paths of game / Workshop / log folders: `GuiGuBaHuang-ModLib/scripts/open-folder.ps1 <target> -Print`
- Known bugs to check: `docs/Known-Issues.md`

## Documentation

Read the relevant doc before answering questions or making non-trivial changes:

- `docs/README.md` - Map of the documentation; `GuiGuBaHuang-ModLib/docs/guide/00-Getting-Started.md` - setup, structure, first feature
- `docs/DaoOfCreation/` - `00-Overview.md` (structure, ids, event order), `01-Features.md`, `02-Configs.md`,
  `03-Test-Scenarios.md`, `04-Autotest.md` (autotest, unit tests, promo), `05-Backlog.md`
- `GuiGuBaHuang-ModLib/docs/guide/` - how to make a mod with ModLib (`00-Getting-Started` .. `07-Build-Deploy`); the Taoist repository (https://github.com/4azuo/GuiGuBaHuang-Taoist) is the reference mod
- `GuiGuBaHuang-ModLib/docs/README.md` - ModLib internals (`00-Architecture` .. `05-Attributes-Objects`), `06-Shared-Tools.md` (the shared tools, what a mod repository provides);
  `GuiGuBaHuang-ModLib/docs/ModConf/00-SampleConfs-List.md` - index of the config samples
