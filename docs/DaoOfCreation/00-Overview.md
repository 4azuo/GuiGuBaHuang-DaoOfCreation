# Dao of Creation - Overview

Dao of Creation (Workshop `3844723387`, mod id / CacheId `rLvJjS`, namespace `MOD_rLvJjS`) is a mod built on ModLib.
It can be loaded together with Taoist: every cache id is prefixed `DOC_`, the title screen button is one row below Taoist's.

Related docs: [01-Features](01-Features.md) · [02-Configs](02-Configs.md) · [03-Test-Scenarios](03-Test-Scenarios.md) · [04-Autotest](04-Autotest.md) · [05-Backlog](05-Backlog.md) · ModLib: [00-Architecture](../../GuiGuBaHuang-ModLib/docs/00-Architecture.md)

## Source layout (`3844723387/ModProject/ModCode/ModMain/`)

| Path | Content |
|---|---|
| `ModMain.cs` | `ModMain : ModChild` (`[Cache("rLvJjS")]`, `[ModOrder("_EventOrderIndex.json")]`). `OnLoadClass` loads `mod_configs.json` into `ModSettings`, logs the version, sets the crash report version. `PRIVATE_MOD = true`: no Steam Workshop upload from the game's mod editor (ModLib `PrivateModHelper`; published from this repository). `LICENSE_PUBLIC_KEY` / `LICENSE_NAME` / `LICENSE_URL` (claim page of the product `doc`: `/doc/claim`) / `LICENSE_SUPPORT_URL` (Ko-fi) / `LICENSE_INFO` (`doc_ui_license_info`: membership ToL-DOC only, a one-off donation gets no key) / `LICENSE_QR` (`ModImg/fouru-kofi-qr.png`) / `LICENSE_RENEW_URL` (Worker `/doc/renew`: 7 days before the end of a 60-day key, while the membership is paid): supporter mod, loaded only with a key signed by the author (ModLib `LicenseHelper` 2.3.05+; key file `mod/rLvJjS/globals/license.key` of the game data; keys by the Cloudflare Worker `license-worker/` (code, `wrangler.toml`, README: Ko-fi settings, claim page, renewal, share detection) from the Ko-fi webhook; the private key stays outside the repository). The mod checks its key itself too (`ModMain.CheckLicense` -> `Licensed`: LicenseHelper by reflection, then the key file again with its own public key, `Helper/DocLicense.cs`: a ModLib rebuilt to say yes is not enough): with a ModLib older than 2.3.05 it is not active either (no Harmony patch, `SkillForgeEvent` / `ForgeHitEvent` / `AutoTestEvent` refused by their `OnCacheHandler`, `ForgedSkill` and `DocApi` inert, the title screen says why: `doc_ui_license_inactive`) |
| `Mod/UITitleScreenEvent.cs` | Title screen: version button (opens the cache folder of the mod), warning when ModLib is older than `MODLIB_REQUIRED_VERSION`; once per game start with a valid key, the description of the mod (`ModProject/ModAssets/doc_description.bbcode`, Steam BBCode; ModLib `HttpHelper.BBCodeRichText`) in the game's UITextInfoLong, with the supporter of the key (name, e-mail) at the top right and a link to the key window |
| `Mod/AutoTestEvent*.cs` | In-game test runner (loaded only while `<game data>\mod\rLvJjS\autotest\request.json` exists) - see [04-Autotest](04-Autotest.md) |
| `Mod/SkillForgeEvent*.cs` (core, `.Window` 3 pages, `.Fusion`), `Mod/SkillForgePatches.cs`, `Mod/ForgedSkill.cs` | Dao Insight / Arts Fusion: effects, settings, show, create, fuse; Harmony patches (shot replaced, effects comprehended, name, copies); forged steps |
| `Helper/EffectCatalogHelper.cs`, `Helper/EffectPreview.cs` | Effect catalog and skill icon tags of the mod (ModLib `EffectCatalog`, `SkillIconTags`; the rules of what is forgeable), preview of an effect / a whole cast outside battle |
| `Helper/ForgeFormula.cs`, `Helper/ForgeSim.cs`, `Helper/ForgeBattle.cs` | Numbers (cost, damage, quality, chances), one cast played by stages (battle and preview), casts in battle |
| `Object/ForgedBook.cs`, `Object/ForgeStage.cs`, `Enum/ForgePatternEnum.cs` | A forged martial art and its stages |
| `Object/ModStts.cs` | `mod_configs.json` |
| `Const/ModConst.cs` | Version (`DAO_OF_CREATION_VERSION`), required ModLib version, CacheIds of all events |
| `AutoTest/` | Autotest framework (context, helpers, town/battle helpers) and `Scenarios/<Group>/<Id>_<Feature>.cs` |

ModConf (`3844723387/ModProject/ModConf/`): `mod_configs.json`, `_EventOrderIndex.json` (event order), `skillforge_effectcatalog.json` (effect catalog, made by
`3844723387/scripts/update-effect-catalog.py` from `GuiGuBaHuang-ModLib/docs/Effects`), `*_localText.json` +
translations in locale folders (`vi/`...), game config overrides `<feature>_<configName>.json`.

## Event order (`_EventOrderIndex.json`)

| Range | Group | Events |
|---|---|---|
| 1000-1999 | common | DOC_UITitleScreenEvent |
| 2000-2999 | skills | DOC_SkillForgeEvent |
| 8000-8999 | after the other mods | DOC_ForgeHitEvent |
| 3000-8999 | features | (one block of 1000 per group of features) |
| 9000 | tools | DOC_AutoTestEvent |
