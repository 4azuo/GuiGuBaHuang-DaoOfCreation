# Dao of Creation - Configs

## `mod_configs.json` (`Object/ModStts.cs`)

Sections and keys must match the properties of `ModStts` (unit test `ConfigTests.ModConfigs_SectionsMatchModStts`).
Keys starting with `__` are comments.

| Key | Default | What |
|---|---|---|
| `BaseConfigs.VerboseLog` | `false` | more lines in the ModLib log (debug) |
| `SkillForge.StartEssence` / `MaxEssence` | `50` / `100` | Dao Essence of a unit that never forged / most it holds |
| `SkillForge.YearlyEssence` / `YearlyEssencePerTalent` | `0` / `0.12` | Dao Essence back every year = base + insight x this (insight 80: 9.6) |
| `SkillForge.CostSkillLeft` / `CostSkillRight` / `CostStep` / `CostUltimate` / `CostAbility` | `10` / `20` / `10` / `40` / `20` | Dao Essence of a book by kind (Ability = heart art, passive) |
| `SkillForge.CostPerExtra` | `1.5` | Dao Essence per projectile / hit / strike beyond the first |
| `SkillForge.FusionCost` | `30` | Dao Essence of an Arts Fusion |
| `SkillForge.ReqSmall` / `ReqMedium` / `ReqLarge` / `ReqUnknown` / `ReqUltimateFactor` | `5` / `15` / `30` / `10` / `2` | basis of the element of an effect the player needs to use it (blade, spear, sword, fist, palm, finger, fire, water, thunder, wind, earth, wood), by its size, x for an ultimate |
| `SkillForge.DamageSkillLeft` / `DamageSkillRight` / `DamageUltimate` | `0.06` / `0.13` / `0.36` | hit power of a cast = attack in battle x this (about the damage of an attack of the game, measured by TB-03) |
| `SkillForge.DamageAbility` | `0.05` | hit power of a heart art cast by its trigger = attack in battle x this |
| `SkillForge.CostPerSummon` / `CostPerStance10` | `6` / `2` | Dao Essence per monster called / per 10 % of a stance (heal + attack + defense) |
| `SkillForge.SummonLevelPerGrade` / `SummonHpShare` / `SummonAttackShare` | `5` / `0.5` / `0.3` | monsters called: level per realm, at least this share of the caster's max HP / attack |
| `SkillForge.DamagePerLevel` / `FusionDamageBonus` | `0.2` / `1.25` | + per quality above 1 / x for a fused martial art |
| `SkillForge.BoostPerMpPercent` / `BoostPerHpPercent` / `BoostPerDelaySec` / `BoostPerCooldown` / `BoostDesperation` | `0.025` / `0.04` / `0.15` / `0.35` / `0.5` | power options: + damage per % of max MP spent, per % of max HP sacrificed, per second of longer casting, per x1 of longer cooldown, desperation (only below half HP) |
| `SkillForge.MaxMpPercent` / `MaxHpPercent` / `MaxExtraDelayMs` / `MaxCooldownMul` | `30` / `30` / `3000` / `3` | limits of the power options |
| `SkillForge.CooldownSkillLeft` / `CooldownSkillRight` / `CooldownUltimate` | `1` / `4` / `12` | cooldown of a forged attack for each unit (s, at least the time the cast takes, x the cooldown option): the shot of the game is replaced, so is its cooldown |
| `SkillForge.BattleAttackScale` | `100` | attack in battle = attack of the world unit x this (page 3) |
| `SkillForge.QualityTalentWeight` / `QualityLuckWeight` / `QualityFullScore` | `0.7` / `0.3` / `150` | quality score = insight x w + luck x w + 5 x realm; mean quality 6 at the full score |
| `SkillForge.StarterEffects` | `12` | effects known at the start of a save |
| `SkillForge.UnlockChance` / `UnlockChancePerTalent` | `0.03` / `0.0004` | chance to comprehend an effect shown by a martial art (once per effect and battle) |
| `SkillForge.UnlockGradeFactor` / `UnlockLevelFactor` / `UnlockMinFactor` / `UnlockMaxFactor` | `0.25` / `0.12` / `0.1` / `3` | x (1 + f x (player realm - its realm)), x (1 - f x (its quality - 1)), bounds |
| `SkillForge.FusionMastery` | `0` | training level both learnt martial arts need to be fused (0: their highest = quality + realm + 1, at most XII) |
| `SkillForge.FusionInsightNeeded` / `InsightPerBattleMax` / `FusionMinGrade` / `MaxStages` | `100` / `10` / `3` / `4` | comprehension points (1 per use in battle, at most 10 a battle) and realm to open Arts Fusion; most stages of a fused martial art |
| `SkillForge.NpcYearlyChance` / `NpcMaxBooks` | `0.003` / `300` | chance a year an NPC creates a martial art (x (1 + insight/100)); most NPC books |

## Other files

| File | What |
|---|---|
| `_EventOrderIndex.json` | order of every event (`DOC_...` cache id -> index); comments allowed |
| `ui_localText.json` | texts of the title screen (ids `-1200000000`..) |
| `skillforge_localText.json` | texts of Dao Insight / Arts Fusion (ids `-1200001000`..) |
| `skillforge_effectcatalog.json` | visual effects of the game (name, path, note, element, usage, tags, skill ideas, duration, size, coverage): `3844723387/scripts/update-effect-catalog.py` from `GuiGuBaHuang-ModLib/docs/Effects` |
| `vi/*.json` ... | translations: same ids/keys, one text in `"en|ch|tc|kr"` |

Game config overrides: `<feature>_<configName>.json`, from `<steamapps>/workshop/content/1468810/3385996759/SampleConfs/<ConfigName>.json`
(list: `GuiGuBaHuang-ModLib/docs/ModConf/00-SampleConfs-List.md`).
