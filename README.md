# Dao of Creation — a mod for Gui Gu Ba Huang (鬼谷八荒 / Tale of Immortal)

[![Discord](https://img.shields.io/badge/Discord-download-5865F2?logo=discord&logoColor=white)](https://discord.gg/XKaP3EYfw)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-membership%20ToL--DOC-ff5e5b?logo=ko-fi)](https://ko-fi.com/fouru)

> v1.0.01: **Dao Insight** (create martial arts from the effects you comprehend) and **Arts Fusion** (fuse two of them).
> The features are listed in [docs/DaoOfCreation/01-Features.md](docs/DaoOfCreation/01-Features.md).

Dao of Creation is a **supporter mod**: it is released on the [Discord server](https://discord.gg/XKaP3EYfw) (not on the
Steam Workshop) and runs with a key of the Ko-fi membership **ToL-DOC** (a one-off donation gets no key).

## Install

1. Subscribe to [Fouru's ModLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3385996759) on the Steam Workshop
   (v2.3.06 or newer) and **move it to the TOP of your mod list**.
2. Download the zip of Dao of Creation in `#doc-download` on the [Discord server](https://discord.gg/XKaP3EYfw). Close the
   game, extract the zip and copy its `Mod_rLvJjS` folder into the `ModExportData` folder of the game (the folder of
   `guigubahuang.exe`). Update: delete the old `Mod_rLvJjS` first.
3. Get your key: become a member on [Ko-fi](https://ko-fi.com/fouru) (membership **ToL-DOC**), then open the
   [claim page](https://doc-license.hiroshi-kaze1994.workers.dev/doc/claim) and enter the e-mail of your Ko-fi payment.
4. Start the game: on the title screen, **Dao of Creation: enter key** -> paste the key -> **Save** -> restart the game.
   A key lasts 60 days; a new one comes every month while the membership is paid, and the game renews it by itself.

Works together with [Taoist](https://steamcommunity.com/sharedfiles/filedetails/?id=3161035078).

## Repository

| Folder | What |
|---|---|
| `3844723387/` | the mod (its former Workshop id; released on Discord): `ModProject/` (code, configs, images, promo pictures), `debug/Mod_rLvJjS/` (build output), `scripts/`, `tests/` (scenarios) |
| `GuiGuBaHuang-ModLib/` | submodule: ModLib (its build `ModLib.dll` used here), docs, the shared scripts, viewers, Translate, test setup |
| `scripts/` | `settings.json`, `setup/` (install); the scripts themselves are shared in `GuiGuBaHuang-ModLib/scripts/` (build, deploy, release, tests, game runs, autotest, promo) |
| `tests/UnitTests/` | unit tests (no game) |
| `logs/test-viewer/`, `logs/promo-viewer/` | results of the tests (every run, screenshots by step) and the promo pictures (generated, not in git) |
| `GuiGuBaHuang-ModLib/Translate/` | translation of the `*_localText.json` files into the locale folders |
| `license-worker/` | Cloudflare Worker of the supporter keys (Ko-fi webhook, claim page, renewal; several products) |
| `marketing/` | the video (`video-1.0.0/`), the Discord post and the Ko-fi messages (`supporter-messages.md`) |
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

Private, for supporters only: personal, non-commercial use; no sharing, no redistribution. See [LICENSE](LICENSE)
(GuiGuBaHuang-ModLib and the third-party libraries keep their own licenses).
