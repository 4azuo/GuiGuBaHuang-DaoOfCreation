# Dao of Creation — a mod for Gui Gu Ba Huang (鬼谷八荒 / Tale of Immortal)

[![Steam Workshop](https://img.shields.io/badge/Steam%20Workshop-Dao%20of%20Creation-1b2838?logo=steam)](https://steamcommunity.com/sharedfiles/filedetails/?id=3844723387)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-support-ff5e5b?logo=ko-fi)](https://ko-fi.com/fouru)

> Work in progress (v0.0.1): the project skeleton (mod entry, title screen button, autotest, unit tests, promo, release CI).
> The features are listed in [docs/DaoOfCreation/01-Features.md](docs/DaoOfCreation/01-Features.md) as they are added.

## Install

- **Steam Workshop** (automatic updates): subscribe to [Dao of Creation](https://steamcommunity.com/sharedfiles/filedetails/?id=3844723387)
  and to [Fouru's ModLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3385996759) (v2.2.37 or newer).
- **Manual**: the zip of the [latest GitHub release](https://github.com/4azuo/GuiGuBaHuang-DaoOfCreation/releases/latest):
  copy its `Mod_rLvJjS` folder into the `ModExportData` folder of the game (and ModLib's `Mod_flQrxq`).
- ⚠ **Move ModLib to the TOP of your mod list**, then **restart the game**.
- Works together with [Taoist](https://steamcommunity.com/sharedfiles/filedetails/?id=3161035078).

## Repository

| Folder | What |
|---|---|
| `3844723387/` | the mod (Workshop id): `ModProject/` (code, configs, images, Steam pictures), `debug/Mod_rLvJjS/` (build output), `scripts/`, `tests/` (scenarios) |
| `GuiGuBaHuang-ModLib/` | submodule: ModLib (its build `ModLib.dll` used here), docs, the shared scripts, viewers, Translate, test setup |
| `scripts/` | `settings.json`, `setup/` (install); the scripts themselves are shared in `GuiGuBaHuang-ModLib/scripts/` (build, deploy, release, tests, game runs, autotest, promo) |
| `tests/UnitTests/` | unit tests (no game) |
| `logs/test-viewer/`, `logs/promo-viewer/` | results of the tests (every run, screenshots by step) and the Steam Workshop pictures (generated, not in git) |
| `GuiGuBaHuang-ModLib/Translate/` | translation of the `*_localText.json` files into the locale folders |
| `marketing/` | Steam Workshop / Nexus descriptions |
| `docs/` | documentation ([docs/README.md](docs/README.md)) |

## Development

Setup on a new machine: [INSTALLATION.md](INSTALLATION.md). Then:

```powershell
git clone --recurse-submodules https://github.com/4azuo/GuiGuBaHuang-DaoOfCreation.git
powershell -NoProfile -ExecutionPolicy Bypass -File .\3844723387\scripts\build-project.ps1        # build (Release)
powershell -NoProfile -ExecutionPolicy Bypass -File .\3844723387\scripts\rebuild-and-deploy.ps1   # build + copy to the Workshop folder
powershell -NoProfile -ExecutionPolicy Bypass -File .\GuiGuBaHuang-ModLib\scripts\run-unittests.ps1                   # unit tests
powershell -NoProfile -ExecutionPolicy Bypass -File .\GuiGuBaHuang-ModLib\scripts\game\run-autotest.ps1 -Deploy       # autotest in the game
powershell -NoProfile -ExecutionPolicy Bypass -File .\GuiGuBaHuang-ModLib\scripts\game\run-promo.ps1 -Deploy          # Workshop pictures
```

Every script is also a VS Code task (`.vscode/tasks.json`). Start with [GuiGuBaHuang-ModLib/docs/guide/00-Getting-Started.md](GuiGuBaHuang-ModLib/docs/guide/00-Getting-Started.md).

## License

Private, for supporters (donors) only: personal, non-commercial use; no sharing, no redistribution. See [LICENSE](LICENSE)
(GuiGuBaHuang-ModLib and the third-party libraries keep their own licenses).
