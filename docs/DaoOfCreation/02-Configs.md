# Dao of Creation - Configs

## `mod_configs.json` (`Object/ModStts.cs`)

Sections and keys must match the properties of `ModStts` (unit test `ConfigTests.ModConfigs_SectionsMatchModStts`).
Keys starting with `__` are comments.

| Key | Default | What |
|---|---|---|
| `BaseConfigs.VerboseLog` | `false` | more lines in the ModLib log (debug) |
| `SkillForge.StartEssence` / `MaxEssence` | `50` / `100` | Dao Essence of a unit that never forged / most it holds |
| `SkillForge.YearlyEssence` / `YearlyEssencePerTalent` | `0` / `0.01` | Dao Essence back every year = base + insight x this = insight/100 (insight 80: 0.8; a book of 10-40: decades); the player once a year, an NPC a twelfth of it on each growth turn (ModLib `GrowTurnHelper`: every month alone, every S&M `GrowUpSpeed` months with Taoist: the NPCs slower, as in Taoist) |
| `SkillForge.CostSkillLeft` / `CostSkillRight` / `CostStep` / `CostUltimate` / `CostAbility` | `10` / `20` / `10` / `40` / `20` | Dao Essence of a book by kind (Ability = heart art, passive) |
| `SkillForge.CostPerExtra` | `1.5` | Dao Essence per hit / strike beyond the first |
| `SkillForge.PointsPerExtraProjectile` / `CostPerExtraProjectile` | `4` / `2.5` | creation points / Dao Essence per projectile beyond the first (more than another hit) |
| `SkillForge.TaoistExtraHitMul` | `2.5` | with Taoist loaded (its damage pipeline adds basis, MP, SP, DP, mastery to every hit): extra hits, projectiles and faster ticks cost this many times more points / Dao Essence; shown next to the numbers of page 2 |
| `SkillForge.TaoistPointsPerTickSec` / `TaoistEssencePerTickSec` | `3` / `1.5` | with Taoist (each tick gets its flat additions: about x3.6 a tick, TB-05): points / Dao Essence per tick a second of a damage status, x the share of the status |
| `SkillForge.BannedEffects` | heluoyuciji, heluoyuciji2 | effects never offered to Dao Insight: effects of the game that are a unit of a skill (shown alone they break the battle). An effect found to be one when shown is taken out for the session and reported (crash reports) |
| `SkillForge.DefaultLandedRatio` | `0.5` | share of power x attack a target loses (its defense, its resistance take the rest), for the estimate on a target until the player's battles measured it |
| `SkillForge.FusionCost` | `30` | least Dao Essence of an Arts Fusion (its price: `FusionEssenceFactor`) |
| `SkillForge.ReqSmall` / `ReqMedium` / `ReqLarge` / `ReqUnknown` / `ReqUltimateFactor` | `5` / `15` / `30` / `10` / `2` | basis of the element of an effect the player needs to use it (blade, spear, sword, fist, palm, finger, fire, water, thunder, wind, earth, wood), by its size, x for an ultimate |
| `SkillForge.PowerByRealm` | `95, 150, 220 ... 3200` | power of an attack of the game by realm (median of `BattleSkillValue`). The game makes the damage: power x (attack - defense) / 10000 (the defense takes at most 70 %), / (1 + resistance / 30), x crit (TB-05): a power never holds the attack |
| `SkillForge.PowerSkillLeft` / `PowerSkillRight` / `PowerUltimate` / `PowerAbility` | `1` / `2.2` / `6` / `0.85` | power of a cast by kind (heart art: by its trigger) = power of the realm of the art x this |
| `SkillForge.HitCapMul` | `1` | most HP one cast takes from a cultivator (not a monster), after every mod: the caps below x this (0: no cap) |
| `SkillForge.HitCapSkillLeft` / `HitCapSkillRight` / `HitCapUltimate` / `HitCapAbility` / `HitCapTick` | `0.12` / `0.25` / `0.5` / `0.12` / `0.015` | share of the max HP by kind (x the square root of quality, fusion, options), of one tick (0.5 s) of a damage status |
| `SkillForge.HitCapPerGrade` / `HitCapMinGap` | `0.5` / `0.4` | caps x (1 + this x realms above the target), at least |
| `SkillForge.PointsPerHoming30` / `EssencePerHoming30`, `PointsPerPierce` / `EssencePerPierce`, `PierceDamageMul` | `2` / `1`, `3` / `1.5`, `0.7` | homing projectiles (per 30 degrees a second), piercing ones (per target; weaker on each next one) |
| `SkillForge.ScatterMax` / `ScatterDiscount` / `ScatterMinPrice` / `ScatterMinPriceTaoist` / `ScatterPerExtra` | `60` / `0.012` / `0.3` / `0.6` / `10` | damage given up (%): most, price cut of the extras per %, least price (with Taoist), one more allowed per this % |
| `SkillForge.PointsPathWave` / `Arc` / `Boomerang` / `Bounce`, `PointsRhythm`, `PointsFieldShape` / `FieldPull` / `FieldSupport`, `PointsMark`, `EssenceShapeFactor` | `2` / `3` / `4` / `8`, `2`, `3` / `8` / `12`, `6`, `0.5` | creation points of the shapes; Dao Essence = points x the factor |
| `SkillForge.HoverSec`, `BounceCount` / `BounceRange` | `0.8`, `3` / `6` | gathering before the release; bounces and how far another target is found (each weaker: `PierceDamageMul`) |
| `SkillForge.FuseMaxMs` / `FuseDamagePerSec` / `PointsPerFuseSec` | `3000` / `0.15` / `2` | fuse of traps touched and fields |
| `SkillForge.FieldSmall` / `FieldLarge` / `FieldPull` / `FieldHealPercent` / `FieldBuffPercent` | `0.5` / `1.4` / `1` / `2` / `15` | arrays: radius at the ends of a growing / closing one, pull of each hit, help of each interval |
| `SkillForge.MarkMax` / `MarkSec` / `MarkDamage` / `MarkApplyMul` / `MarkDetonateMul` | `5` / `8` / `0.2` / `0.9` / `0.85` | marks on a target, how long, damage of the burst per mark, damage of the stages that put / burst |
| `SkillForge.Reactions` / `ReactionRadius` / `ReactionCooldown` / `ReactionSec` / `ReactionBurst` | `true` / `3.5` / `3` / `1.5` / `0.5` | reactions of two statuses on a target |
| `SkillForge.StatusStackMax` / `StatusStackValue` / `StatusStackPoints` / `StatusStackEssence` | `5` / `0.3` / `1.75` / `1.75` | stacking statuses (option of a stage, page 3; chill, armor break, weaken, burn, poison, bleed): most stacks on a target, share of the status each stack gives, creation points and Dao Essence of the status x these. Off: a status hit again is renewed (one value handler, the later end) |
| `SkillForge.ManualInsightBasic` / `Advanced` / `Master`, `ManualRealmBasic` / `Advanced` / `Master` | `60` / `85` / `110`, `1` / `2` / `4` | insight and realm needed to study a manual (master: ultimate, guardian arrays, summoning, bounce, marks) |
| `SkillForge.ManualSpecialChance` / `ManualSpecialMinGrade`, `ManualInsightSpecial` / `ManualRealmSpecial`, `ManualRealmTimeSpace` / `TimeSpaceForms`, `ManualRealmBelow` | `0.1` / `5`, `130` / `5`, `8` / `FieldTime`, `2` | manuals of the special effects (`ForgeForms.SPECIAL`): never sold; this share of the manuals of a boss of ManualSpecialMinGrade or above; insight and realm to study one (above the master ones); the effects of time and space (`TimeSpaceForms`: slowed time) need realm `ManualRealmTimeSpace`. A boss leaves only a manual of its realm band (`ForgeForms.DropsAt`: not above its realm, not more than `ManualRealmBelow` below; none in its band: no manual) |
| `SkillForge.ZonePlayerFactor` | `0.6` | the special zones and the root on the player (an NPC's forged art): strength / time x this |
| `SkillForge.UnlockAllForms` / `ManualBossChance` / `ManualPrice` / `ManualStock` | `false` / `0.02` / `2000` / `4` | manuals: every form open without them, chance on a boss, price of a basic one in a city, how many a city sells a year |
| `SkillForge.MasteryLimits` | see 01-Features, Mastery books | limit of each series without books, then after each level (the last level: only the limit of Dao Insight) |
| `SkillForge.MasteryTiers` | `1` 60 / 2 / 3000, `2` 80 / 3 / 12000, `3` 100 / 5 / 40000, `4` 120 / 7 / 100000 | insight / realm to study a mastery book of a tier, its price in a city |
| `SkillForge.MasteryShopTier` / `MasteryStock` / `MasteryBossChance` | `2` / `3` / `0.06` | highest tier sold in the cities, series a city sells a year, chance that a boss leaves the next book of a series |
| `SkillForge.NpcArtStock` / `NpcArtPricePerGrade` / `NpcArtPriceQuality` | `2` / `3000` / `0.5` | copies of NPC arts sold in the manual shop of a city: how many a year, price per realm, + share per quality above 1 |
| `SkillForge.BalanceStats` | `true` | balance numbers of the play kept in `globals\balance-stats.json` (Helper/DocStats; an option of the player) |
| `SkillForge.SummonLeash` | `10` | a moving monster farther than this from its caster, with no enemy within half of it, comes back (0: never) |
| `SkillForge.ConditionSelfChance` / `ConditionSelfShare` / `ConditionReach` | `50` / `0.5` / `1.5` | a condition "target with a status" that an earlier stage of the art makes sure of (its status chance at least this %) gives this share of its bonus; the conditions read the enemies within the stage's radius (projectile: its range) + this |
| `SkillForge.FlawHomingShare` / `FlawRootedFullSec` / `FlawRootedMin` / `FlawLateShare` / `FlawFullCount` / `FlawExtraShare` | `0.3` / `1.5` / `0.2` / `0.2` / `2` / `0.5` | what a flaw gives back x how much it hurts the art (`ForgeFormula.FlawRelevance`): a wild aim on a homing projectile, the casting time at which Rooted hurts fully and its least share, a slow start of a heart art fired by low HP / MP; the 2 dearest flaws in full, the others x `FlawExtraShare` |
| `SkillForge.BattlePanel` | `true` | the panel of the player's arts in a battle (option of the player) |
| `SkillForge.BookTooltip` | `true` | the tooltip of a forged art beside the game's window of the art or its book: its effect played, what it does (option of the player) |
| `SkillForge.StatusIcons` | `true` | the statuses of the forged arts as icons in a battle: above the player's MP bar, under a boss's bar, over the other units (option of the player) |
| `SkillForge.MaxHitsPerFrame` | `8` | most game hits the forged arts make in one frame (casts, status ticks); the others wait for the next frames (the game takes some ms a hit: a field hitting 20 enemies no longer stops a frame); 0: no limit |
| `SkillForge.HitCatchUpFrames` | `4` | hits waiting are all made within about this many frames (then more than `MaxHitsPerFrame` a frame) |
| `SkillForge.SealKinds` | `All` 1 / x1, `SkillLeft` 0.4 / x2, `SkillRight` 0.45 / x2, `Step` 0.35 / x2, `Ultimate` 0.35 / x2, `Random` 0.3 / x2, `Heart` 0.4 / x2, `Treasure` 0.3 / x2 | what the status Seal seals (`ForgeSealEnum` name): `Price` - share of its creation points, Dao Essence, MP and damage cut -, `SecMul` - its default and longest duration x this |
| `SkillForge.PushMaxBodySize` / `PushRefBodySize` | `2` / `0.44` | knockback / pull / gravity / gale move a body (`UnitCtrlBase.size` width x height, world units - not the camera: a cultivator 0.44, a bear 0.6, a guardian shield 2) up to `PushRefBodySize` the whole distance, a larger one x `PushRefBodySize` / its body, never one above `PushMaxBodySize` (0: any size); bosses and units protected from control never moved; a bound unit (NotMove) still is |
| `SkillForge.SummonMpPercent` / `SummonMaxAlive` | `3` / `6` | MP of a cast per monster it calls (% of max MP, also for a heart art); most monsters of one caster alive at once, the oldest leaves for a new one (0: no limit) |
| `SkillForge.SummonTierCost` | `0.25` | the price of a monster called (insight, Dao Essence, MP) x (1 + this x log2 of its HP rank in `skillforge_summons.json`: rank 1 x1, 8 x1.75, 100 x2.66; 0: all the same) |
| `SkillForge.StanceResistWeight` | `1.5` | a % of resistance of a stance (`ResistPercent`, at most 60) is priced as this many % of attack / defense |
| `SkillForge.StanceFreeSec` / `StancePricePerSec` | `6` / `0.1` | duration of a stance: up to 6 s at the plain price, + 10 % of the price of its attack / defense / resistance a second above (20 s: x2.4); the heal is not priced by it |
| `SkillForge.StanceStackPoints` / `StanceStackEssence` | `2.5` / `2.5` | a stance that stacks when cast again (`ForgeStage.StanceStack`; default: renewed): creation points / Dao Essence of its attack and defense x this |
| `SkillForge.BossControlFactor` | `0.5` | control statuses on a boss last this share; a boss the game protects (Stoic) is slowed instead |
| `SkillForge.StatusResistCap` | `0.9` | highest lasting resistance of a unit to a status, the sources of other mods together (`DocApi.SetStatusResist` / `RegisterStatusResistProvider`: 1 - product of (1 - r)); a stance's resistance is drawn after it |
| `SkillForge.ForgetBooksYears` | `5` | a book of a dead creator is forgotten after this many years without an owner |
| `SkillForge.NpcHeartShare` | `0.15` | share of the NPC creations that are heart arts (trigger drawn) |
| `SkillForge.CostPerSummon` / `CostPerStance10` | `6` / `2` | Dao Essence per monster called / per 10 % of a stance (heal + attack + defense) |
| `SkillForge.PointsSkillLeft` / `PointsSkillRight` / `PointsStep` / `PointsUltimate` / `PointsAbility` | `10` / `15` / `5` / `25` / `15` | creation points of a martial art by kind (the creator's insight x `PointsInsightFactor` (`1`) is the most) |
| `SkillForge.PointsPerExtra` / `PointsPerSummon` / `PointsPerStance10` / `PointsPerBoost` | `2` / `8` / `3` / `40` | + points per hit beyond the first, per monster, per 10 % of a stance, per x1 of damage of the power options |
| `SkillForge.PointsPerTriggerChance10` / `PointsPerFastTrigger` | `1` / `1` | heart art: + per 10 % of trigger chance, per second of trigger cooldown under 10 |
| `SkillForge.Specials` | FieldTime, FieldBind, FieldGravity, FieldGale, Seek, Clone | per special effect (`ForgeZones`, `ForgeSim`): `Points` / `Essence` + `PointsPerSec` / `EssencePerSec` x its duration (at most `MaxSec`), `UpkeepPercent` of the max MP (SP for the weapon arts) every second while it lasts (cannot be paid: it ends / is not made), `Value` (slowed time: % slower - moves, cooldown rates, projectiles cast; binding: s bound; gravity / gale: distance a second; clone: % of the caster's HP / attack / defense), `Sec` (binding: s before a unit can be bound again), and the effects it suits (`ForgeFormula.SpecialFits`: one of `Usages` and - `NeedBoth` - one of `Elements` / `Tags`, else one of any): an effect that does not suit it is refused, marked on page 2 |
| `SkillForge.Statuses` | burn, poison... blind | per status (blind `Value`: degrees a blinded unit's forged cast may be turned): `Points`, `Essence` (for 100 % and `DefaultSec`, less for a smaller chance / time), `DamageCut` of the stage, `MpPercent` per cast, `Value` (damage per second as a share of the hit, or %, or distance), `DefaultSec`, `MaxSec`, `Effect` shown on the target |
| `SkillForge.DotTickMs` / `DotTickMinMs` / `DotTickMaxMs` | `500` / `250` / `2000` | ticks of a damage status (burn, poison, bleed): default / shortest / longest time between two (the damage per second stays: a faster rate = more, smaller ticks) |
| `SkillForge.PointsDotTickRate` / `EssenceDotTickRate` | `10` / `5` | points / Dao Essence per x1 of ticks above the default rate (x Taoist; a slower rate gives them back), x the share of the status |
| `SkillForge.DotFlatMin` / `DotFlatMax`, `DotAtkPercentMin` / `DotAtkPercentMax` | `-100` / `300`, `-1` / `3` | added to each tick: 1/10000 of the power of the realm (shown as %), % of the caster's attack (a tick does at least 1) |
| `SkillForge.PointsPerDotFlat100` / `EssencePerDotFlat100`, `PointsPerDotAtkPercent` / `EssencePerDotAtkPercent` | `3` / `1.5`, `4` / `2` | their points / Dao Essence (per +100 flat, per +1 %; less than 0 gives back), x the share of the status |
| `SkillForge.QualityPerLeftoverPoint` | `0.2` | quality score per creation point left unused (insight not put in the art) |
| `SkillForge.Flaws` / `FlawMinEssence` | backlash... / `0.4` | per flaw: `Points` given back, `EssenceCut`, `Quality` (score added), `Value` (%, degrees), `Sec`; the price is at least `FlawMinEssence` of the price without flaws |
| `SkillForge.FusionMpPercent` / `FusionCooldownMul` / `FusionEssenceFactor` | `5` / `1.2` / `0.8` | Arts Fusion: MP % of the max added at every cast (both arts), cooldown = the longest of the two x this, Dao Essence = price of the fused art x this (at least `FusionCost`) |
| `SkillForge.ConditionPrevHit` / `ConditionTargetLowHp` / `ConditionTargetHasStatus` | `1.2` / `1.35` / `1.3` | damage of a fused stage played under its condition |
| `SkillForge.MaxDrafts` / `TechniqueChanceFactor` | `10` / `0.5` | drafts kept; chance to note an NPC's forged art (x the comprehension chance of its realm / quality) |
| `SkillForge.SummonLevelPerGrade` / `SummonHpShare` / `SummonAttackShare` / `SummonDefenseShare` | `5` / `1.2` / `0.3` / `0.8` | monsters called: level per realm, exactly this share of the caster's max HP / attack / defense (raised or lowered) |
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
| `SkillForge.NpcYearlyChance` / `NpcMaxBooks` | `0.003` / `300` | chance a year an NPC creates a martial art (x (1 + insight/100)), a twelfth of it on each growth turn of the NPC (as Dao Essence); most NPC books |

## Other files

| File | What |
|---|---|
| `_EventOrderIndex.json` | order of every event (`DOC_...` cache id -> index); comments allowed |
| `ui_localText.json` | texts of the title screen (ids `-1200000000`..) |
| `skillforge_localText.json` | texts of Dao Insight / Arts Fusion (ids `-1200001000`..) |
| `achievement_localText.json` | texts of the achievements of Dao of Creation (ids `-1200002000`..) |
| `skillforge_effectcatalog.json` | visual effects of the game (name, path, note, element, usage, tags, skill ideas, duration, size, coverage): `3844723387/scripts/update-effect-catalog.py` from `GuiGuBaHuang-ModLib/docs/Effects` |
| `manual_itemProps.json` | the items of the manuals (ids 384472301.., in the order of `ForgeForms.ALL`) |
| `doc_options.json` | the options a player may change (ModLib `ModOptionsHelper`: Taoist S&M Configs shows them; only the changed values are kept in `globals\options.json` of the cache folder of the mod: a new default reaches every player; `FormerDefaults`: earlier defaults dropped from the files written before ModLib 2.3.01; `Levels` (ModLib 2.4.8): the values the Level 0 .. 10 buttons of the S&M Configs of Taoist set - the costs, the most Dao Essence and its yearly return, the chance of a manual from a boss; Level 2 = the defaults) |
| `skillforge_summons.json`, `skillforge_icontags.json` | monsters a summon may call (`update-summon-list.py`), attributes of the skill icons of the game (`update-icon-tags.py`, the 12 attributes of the game) |
| `crash_reports.json` | where the errors of the mod are sent: `Endpoint` `https://fpage.site/api/public/crash` (ModLib 2.4.8 `CrashReportHelper`: one POST of a JSON report, sent only when the player allows it - the consent dialog shows "Dao of Creation (fpage.site)" -, with the last 200 lines of the mod log; before: the BugSplat database `daoofcreation-ggbh`) |
| `vi/*.json` ... | translations: same ids/keys, one text in `"en|ch|tc|kr"` |

Game config overrides: `<feature>_<configName>.json`, from `<steamapps>/workshop/content/1468810/3385996759/SampleConfs/<ConfigName>.json`
(list: `GuiGuBaHuang-ModLib/docs/ModConf/00-SampleConfs-List.md`).
