# Documentation

Dao of Creation (Workshop `3844723387`, mod id `rLvJjS`). Start with `00-Getting-Started.md`; for the mod itself,
`DaoOfCreation/00-Overview.md`.

How to make a mod with ModLib is documented in the Taoist repository (Taoist is the example mod:
https://github.com/4azuo/GuiGuBaHuang-Taoist/blob/main/docs/README.md), the ModLib internals in the ModLib submodule. Paths below are from the repository root.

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
    └── 05-Backlog.md             open work

GuiGuBaHuang-ModLib/docs/         ModLib internals: architecture, event reference, cache, built-in events, UI framework
└── ModConf/00-SampleConfs-List.md        the game's config samples (SampleConfs of the ModLib Workshop mod)
```

## Where to look

| I want to... | Read |
|---|---|
| set up a machine | [../INSTALLATION.md](../INSTALLATION.md) |
| add a feature (event, config, texts, test) | [00-Getting-Started.md](00-Getting-Started.md) |
| know a ModLib hook (OnMonthly, OnOpenUIEnd...) | `GuiGuBaHuang-ModLib/docs/01-Event-Reference.md` |
| change a game config | `GuiGuBaHuang-ModLib/docs/ModConf/00-SampleConfs-List.md`, [Taoist 03-Configs](https://github.com/4azuo/GuiGuBaHuang-Taoist/blob/main/docs/03-Configs.md) |
| translate texts | [Taoist 04-LocalText](https://github.com/4azuo/GuiGuBaHuang-Taoist/blob/main/docs/04-LocalText.md), [../Translate/README.md](../Translate/README.md) |
| run the game / read logs | [Taoist 06-Debug](https://github.com/4azuo/GuiGuBaHuang-Taoist/blob/main/docs/06-Debug.md), `scripts/game/run-game.ps1` |
| test in the game, take the Workshop pictures | [DaoOfCreation/04-Autotest.md](DaoOfCreation/04-Autotest.md) |
| release | [Taoist 07-Build-Deploy](https://github.com/4azuo/GuiGuBaHuang-Taoist/blob/main/docs/07-Build-Deploy.md) (same scripts; tags `DaoOfCreation-<ver>`) |
