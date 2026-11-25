# Dao of Creation - Configs

## `mod_configs.json` (`Object/ModStts.cs`)

Sections and keys must match the properties of `ModStts` (unit test `ConfigTests.ModConfigs_SectionsMatchModStts`).
Keys starting with `__` are comments.

| Key | Default | What |
|---|---|---|
| `BaseConfigs.VerboseLog` | `false` | more lines in the ModLib log (debug) |
| `SkillForge.StartEssence` / `MaxEssence` | `50` / `100` | Dao Essence of a unit that never forged / most it holds |
| `SkillForge.YearlyEssence` / `YearlyEssencePerTalent` | `0` / `0.01` | Dao Essence back every year = base + insight x this = insight/100 (insight 80: 0.8; a book of 10-40: decades) |
| `SkillForge.CostSkillLeft` / `CostSkillRight` / `CostStep` / `CostUltimate` / `CostAbility` | `10` / `20` / `10` / `40` / `20` | Dao Essence of a book by kind (Ability = heart art, passive) |
| `SkillForge.CostPerExtra` | `1.5` | Dao Essence per hit / strike beyond the first |
| `SkillForge.PointsPerExtraProjectile` / `CostPerExtraProjectile` | `4` / `2.5` | creation points / Dao Essence per projectile beyond the first (more than another hit) |
| `SkillForge.TaoistExtraHitMul` | `2.5` | with Taoist loaded (its damage pipeline adds basis, MP, SP, DP, mastery to every hit): extra hits, projectiles and faster ticks cost this many times more points / Dao Essence; shown next to the numbers of page 2 |
| `SkillForge.TaoistPointsPerTickSec` / `TaoistEssencePerTickSec` | `3` / `1.5` | with Taoist (each tick gets its flat additions: about x3.6 a tick, TB-05): points / Dao Essence per tick a second of a damage status, x the share of the status |
| `SkillForge.BannedEffects` | heluoyuciji, heluoyuciji2 | effects never offered to Dao Insight: effects of the game that are a unit of a skill (shown alone they break the battle). An effect found to be one when shown is taken out for the session and reported (BugSplat) |
| `SkillForge.DefaultLandedRatio` | `0.1` | share of the hit value of a forged hit a target loses (the game reduces a hit), for the estimate on a target until the player's battles measured it |
| `SkillForge.FusionCost` | `30` | least Dao Essence of an Arts Fusion (its price: `FusionEssenceFactor`) |
| `SkillForge.ReqSmall` / `ReqMedium` / `ReqLarge` / `ReqUnknown` / `ReqUltimateFactor` | `5` / `15` / `30` / `10` / `2` | basis of the element of an effect the player needs to use it (blade, spear, sword, fist, palm, finger, fire, water, thunder, wind, earth, wood), by its size, x for an ultimate |
| `SkillForge.DamageSkillLeft` / `DamageSkillRight` / `DamageUltimate` | `0.06` / `0.13` / `0.36` | hit power of a cast = attack in battle x this (about the damage of an attack of the game, measured by TB-03) |
| `SkillForge.DamageAbility` | `0.05` | hit power of a heart art cast by its trigger = attack in battle x this |
| `SkillForge.CostPerSummon` / `CostPerStance10` | `6` / `2` | Dao Essence per monster called / per 10 % of a stance (heal + attack + defense) |
| `SkillForge.PointsSkillLeft` / `PointsSkillRight` / `PointsStep` / `PointsUltimate` / `PointsAbility` | `10` / `15` / `5` / `25` / `15` | creation points of a martial art by kind (the creator's insight x `PointsInsightFactor` (`1`) is the most) |
| `SkillForge.PointsPerExtra` / `PointsPerSummon` / `PointsPerStance10` / `PointsPerBoost` | `2` / `8` / `3` / `40` | + points per hit beyond the first, per monster, per 10 % of a stance, per x1 of damage of the power options |
| `SkillForge.PointsPerTriggerChance10` / `PointsPerFastTrigger` | `1` / `1` | heart art: + per 10 % of trigger chance, per second of trigger cooldown under 10 |
| `SkillForge.Statuses` | burn, poison... | per status: `Points`, `Essence` (for 100 % and `DefaultSec`, less for a smaller chance / time), `DamageCut` of the stage, `MpPercent` per cast, `Value` (damage per second as a share of the hit, or %, or distance), `DefaultSec`, `MaxSec`, `Effect` shown on the target |
| `SkillForge.DotTickMs` / `DotTickMinMs` / `DotTickMaxMs` | `500` / `250` / `2000` | ticks of a damage status (burn, poison, bleed): default / shortest / longest time between two (the damage per second stays: a faster rate = more, smaller ticks) |
| `SkillForge.PointsDotTickRate` / `EssenceDotTickRate` | `10` / `5` | points / Dao Essence per x1 of ticks above the default rate (x Taoist; a slower rate gives them back), x the share of the status |
| `SkillForge.DotFlatMin` / `DotFlatMax`, `DotAtkPercentMin` / `DotAtkPercentMax` | `-100` / `300`, `-1` / `3` | damage added to each tick: flat, % of the caster's attack (a tick does at least 1) |
| `SkillForge.PointsPerDotFlat100` / `EssencePerDotFlat100`, `PointsPerDotAtkPercent` / `EssencePerDotAtkPercent` | `3` / `1.5`, `4` / `2` | their points / Dao Essence (per +100 flat, per +1 %; less than 0 gives back), x the share of the status |
| `SkillForge.QualityPerLeftoverPoint` | `0.2` | quality score per creation point left unused (insight not put in the art) |
| `SkillForge.Flaws` / `FlawMinEssence` | backlash... / `0.4` | per flaw: `Points` given back, `EssenceCut`, `Quality` (score added), `Value` (%, degrees), `Sec`; the price is at least `FlawMinEssence` of the price without flaws |
| `SkillForge.FusionMpPercent` / `FusionCooldownMul` / `FusionEssenceFactor` | `5` / `1.2` / `0.8` | Arts Fusion: MP % of the max added at every cast (both arts), cooldown = the longest of the two x this, Dao Essence = price of the fused art x this (at least `FusionCost`) |
| `SkillForge.ConditionPrevHit` / `ConditionTargetLowHp` / `ConditionTargetHasStatus` | `1.2` / `1.35` / `1.3` | damage of a fused stage played under its condition |
| `SkillForge.MaxDrafts` / `TechniqueChanceFactor` | `10` / `0.5` | drafts kept; chance to note an NPC's forged art (x the comprehension chance of its realm / quality) |
| `SkillForge.SummonLevelPerGrade` / `SummonHpShare` / `SummonAttackShare` / `SummonDefenseShare` | `5` / `1.2` / `0.3` / `0.8` | monsters called: level per realm, at least this share of the caster's max HP / attack / defense |
| `SkillForge.ScaleDamagePow` / `ScaleMpPercent` / `PointsPerScale10` | `0.5` / `6` / `1` | size of the effect (Scale 0.5 - 2.5) of a stage that hits: radius of its area x the size, damage x size ^ -this (spread over the area: x2 about x0.71, x0.5 about x1.41), MP % of max per size above 1, creation points per 0.1 away from 1 (both ways) |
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
| `doc_options.json` | the options a player may change (ModLib `ModOptionsHelper`: Taoist S&M Configs shows them; values in `globals\options.json` of the cache folder of the mod) |
| `skillforge_summons.json`, `skillforge_icontags.json` | monsters a summon may call (`update-summon-list.py`), attributes of the skill icons of the game (`update-icon-tags.py`, the 12 attributes of the game) |
| `crash_reports.json` | BugSplat database of the errors of the mod (`daoofcreation-ggbh`, ModLib `CrashReportHelper`: sent only when the player allows it, with the last 200 lines of the mod log) |
| `vi/*.json` ... | translations: same ids/keys, one text in `"en|ch|tc|kr"` |

Game config overrides: `<feature>_<configName>.json`, from `<steamapps>/workshop/content/1468810/3385996759/SampleConfs/<ConfigName>.json`
(list: `GuiGuBaHuang-ModLib/docs/ModConf/00-SampleConfs-List.md`).
