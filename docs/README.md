# Documentation

Dao of Creation (Workshop `3844723387`, mod id `rLvJjS`). Start with `00-Getting-Started.md`; for the mod itself,
`DaoOfCreation/00-Overview.md`.

How to make a mod with ModLib (`GuiGuBaHuang-ModLib/docs/guide/`), the ModLib internals and the shared tools are documented in
the ModLib submodule; Taoist (https://github.com/4azuo/GuiGuBaHuang-Taoist, submodule `GuiGuBaHuang-Taoist/`) is the reference mod. Paths below are from the repository root.

## Tree

```
docs/
├── README.md                     this file: the map of the documentation
├── 00-Getting-Started.md         setup, repository structure, the first feature
├── Known-Issues.md               open bugs to check (reproduced by the unit tests' KnownIssues)
└── DaoOfCreation/                the mod
    ├── 00-Overview.md            ids, source layout, event order
    ├── 01-Features.md            every feature by event (hooks, saved data, settings, tests)
    ├── 02-Configs.md             mod_configs.json and the feature config files
    ├── 03-Test-Scenarios.md      the test scenarios (generated from 3844723387/tests/scenarios.json)
    ├── 04-Autotest.md            autotest, unit tests, viewers, promotion pictures
    ├── 05-Backlog.md             open work
    └── 06-Supporter-Keys.md      supporter keys: Ko-fi, Cloudflare Worker, Discord setup, releases on Discord (Vietnamese)

GuiGuBaHuang-ModLib/docs/         ModLib internals: architecture, event reference, cache, built-in events, UI framework
├── guide/                        writing a mod with ModLib (00-Getting-Started .. 07-Build-Deploy)
├── 06-Shared-Tools.md            the shared tools (scripts, viewers, Translate, tests, autotest runner)
└── ModConf/00-SampleConfs-List.md        the game's config samples (GuiGuBaHuang-ModLib/3385996759/SampleConfs)
```

## Where to look

| I want to... | Read |
|---|---|
| set up a machine | [../INSTALLATION.md](../INSTALLATION.md) |
| add a feature (event, config, texts, test) | [00-Getting-Started.md](00-Getting-Started.md) |
| know a ModLib hook (OnMonthly, OnOpenUIEnd...) | `GuiGuBaHuang-ModLib/docs/01-Event-Reference.md` |
| change a game config | `GuiGuBaHuang-ModLib/docs/ModConf/00-SampleConfs-List.md`, [guide/03-Configs](../GuiGuBaHuang-ModLib/docs/guide/03-Configs.md) |
| translate texts | [guide/04-LocalText](../GuiGuBaHuang-ModLib/docs/guide/04-LocalText.md), [Translate](../GuiGuBaHuang-ModLib/Translate/README.md) |
| run the game / read logs | [guide/06-Debug](../GuiGuBaHuang-ModLib/docs/guide/06-Debug.md), `GuiGuBaHuang-ModLib/scripts/game/run-game.ps1` |
| test in the game, take the Workshop pictures | [DaoOfCreation/04-Autotest.md](DaoOfCreation/04-Autotest.md) |
| set up / run the supporter keys (Ko-fi, Worker, Discord), release on Discord | [DaoOfCreation/06-Supporter-Keys.md](DaoOfCreation/06-Supporter-Keys.md) |
| release | [guide/07-Build-Deploy](../GuiGuBaHuang-ModLib/docs/guide/07-Build-Deploy.md) (tags `DaoOfCreation-<ver>`) |
