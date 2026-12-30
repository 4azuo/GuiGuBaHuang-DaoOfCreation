# Dao of Creation — a mod for Gui Gu Ba Huang (鬼谷八荒 / Tale of Immortal)

[![Steam Workshop](https://img.shields.io/badge/Steam-Workshop-1b2838?logo=steam)](https://steamcommunity.com/sharedfiles/filedetails/?id=3844723387)
[![Nexus Mods](https://img.shields.io/badge/Nexus%20Mods-Dao%20of%20Creation-d98f40)](https://www.nexusmods.com/taleofimmortal/mods/93)
[![Discord](https://img.shields.io/badge/Discord-community-5865F2?logo=discord&logoColor=white)](https://discord.gg/42Qw4jH8Ru)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-support-ff5e5b?logo=ko-fi)](https://ko-fi.com/fouru)
[![Patreon](https://img.shields.io/badge/Patreon-support-f96854?logo=patreon)](https://www.patreon.com/Fouru)

> v1.2.10: **Dao Insight** (create martial arts from the effects you comprehend), **Arts Fusion** (fuse two of them) and the **Art Library** (share your arts on fpage.site, learn the arts of other players); in battle, an arts panel, status icons (yours above the Energy bar, a boss's under its bar, over the heads), blind and seals of a slot, stacking statuses, resistances; texts in Portuguese (Brazil), Indonesian, Polish, Turkish and Italian.
> The features are listed in [docs/DaoOfCreation/01-Features.md](docs/DaoOfCreation/01-Features.md).

Dao of Creation is **free for everyone**, source available ([Fouru Mod License](LICENSE)). Support the work on [Ko-fi](https://ko-fi.com/fouru) or support me on [Patreon](https://www.patreon.com/Fouru) if you like it.

## Install

1. Subscribe to [Fouru's ModLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3385996759) on the Steam Workshop
   (v2.4.13 or newer) and **move it to the TOP of your mod list**.
2. Subscribe to [Dao of Creation](https://steamcommunity.com/sharedfiles/filedetails/?id=3844723387) on the Steam Workshop.
   Manual install: download the zip of the [latest release](https://github.com/4azuo/GuiGuBaHuang-DaoOfCreation/releases/latest)
   or [Nexus Mods](https://www.nexusmods.com/taleofimmortal/mods/93),
   close the game, extract it and copy its `Mod_rLvJjS` folder into the `ModExportData` folder of the game (the folder of
   `guigubahuang.exe`); do not subscribe on the Workshop too. Update: delete the old `Mod_rLvJjS` first.

Works together with [Taoist](https://steamcommunity.com/sharedfiles/filedetails/?id=3161035078).

## Repository

| Folder | What |
|---|---|
| `3844723387/` | the mod (its Steam Workshop id): `ModProject/` (code, configs, images, promo pictures), `debug/Mod_rLvJjS/` (build output), `scripts/`, `tests/` (scenarios) |
| `GuiGuBaHuang-ModLib/` | submodule: ModLib (its build `ModLib.dll` used here), docs, the shared scripts, viewers, Translate, test setup |
| `scripts/` | `settings.json`, `setup/` (install); the scripts themselves are shared in `GuiGuBaHuang-ModLib/scripts/` (build, deploy, release, tests, game runs, autotest, promo) |
| `tests/UnitTests/` | unit tests (no game) |
| `logs/test-viewer/`, `logs/promo-viewer/` | results of the tests (every run, screenshots by step) and the promo pictures (generated, not in git) |
| `GuiGuBaHuang-ModLib/Translate/` | translation of the `*_localText.json` files into the locale folders |
| `marketing/` | the video (`video-1.0.0/`), descriptions for other sites |
| `docs/` | documentation ([docs/README.md](docs/README.md)) |

## Development

Setup on a new machine: [INSTALLATION.md](INSTALLATION.md). Then:

```powershell
git clone --recurse-submodules https://github.com/4azuo/GuiGuBaHuang-DaoOfCreation.git
powershell -NoProfile -ExecutionPolicy Bypass -File .\3844723387\scripts\build-project.ps1        # build (Release)
powershell -NoProfile -ExecutionPolicy Bypass -File .\3844723387\scripts\rebuild-and-deploy.ps1   # build + copy to the game (tests)
powershell -NoProfile -ExecutionPolicy Bypass -File .\GuiGuBaHuang-ModLib\scripts\run-unittests.ps1                   # unit tests
powershell -NoProfile -ExecutionPolicy Bypass -File .\GuiGuBaHuang-ModLib\scripts\game\run-autotest.ps1 -Deploy       # autotest in the game
powershell -NoProfile -ExecutionPolicy Bypass -File .\GuiGuBaHuang-ModLib\scripts\game\run-promo.ps1 -Deploy          # promo pictures and clips
```

Every script is also a VS Code task (`.vscode/tasks.json`). Start with [GuiGuBaHuang-ModLib/docs/guide/00-Getting-Started.md](GuiGuBaHuang-ModLib/docs/guide/00-Getting-Started.md).

## License

[Fouru Mod License 1.1](LICENSE): read and learn from the code, reuse parts of it in a mod of your own (with credit); no re-release of Dao of Creation as it is or with small changes, no malware or scam, no commercial use without a written agreement. Versions released before it stay MIT. GuiGuBaHuang-ModLib and the third-party libraries keep their own licenses.
