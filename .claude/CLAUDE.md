# GuiGuBaHuang-DaoOfCreation

Dao of Creation, a mod for Gui Gu Ba Huang (鬼谷八荒), C# (.NET Framework 4.7.2) + MelonLoader/Harmony, built on ModLib.
Steam Workshop id 3844723387, mod id (soleID) `rLvJjS`: namespace `MOD_rLvJjS`, build folder `debug/Mod_rLvJjS`.

## Projects

- **3844723387** - Dao of Creation mod (this repository)
- **GuiGuBaHuang-ModLib** - submodule, ModLib source and docs (public repo `4azuo/GuiGuBaHuang-ModLib`): `ModLib.csproj` is
  built with the mod (ProjectReference) and gives **ModLib.dll**. A change there is committed and pushed in the submodule,
  then the new submodule commit is committed here
- **3844723387/CodeArtifacts/** - third-party DLLs of ModLib (MonoMod, Mono.Cecil, Newtonsoft...: Git LFS) copied into our build
- **Taoist** (`github.com/4azuo/GuiGuBaHuang-Taoist`, not in this repository) - the example mod to follow for features,
  configs, texts, autotest scenarios
- **SampleConfs** (templates of all game config types): `<steamapps>/workshop/content/1468810/3385996759/SampleConfs` (ModLib installed from the Workshop)

## Structure

- **3844723387/ModProject/ModCode/ModMain/** - C# source (solution `ModMain.sln`): `Mod/` events, `Const/`, `Enum/`, `Helper/`,
  `Object/`, `AutoTest/` (in-game test runner + `Scenarios/<Group>/<Id>_<Feature>.cs`)
- **3844723387/ModProject/ModConf/** - JSON configs (name as `<feature>_<original>.json`, reference SampleConfs),
  `mod_configs.json` (= `Object/ModStts.cs`), `_EventOrderIndex.json` (order of every event), `*_localText.json` + locale folders
- **3844723387/ModProject/ModImg/** - Assets; **SteamImg/** - Workshop pictures (promo)
- **3844723387/debug/Mod_rLvJjS/** - Build output (`ModCode/dll/` committed, `ModConf/`, `ModImg/` copied by the build)
- **3844723387/tests/** - `scenarios.json` (test scenarios + promo pictures), `scenario-status.json` (latest OK/NG)
- **3844723387/scripts/** - Build/deploy scripts + `settings.json`
- **scripts/** - Scripts for all projects + `settings.json`; `scripts/game/` game runs + autotest; `scripts/setup/` first-time install
- **tests/UnitTests/** - Unit tests (no game); **test-viewer/**, **promo-viewer/** - HTML viewers; **Translate/** - localText translation

## Guidelines

- Folder-specific rules live in `.claude/rules/` and load automatically for matching files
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
- Build + deploy to Steam Workshop: `3844723387/scripts/rebuild-and-deploy.ps1`; all projects: `scripts/rebuild-and-deploy-all.ps1`
- Auto-build watcher writes failures to `3844723387/scripts/auto-built-errors.log` (use `/fix-build-errors`)
- ModLib.dll is built from `GuiGuBaHuang-ModLib` (`git submodule update --init`); the DLLs are Git LFS files (`git lfs pull`)
- Same scripts are exposed as VS Code tasks in `.vscode/tasks.json`
- Environment check: `scripts/setup/04-verify-environment.ps1` (many "missing type/member" build errors after a game
  update = stale `MelonLoader\Managed`, not code bugs)
- Release: `scripts/create-release-tag.ps1 -Target DaoOfCreation` (tag `DaoOfCreation-<DAO_OF_CREATION_VERSION>` -> CI
  `.github/workflows/release.yml` zips `debug/Mod_rLvJjS`)

## Testing

- Unit tests (no game): `scripts/run-unittests.ps1` (`tests/UnitTests`; `-IncludeKnownIssues` runs the tests reproducing open bugs)
- Run the game and collect logs: `scripts/game/run-game.ps1` (e.g. `-UntilModLoaded -StopGame -Duration 600`); read
  `logs/game-runs/<latest>/summary.json` first, then `timeline.log`
- Autotest (scenarios + evidence): `scripts/game/run-autotest.ps1 -Deploy` -> evidence in `logs/autotest/<time>/`; OK/NG per
  scenario id in `3844723387/tests/scenario-status.json`. All results: `test-viewer/index.html` (`scripts/update-test-viewer.ps1`).
  Prefer `-Scenario` / `-Failed` over full runs. New scenario = a class in `AutoTest/Scenarios/<Group>/` + an entry in `scenarios.json`
- Promo pictures (Steam Workshop): `"promo"` entries of `scenarios.json` taken by `scripts/game/run-promo.ps1` into
  `ModProject/SteamImg/promo-<version>/`; view: `promo-viewer/index.html` (`scripts/update-promo-viewer.py --open`)
- Paths of game / Workshop / log folders: `scripts/open-folder.ps1 <target> -Print`
- Known bugs to check: `docs/Known-Issues.md`

## Documentation

Read the relevant doc before answering questions or making non-trivial changes:

- `docs/README.md` - Map of the documentation; `docs/00-Getting-Started.md` - setup, structure, first feature
- `docs/DaoOfCreation/` - `00-Overview.md` (structure, ids, event order), `01-Features.md`, `02-Configs.md`,
  `03-Test-Scenarios.md`, `04-Autotest.md` (autotest, unit tests, promo), `05-Backlog.md`
- Taoist repository `docs/` (https://github.com/4azuo/GuiGuBaHuang-Taoist/blob/main/docs/README.md) - how to make a mod with ModLib (`01-ModMain` .. `07-Build-Deploy`)
- `GuiGuBaHuang-ModLib/docs/README.md` - ModLib internals (`00-Architecture` .. `05-Attributes-Objects`);
  `GuiGuBaHuang-ModLib/docs/ModConf/00-SampleConfs-List.md` - index of the config samples
