using System.Collections.Generic;
namespace MOD_rLvJjS.Object
{
    /// <summary>
    /// Dao of Creation settings deserialized from ModConf/mod_configs.json.
    /// </summary>
    public class ModStts
    {
        /// <summary>
        /// General switches of the mod.
        /// </summary>
        public class _BaseConfigs
        {
            /// <summary>Writes more lines to the ModLib log (debug).</summary>
            public bool VerboseLog { get; set; }
        }

        /// <summary>
        /// Dao Insight (SkillForgeEvent): Dao Essence, costs, damage of the forged martial arts, effects comprehended in
        /// battle, Arts Fusion, NPCs creating martial arts.
        /// </summary>
        /// <summary>A status of SkillForge.Statuses.</summary>
        public class _Status
        {
            public float Points { get; set; }
            public float Essence { get; set; }
            public float DamageCut { get; set; }
            public int MpPercent { get; set; }
            public float Value { get; set; }
            public float DefaultSec { get; set; } = 3f;
            public float MaxSec { get; set; } = 6f;
            public string Effect { get; set; }
            /// <summary>Height of its effect above the feet of its unit (world units: 1 = about its head).</summary>
            public float EffectY { get; set; }
        }

        /// <summary>
        /// A special effect of SkillForge.Specials (zones, lock-on, clone): creation points and Dao Essence (+ per second of its
        /// duration), longest duration (s), upkeep (% of the max MP - or SP for the weapon arts - every second while it lasts),
        /// strength (Value: % slower, bound seconds, pull / push a second, % of the caster's values), a second number (Sec:
        /// seconds a unit cannot be bound again), and the effects it suits: one of Usages and (NeedBoth) one of Elements / Tags,
        /// or (not NeedBoth) one of any of them (ForgeFormula.SpecialFits).
        /// </summary>
        public class _Special
        {
            public float Points { get; set; }
            public float Essence { get; set; }
            public float PointsPerSec { get; set; }
            public float EssencePerSec { get; set; }
            public float MaxSec { get; set; } = 8f;
            public float UpkeepPercent { get; set; }
            public float Value { get; set; }
            public float Sec { get; set; }
            public List<string> Usages { get; set; } = new List<string>();
            public List<string> Elements { get; set; } = new List<string>();
            public List<string> Tags { get; set; } = new List<string>();
            public bool NeedBoth { get; set; } = true;
        }

        /// <summary>A kind of seal of SkillForge.SealKinds: share of the price of Seal (points, Dao Essence, MP, damage cut), its
        /// durations x SecMul.</summary>
        public class _SealKind
        {
            public float Price { get; set; } = 1f;
            public float SecMul { get; set; } = 1f;
        }

        /// <summary>A tier of the mastery books (SkillForge.MasteryTiers).</summary>
        public class _MasteryTier
        {
            public int Insight { get; set; }
            public int Realm { get; set; }
            public int Price { get; set; }
        }

        /// <summary>A flaw of SkillForge.Flaws.</summary>
        public class _Flaw
        {
            public float Points { get; set; }
            public float EssenceCut { get; set; }
            public float Quality { get; set; }
            public float Value { get; set; }
            public float Sec { get; set; }
        }

        public class _SkillForge
        {
            /// <summary>Dao Essence of a unit that never forged.</summary>
            public float StartEssence { get; set; } = 50f;
            /// <summary>Most Dao Essence a unit can hold.</summary>
            public float MaxEssence { get; set; } = 100f;
            /// <summary>Dao Essence back every year: YearlyEssence + YearlyEssencePerTalent x insight (talent) = insight/100: insight 80 -> 0.8 a year (the years of a cultivator are long). The player once a year; an NPC a twelfth of it on each growth turn (ModLib GrowTurnHelper: every month alone, every Taoist GrowUpSpeed months with Taoist).</summary>
            public float YearlyEssence { get; set; } = 0f;
            public float YearlyEssencePerTalent { get; set; } = 0.01f;

            /// <summary>Dao Essence of a book by kind (SkillLeft, SkillRight, Step, Ultimate, Ability = passive).</summary>
            public float CostSkillLeft { get; set; } = 10f;
            public float CostSkillRight { get; set; } = 20f;
            public float CostStep { get; set; } = 10f;
            public float CostUltimate { get; set; } = 40f;
            public float CostAbility { get; set; } = 20f;
            /// <summary>Dao Essence per extra projectile / hit / strike (complexity).</summary>
            public float CostPerExtra { get; set; } = 1.5f;
            /// <summary>Dao Essence of an Arts Fusion.</summary>
            public float FusionCost { get; set; } = 30f;

            /// <summary>
            /// Power of one cast (all hits) = power of the realm of the art (PowerByRealm) x multiplier of the kind
            /// x (1 + DamagePerLevel x (quality - 1)) x options.
            /// </summary>
            public float PowerSkillLeft { get; set; } = 1f;
            public float PowerSkillRight { get; set; } = 2.2f;
            public float PowerUltimate { get; set; } = 6f;
            /// <summary>
            /// Power of an attack of the game by realm (median of its attack martial arts, BattleSkillValue). The game makes the
            /// damage itself: power x (attack - defense) / 10000 (the defense takes at most 70 %), / (1 + resistance / 30),
            /// x crit (measured by TB-05): a power must not hold the attack.
            /// </summary>
            public float[] PowerByRealm { get; set; } = { 95, 150, 220, 300, 430, 590, 800, 1250, 2000, 3200 };
            /// <summary>
            /// Cooldown of a forged attack by kind (seconds, for each unit): the shot of the game is replaced, so is its
            /// cooldown (without it the AI of an NPC casts every frame).
            /// </summary>
            public float CooldownSkillLeft { get; set; } = 1f;
            public float CooldownSkillRight { get; set; } = 4f;
            public float CooldownUltimate { get; set; } = 12f;
            /// <summary>Attack in battle = attack of the world unit x this (page 3 shows the battle numbers).</summary>
            public float BattleAttackScale { get; set; } = 100f;
            public float DamagePerLevel { get; set; } = 0.2f;
            /// <summary>
            /// Basis (blade, spear, sword, fist, palm, finger, fire, water, thunder, wind, earth, wood) the player needs to
            /// make a martial art of an effect of that element, by the size of the effect; x ReqUltimateFactor for an ultimate.
            /// </summary>
            public int ReqSmall { get; set; } = 5;
            public int ReqMedium { get; set; } = 15;
            public int ReqLarge { get; set; } = 30;
            public int ReqUnknown { get; set; } = 10;
            public float ReqUltimateFactor { get; set; } = 2f;

            /// <summary>
            /// Power options of an attack (page 2): damage + per % of max MP spent, + per % of max HP sacrificed, + per second of
            /// longer casting, + per x1 of longer cooldown, + desperation (usable only below half HP); their limits.
            /// </summary>
            public float BoostPerMpPercent { get; set; } = 0.025f;
            public float BoostPerHpPercent { get; set; } = 0.04f;
            public float BoostPerDelaySec { get; set; } = 0.15f;
            public float BoostPerCooldown { get; set; } = 0.35f;
            public float BoostDesperation { get; set; } = 0.5f;
            public int MaxMpPercent { get; set; } = 30;
            public int MaxHpPercent { get; set; } = 30;
            public int MaxExtraDelayMs { get; set; } = 3000;
            public float MaxCooldownMul { get; set; } = 3f;

            /// <summary>Power of a heart art cast by its trigger: x the power of its realm.</summary>
            public float PowerAbility { get; set; } = 0.85f;
            /// <summary>
            /// Most HP one cast takes from a cultivator (player or NPC; not a monster) of the caster's realm, as a share of its
            /// max HP, after every mod (Taoist adds 1-3 x attack to each hit, whatever its value): x HitCapMul (0: no cap), x
            /// the square root of the quality, fusion and power options, x (1 + HitCapPerGrade x realms above the target),
            /// at least HitCapMinGap. HitCapTick: most of one tick of a damage status (0.5 s).
            /// </summary>
            public float HitCapMul { get; set; } = 1f;
            public float HitCapSkillLeft { get; set; } = 0.12f;
            public float HitCapSkillRight { get; set; } = 0.25f;
            public float HitCapUltimate { get; set; } = 0.5f;
            public float HitCapAbility { get; set; } = 0.12f;
            public float HitCapTick { get; set; } = 0.015f;
            public float HitCapPerGrade { get; set; } = 0.5f;
            public float HitCapMinGap { get; set; } = 0.4f;
            /// <summary>Homing projectiles (degrees a second) and piercing ones (more targets): creation points / Dao Essence per
            /// 30 degrees, per target; a piercing projectile deals x PierceDamageMul less to each next target.</summary>
            public float PointsPerHoming30 { get; set; } = 2f;
            public float EssencePerHoming30 { get; set; } = 1f;
            public float PointsPerPierce { get; set; } = 3f;
            public float EssencePerPierce { get; set; } = 1.5f;
            public float PierceDamageMul { get; set; } = 0.7f;
            /// <summary>Balance numbers of the play kept in balance-stats.json of the global cache folder (Helper/DocStats, ModLib
            /// BalanceStatsHelper; only on the player's computer): an option of the player.</summary>
            public bool BalanceStats { get; set; } = true;
            /// <summary>The panel of the player's arts in a battle (right edge: icons, states, reasons; an option of the player).</summary>
            public bool BattlePanel { get; set; } = true;
            /// <summary>The tooltip of a forged art beside the game's window of a martial art: its effect played, what it does
            /// (Helper/BookTooltip; an option of the player).</summary>
            public bool BookTooltip { get; set; } = true;
            /// <summary>The statuses of the mod as icons in a battle: above the player's MP bar, under a boss's bar, under the
            /// bar over the other units (Helper/StatusIcons; an option of the player).</summary>
            public bool StatusIcons { get; set; } = true;
            /// <summary>Most hits of the game the forged arts make in one frame (casts, status ticks); the others wait for the next
            /// frames (0: no limit).</summary>
            public int MaxHitsPerFrame { get; set; } = 8;
            /// <summary>Hits waiting are made within about this many frames (more than MaxHitsPerFrame a frame then).</summary>
            public int HitCatchUpFrames { get; set; } = 4;
            /// <summary>Manuals: forms (kinds, patterns, paths...) are learnt from a manual, unless UnlockAllForms; chance of one on a boss (any
            /// of them, a known one too); price of a basic one in a city, how many a city sells a year.</summary>
            public bool UnlockAllForms { get; set; } = false;
            public float ManualBossChance { get; set; } = 0.02f;
            /// <summary>Insight / realm needed to study a manual: basic, advanced, master ones (ForgeForms.MASTER).</summary>
            public int ManualInsightBasic { get; set; } = 60;
            public int ManualInsightAdvanced { get; set; } = 85;
            public int ManualInsightMaster { get; set; } = 110;
            public int ManualRealmBasic { get; set; } = 1;
            public int ManualRealmAdvanced { get; set; } = 2;
            public int ManualRealmMaster { get; set; } = 4;
            /// <summary>Manuals of the special effects (ForgeForms.SPECIAL): never sold; a share of the manuals of a boss of this
            /// realm or above; insight / realm to study one; the effects of time and space (TimeSpaceForms) need a higher realm.
            /// A boss leaves only manuals of its realm or below (ForgeForms.Draw).</summary>
            public float ManualSpecialChance { get; set; } = 0.1f;
            public int ManualSpecialMinGrade { get; set; } = 5;
            public int ManualInsightSpecial { get; set; } = 130;
            public int ManualRealmSpecial { get; set; } = 5;
            public int ManualRealmTimeSpace { get; set; } = 8;
            /// <summary>A boss leaves no manual of a realm more than this below its own (nor above it).</summary>
            public int ManualRealmBelow { get; set; } = 2;
            public List<string> TimeSpaceForms { get; set; } = new List<string> { "FieldTime" };
            /// <summary>The special zones and the root on the player (an NPC's forged art): strength / time x this.</summary>
            public float ZonePlayerFactor { get; set; } = 0.6f;
            /// <summary>Mastery books (Helper/ForgeMastery): the limit of each series of numbers of Dao Insight without books, then
            /// after each level (the last level: no limit but that of Dao Insight). Attack / Defense / Resist / Heal: % of a
            /// stance; Duration: seconds of a stance; Stack: 1 = a stance may stack; Cooldown: fewest seconds between two
            /// fires of a heart art; Count: projectiles, strikes of a rain, traps; Hits: of a strike / an aura; Status: chance %;
            /// Boosts: share of the most of each power option. UnlockAllForms: no limit.</summary>
            public Dictionary<string, List<float>> MasteryLimits { get; set; } = new Dictionary<string, List<float>>
            {
                ["Attack"] = new List<float> { 10, 20, 30, 40, 50 },
                ["Defense"] = new List<float> { 10, 20, 30, 40, 50 },
                ["Resist"] = new List<float> { 15, 30, 45, 60 },
                ["Heal"] = new List<float> { 10, 20, 30 },
                ["Duration"] = new List<float> { 6, 10, 15, 20 },
                ["Stack"] = new List<float> { 0, 1 },
                ["Cooldown"] = new List<float> { 10, 6, 3, 1 },
                ["Count"] = new List<float> { 5, 7, 9, 15 },
                ["Hits"] = new List<float> { 3, 5, 8 },
                ["Status"] = new List<float> { 30, 50, 75, 100 },
                ["Boosts"] = new List<float> { 0.34f, 0.67f, 1 },
            };
            /// <summary>How hard a mastery book is by tier (1..4): insight / realm to study it, price in a city.</summary>
            public Dictionary<string, _MasteryTier> MasteryTiers { get; set; } = new Dictionary<string, _MasteryTier>
            {
                ["1"] = new _MasteryTier { Insight = 60, Realm = 2, Price = 3000 },
                ["2"] = new _MasteryTier { Insight = 80, Realm = 3, Price = 12000 },
                ["3"] = new _MasteryTier { Insight = 100, Realm = 5, Price = 40000 },
                ["4"] = new _MasteryTier { Insight = 120, Realm = 7, Price = 100000 },
            };
            /// <summary>The cities sell the mastery books up to this tier, those of so many series a year; chance that a boss
            /// leaves the next book of a series (of its realm or below).</summary>
            public int MasteryShopTier { get; set; } = 2;
            public int MasteryStock { get; set; } = 3;
            public float MasteryBossChance { get; set; } = 0.06f;
            public int ManualPrice { get; set; } = 2000;
            public int ManualStock { get; set; } = 4;
            /// <summary>Martial arts created by NPCs sold as a copy in the manual shop of a city: how many a year (of NPCs alive,
            /// at most one realm above the player's), price per realm (x 1 + NpcArtPriceQuality per quality above 1).</summary>
            public int NpcArtStock { get; set; } = 2;
            public int NpcArtPricePerGrade { get; set; } = 3000;
            public float NpcArtPriceQuality { get; set; } = 0.5f;
            /// <summary>Damage given up (Scatter, at most ScatterMax %): an extra projectile / strike / trap costs ScatterDiscount less per
            /// 1 % (at least ScatterMinPrice of its price, ScatterMinPriceTaoist with Taoist: it adds to every hit), and one more
            /// is allowed per ScatterPerExtra %.</summary>
            public int ScatterMax { get; set; } = 60;
            public float ScatterDiscount { get; set; } = 0.012f;
            public float ScatterMinPrice { get; set; } = 0.3f;
            public float ScatterMinPriceTaoist { get; set; } = 0.6f;
            public int ScatterPerExtra { get; set; } = 10;
            /// <summary>Points / Dao Essence of the paths (ForgePathEnum), the rhythms, a field that helps, of marks; seconds a hover
            /// gathers; bounces of a bouncing projectile and how far it finds another target.</summary>
            public float PointsPathWave { get; set; } = 2f;
            public float PointsPathArc { get; set; } = 3f;
            public float PointsPathBoomerang { get; set; } = 4f;
            public float PointsPathBounce { get; set; } = 8f;
            public float PointsRhythm { get; set; } = 2f;
            public float PointsFieldShape { get; set; } = 3f;
            public float PointsFieldPull { get; set; } = 8f;
            public float PointsFieldSupport { get; set; } = 12f;
            public float PointsMark { get; set; } = 6f;
            public float EssenceShapeFactor { get; set; } = 0.5f;
            public float HoverSec { get; set; } = 0.8f;
            public int BounceCount { get; set; } = 3;
            public float BounceRange { get; set; } = 6f;
            /// <summary>A fuse (traps touched, fields): most ms, damage + per second, points per second.</summary>
            public int FuseMaxMs { get; set; } = 3000;
            public float FuseDamagePerSec { get; set; } = 0.15f;
            public float PointsPerFuseSec { get; set; } = 2f;
            /// <summary>Fields: radius at the ends of a growing / shrinking one, pull of each hit, help of each interval (% of the max
            /// HP, % of attack / defense).</summary>
            public float FieldSmall { get; set; } = 0.5f;
            public float FieldLarge { get; set; } = 1.4f;
            public float FieldPull { get; set; } = 1f;
            public int FieldHealPercent { get; set; } = 2;
            public int FieldBuffPercent { get; set; } = 15;
            /// <summary>Marks: most on a target, how long they stay (s), damage of the burst + per mark, damage factor of the stages that
            /// put / burst them.</summary>
            public int MarkMax { get; set; } = 5;
            public float MarkSec { get; set; } = 8f;
            public float MarkDamage { get; set; } = 0.2f;
            public float MarkApplyMul { get; set; } = 0.9f;
            public float MarkDetonateMul { get; set; } = 0.85f;
            /// <summary>Reactions of two statuses on one target: on, radius, time before the same target reacts again (s), seconds of the
            /// status spread, damage of the fire burst (x the hit).</summary>
            public bool Reactions { get; set; } = true;
            public float ReactionRadius { get; set; } = 3.5f;
            public float ReactionCooldown { get; set; } = 3f;
            public float ReactionSec { get; set; } = 1.5f;
            public float ReactionBurst { get; set; } = 0.5f;
            /// <summary>Stacking statuses (ForgeStage.StatusStack: lowered values, damage ticks): most stacks on a target, share of
            /// the status each stack gives, creation points and Dao Essence of the status x these.</summary>
            public int StatusStackMax { get; set; } = 5;
            public float StatusStackValue { get; set; } = 0.3f;
            public float StatusStackPoints { get; set; } = 1.75f;
            public float StatusStackEssence { get; set; } = 1.75f;
            /// <summary>Kinds of the status Seal (ForgeSealEnum name): share of its price, its durations x this.</summary>
            public Dictionary<string, _SealKind> SealKinds { get; set; } = new Dictionary<string, _SealKind>
            {
                ["All"] = new _SealKind { Price = 1f, SecMul = 1f },
                ["SkillLeft"] = new _SealKind { Price = 0.4f, SecMul = 2f },
                ["SkillRight"] = new _SealKind { Price = 0.45f, SecMul = 2f },
                ["Step"] = new _SealKind { Price = 0.35f, SecMul = 2f },
                ["Ultimate"] = new _SealKind { Price = 0.35f, SecMul = 2f },
                ["Random"] = new _SealKind { Price = 0.3f, SecMul = 2f },
                ["Heart"] = new _SealKind { Price = 0.4f, SecMul = 2f },
                ["Treasure"] = new _SealKind { Price = 0.3f, SecMul = 2f },
            };
            /// <summary>A moving monster called comes back beside its caster when farther than this and no enemy is within half of it.</summary>
            public float SummonLeash { get; set; } = 10f;
            /// <summary>MP of a cast per monster it calls (% of max MP); most monsters called by one unit alive at once (the oldest
            /// leaves the battle for a new one; 0: no limit).</summary>
            public int SummonMpPercent { get; set; } = 3;
            /// <summary>A unit whose body (UnitCtrlBase.size, width x height: a cultivator 0.44) is above this is never pushed /
            /// pulled by a forged art (0: any size); bosses and units the game protects from control never are.</summary>
            public float PushMaxBodySize { get; set; } = 2f;
            /// <summary>A body up to this is pushed / pulled the whole distance; a larger one by this / its body (a bear 0.6: 73 %,
            /// a body of 1: 44 %).</summary>
            public float PushRefBodySize { get; set; } = 0.44f;
            public int SummonMaxAlive { get; set; } = 6;
            /// <summary>Price of a monster called (insight, Dao Essence, MP) x (1 + this x log2 of its HP rank in the catalog): a
            /// stronger monster costs more (0: all the same).</summary>
            public float SummonTierCost { get; set; } = 0.25f;
            /// <summary>A status that takes the control of the target lasts this share on a boss; a boss the game protects (Stoic)
            /// is slowed for that time instead.</summary>
            public float BossControlFactor { get; set; } = 0.5f;
            /// <summary>Highest lasting resistance of a unit to a status, all the sources of other mods together (DocApi
            /// SetStatusResist / RegisterStatusResistProvider: 1 - product of (1 - r)), 0..1; a stance is drawn after it.</summary>
            public float StatusResistCap { get; set; } = 0.9f;
            /// <summary>Books of a dead creator are forgotten after this many years without an owner.</summary>
            public int ForgetBooksYears { get; set; } = 5;
            /// <summary>Share of the NPC creations that are heart arts (their trigger drawn).</summary>
            public float NpcHeartShare { get; set; } = 0.15f;
            /// <summary>Dao Essence of a summon / stance stage: per monster called, per 10% of heal / attack / defense.</summary>
            public float CostPerSummon { get; set; } = 6f;
            public float CostPerStance10 { get; set; } = 2f;
            /// <summary>A % of resistance of a stance (ForgeStage.ResistPercent) is priced as this many % of attack.</summary>
            public float StanceResistWeight { get; set; } = 1.5f;
            /// <summary>Duration of a stance: up to StanceFreeSec at the plain price, every second above it adds this share to the
            /// price of its attack / defense / resistance (the heal comes once: not priced by the duration).</summary>
            public float StanceFreeSec { get; set; } = 6f;
            public float StancePricePerSec { get; set; } = 0.1f;
            /// <summary>A stance that stacks (ForgeStage.StanceStack): creation points / Dao Essence of its attack and defense x this.</summary>
            public float StanceStackPoints { get; set; } = 2.5f;
            public float StanceStackEssence { get; set; } = 2.5f;
            /// <summary>Level of the monsters called = realm x this (the game scales monsters by level).</summary>
            public int SummonLevelPerGrade { get; set; } = 5;
            /// <summary>A monster called has at least this share of the caster's max HP / attack.</summary>
            public float SummonHpShare { get; set; } = 1.2f;
            /// <summary>Defense of a monster called: at least this share of the caster's.</summary>
            public float SummonDefenseShare { get; set; } = 0.8f;
            /// <summary>Size of the effect (Scale): damage x size ^ -this (spread over the area), MP % of max per size above 1, points per 0.1 away from 1.</summary>
            public float ScaleDamagePow { get; set; } = 0.5f;
            public float ScaleMpPercent { get; set; } = 6f;
            public float PointsPerScale10 { get; set; } = 1f;
            public float SummonAttackShare { get; set; } = 0.3f;

            /// <summary>
            /// Creation points (the creator's insight is the most a martial art may need): by kind, per hit beyond the first,
            /// per monster, per 10 % of a stance, per x1 of damage of the power options, of a heart art trigger (per 10 %
            /// of chance, per second of cooldown under 10).
            /// </summary>
            public float PointsSkillLeft { get; set; } = 10f;
            public float PointsSkillRight { get; set; } = 15f;
            public float PointsStep { get; set; } = 5f;
            public float PointsUltimate { get; set; } = 25f;
            public float PointsAbility { get; set; } = 15f;
            public float PointsPerExtra { get; set; } = 2f;
            /// <summary>Share of power x attack a target of the player's realm loses (the rest: its defense, resistance), used for the
            /// estimate on the target until the player's own battles measured it (SkillForgeEvent.LandedRatio).</summary>
            public float DefaultLandedRatio { get; set; } = 0.5f;
            /// <summary>Effects never offered to Dao Insight (paths): effects of the game that are a unit of a skill
            /// (heluoyuciji: a tentacle of a boss), they break the battle when shown alone.</summary>
            public List<string> BannedEffects { get; set; } = new List<string> { "Effect\\Battle\\Skill\\heluoyuciji", "Effect\\Battle\\Skill\\heluoyuciji2" };
            /// <summary>An extra projectile (Count of a Projectile stage): creation points / Dao Essence (more than another hit).</summary>
            public float PointsPerExtraProjectile { get; set; } = 4f;
            public float CostPerExtraProjectile { get; set; } = 2.5f;
            /// <summary>With Taoist loaded (it adds to every hit: basis, MP...): extra hits, projectiles and faster ticks
            /// cost this many times more creation points / Dao Essence.</summary>
            public float TaoistExtraHitMul { get; set; } = 2.5f;
            /// <summary>Ticks of a damage status: default / shortest / longest time between two (ms); creation points / Dao
            /// Essence per x1 of ticks above the default rate (a slower rate gives them back).</summary>
            public int DotTickMs { get; set; } = 500;
            public int DotTickMinMs { get; set; } = 250;
            public int DotTickMaxMs { get; set; } = 2000;
            public float PointsDotTickRate { get; set; } = 10f;
            public float EssenceDotTickRate { get; set; } = 5f;
            /// <summary>With Taoist (each tick gets its flat additions: x3.6 a tick in TB-05): creation points / Dao Essence per
            /// tick a second of a damage status at its default rate, x the share of the status.</summary>
            public float TaoistPointsPerTickSec { get; set; } = 3f;
            public float TaoistEssencePerTickSec { get; set; } = 1.5f;
            /// <summary>Damage added to each tick: flat (most / least) and % of the caster's attack (most / least); creation
            /// points / Dao Essence per +100 flat, per +1 %.</summary>
            public int DotFlatMax { get; set; } = 300;
            public int DotFlatMin { get; set; } = -100;
            public float DotAtkPercentMax { get; set; } = 3f;
            public float DotAtkPercentMin { get; set; } = -1f;
            public float PointsPerDotFlat100 { get; set; } = 3f;
            public float EssencePerDotFlat100 { get; set; } = 1.5f;
            public float PointsPerDotAtkPercent { get; set; } = 4f;
            public float EssencePerDotAtkPercent { get; set; } = 2f;
            public float PointsPerSummon { get; set; } = 8f;
            public float PointsPerStance10 { get; set; } = 3f;
            public float PointsPerBoost { get; set; } = 40f;
            public float PointsPerTriggerChance10 { get; set; } = 1f;
            public float PointsPerFastTrigger { get; set; } = 1f;
            /// <summary>The insight a martial art may use: the creator's insight x this.</summary>
            public float PointsInsightFactor { get; set; } = 1f;

            /// <summary>
            /// Statuses (ForgeStatusEnum name): creation points, Dao Essence, damage cut of the stage, MP spent per cast
            /// (%), strength (damage per second as a share of a hit, or %, or distance), longest duration (s), effect shown.
            /// Points and Dao Essence are for 100 % / the default duration, less for a smaller chance / shorter time.
            /// </summary>
            public Dictionary<string, _Status> Statuses { get; set; } = new Dictionary<string, _Status>
            {
                ["Burn"] = new _Status { Points = 12, Essence = 8, DamageCut = 0.15f, Value = 0.12f, DefaultSec = 4, MaxSec = 8, Effect = "Effect\\Battle\\Unit\\huoyan" },
                ["Poison"] = new _Status { Points = 12, Essence = 8, DamageCut = 0.15f, Value = 0.09f, DefaultSec = 6, MaxSec = 10, Effect = "Effect\\Battle\\Unit\\zhongdu" },
                ["Bleed"] = new _Status { Points = 10, Essence = 7, DamageCut = 0.12f, Value = 0.09f, DefaultSec = 4, MaxSec = 8, Effect = "Effect\\Battle\\Unit\\liuxue" },
                ["Chill"] = new _Status { Points = 8, Essence = 6, DamageCut = 0.1f, Value = 40f, DefaultSec = 3, MaxSec = 6, Effect = "Effect\\Battle\\Unit\\jiansubing" },
                ["Freeze"] = new _Status { Points = 20, Essence = 14, DamageCut = 0.3f, MpPercent = 5, DefaultSec = 1, MaxSec = 2, Effect = "Effect\\Battle\\Unit\\bingdong" },
                ["Paralyze"] = new _Status { Points = 18, Essence = 12, DamageCut = 0.25f, MpPercent = 4, DefaultSec = 1, MaxSec = 2, Effect = "Effect\\Battle\\Unit\\mabi" },
                ["Stun"] = new _Status { Points = 18, Essence = 12, DamageCut = 0.25f, MpPercent = 4, DefaultSec = 1, MaxSec = 2, Effect = "Effect\\Battle\\Unit\\xuanyun" },
                ["ArmorBreak"] = new _Status { Points = 10, Essence = 7, DamageCut = 0.1f, Value = 25f, DefaultSec = 4, MaxSec = 8, Effect = "Effect\\Battle\\Unit\\boss_chujian_yandun_posui" },
                ["Weaken"] = new _Status { Points = 10, Essence = 7, DamageCut = 0.1f, Value = 25f, DefaultSec = 4, MaxSec = 8, Effect = "Effect\\Battle\\Unit\\huoyanhei" },
                ["Knockback"] = new _Status { Points = 8, Essence = 5, DamageCut = 0.1f, Value = 2.5f, DefaultSec = 1, MaxSec = 1, Effect = "" },
                ["Seal"] = new _Status { Points = 15, Essence = 10, DamageCut = 0.2f, MpPercent = 3, DefaultSec = 2, MaxSec = 3, Effect = "Effect\\Battle\\Unit\\jiansuwuji" },
                ["Blind"] = new _Status { Points = 12, Essence = 8, DamageCut = 0.15f, MpPercent = 2, Value = 40f, DefaultSec = 3, MaxSec = 5, Effect = "Effect\\Battle\\Unit\\mingshou1_fengyin", EffectY = 1f },
                ["Root"] = new _Status { Points = 24, Essence = 16, DamageCut = 0.25f, MpPercent = 5, DefaultSec = 2, MaxSec = 3, Effect = "Effect\\Battle\\Unit\\chanrao" },
            };

            /// <summary>Special effects (ForgeForms.SPECIAL names but Root, a status): see _Special.</summary>
            public Dictionary<string, _Special> Specials { get; set; } = new Dictionary<string, _Special>
            {
                ["FieldTime"] = new _Special { Points = 60, Essence = 40, PointsPerSec = 4, EssencePerSec = 1.5f, MaxSec = 8, UpkeepPercent = 2, Value = 50,
                    Usages = new List<string> { "field", "aura", "debuff" }, Elements = new List<string> { "frost" },
                    Tags = new List<string> { "slow", "mist", "haze", "time", "clock", "freeze", "bubble", "dome", "ice-crystal" } },
                ["FieldBind"] = new _Special { Points = 55, Essence = 35, PointsPerSec = 4, EssencePerSec = 1.5f, MaxSec = 8, UpkeepPercent = 2, Value = 1.5f, Sec = 4,
                    Usages = new List<string> { "field", "debuff", "aura", "aoe" },
                    Tags = new List<string> { "vines", "entangle", "chain", "tether", "seal", "rune", "formation", "array", "freeze", "icicle", "ice", "crystal", "crystals", "rocks", "rock", "spikes", "spike", "quicksand", "bamboo", "glyph", "talisman", "erosion" } },
                ["FieldGravity"] = new _Special { Points = 45, Essence = 30, PointsPerSec = 3, EssencePerSec = 1, MaxSec = 8, UpkeepPercent = 1.5f, Value = 6,
                    Usages = new List<string> { "field", "aoe", "aura", "debuff" },
                    Tags = new List<string> { "vortex", "swirl", "black-hole", "pull", "gathering", "converging", "spinning", "whirlwind", "dark-core", "black-orb", "void-bomb", "portal", "quicksand", "circling", "spin" } },
                ["FieldGale"] = new _Special { Points = 40, Essence = 25, PointsPerSec = 3, EssencePerSec = 1, MaxSec = 8, UpkeepPercent = 1.5f, Value = 6,
                    Usages = new List<string> { "field", "aoe", "aura" }, Elements = new List<string> { "wind" },
                    Tags = new List<string> { "whirlwind", "shockwave", "palm-wind", "tornado", "fire-tornado", "breath", "roar", "storm-cloud", "wind", "gust" } },
                ["Seek"] = new _Special { Points = 35, Essence = 20, Usages = new List<string> { "projectile", "slash", "thrust", "chain", "beam" } },
                ["Clone"] = new _Special { Points = 70, Essence = 45, PointsPerSec = 4, EssencePerSec = 2, MaxSec = 15, UpkeepPercent = 2.5f, Value = 40, NeedBoth = false,
                    Usages = new List<string> { "teleport", "summon" },
                    Tags = new List<string> { "afterimage", "spirit-figure", "figure", "transform", "blink", "ghost" } },
            };

            /// <summary>
            /// Flaws (ForgeFlawEnum name): creation points given back, Dao Essence cut (share), quality score added,
            /// strength (%, degrees), duration (s).
            /// </summary>
            public Dictionary<string, _Flaw> Flaws { get; set; } = new Dictionary<string, _Flaw>
            {
                ["Backlash"] = new _Flaw { Points = 6, EssenceCut = 0.1f, Quality = 4, Value = 5f },
                ["Unstable"] = new _Flaw { Points = 6, EssenceCut = 0.1f, Quality = 4, Value = 15f },
                ["Drained"] = new _Flaw { Points = 5, EssenceCut = 0.08f, Quality = 3, Value = 20f, Sec = 4f },
                ["Wild"] = new _Flaw { Points = 4, EssenceCut = 0.06f, Quality = 3, Value = 25f },
                ["Bound"] = new _Flaw { Points = 5, EssenceCut = 0.08f, Quality = 3 },
                ["Rooted"] = new _Flaw { Points = 4, EssenceCut = 0.06f, Quality = 2 },
                ["SelfHurt"] = new _Flaw { Points = 6, EssenceCut = 0.1f, Quality = 4, Value = 10f },
                ["Exposed"] = new _Flaw { Points = 7, EssenceCut = 0.12f, Quality = 5, Value = 15f },
                ["ShortReach"] = new _Flaw { Points = 4, EssenceCut = 0.06f, Quality = 2, Value = 30f },
                ["Sluggish"] = new _Flaw { Points = 4, EssenceCut = 0.06f, Quality = 2, Value = 30f, Sec = 3f },
                ["SlowStart"] = new _Flaw { Points = 5, EssenceCut = 0.08f, Quality = 3, Sec = 8f },
                ["ManaBurn"] = new _Flaw { Points = 5, EssenceCut = 0.08f, Quality = 3, Value = 8f },
            };
            /// <summary>Quality score added per creation point left unused (the insight of the creator not put in the art).</summary>
            public float QualityPerLeftoverPoint { get; set; } = 0.2f;
            /// <summary>The Dao Essence of a book is at least this share of its price without flaws.</summary>
            public float FlawMinEssence { get; set; } = 0.4f;
            /// <summary>
            /// What a flaw gives back is x how much it hurts the art (ForgeFormula.FlawRelevance): a homing projectile turned by
            /// a wild aim (share), the casting time at which Rooted hurts fully (s) and its least share, a slow start of a heart
            /// art fired by low HP (share); the FlawFullCount dearest flaws give back in full, the others FlawExtraShare.
            /// </summary>
            public float FlawHomingShare { get; set; } = 0.3f;
            public float FlawRootedFullSec { get; set; } = 1.5f;
            public float FlawRootedMin { get; set; } = 0.2f;
            public float FlawLateShare { get; set; } = 0.2f;
            public int FlawFullCount { get; set; } = 2;
            public float FlawExtraShare { get; set; } = 0.5f;

            /// <summary>
            /// Arts Fusion: MP % of the max added at every cast by each fusion (the MP of both arts), cooldown = the longest of
            /// the two x FusionCooldownMul, Dao Essence = the price of the fused art x FusionEssenceFactor (at least FusionCost).
            /// </summary>
            public int FusionMpPercent { get; set; } = 5;
            public float FusionCooldownMul { get; set; } = 1.2f;
            public float FusionEssenceFactor { get; set; } = 0.8f;

            /// <summary>Damage of a stage played under a condition (Arts Fusion): x this.</summary>
            public float ConditionPrevHit { get; set; } = 1.2f;
            public float ConditionTargetLowHp { get; set; } = 1.35f;
            public float ConditionTargetHasStatus { get; set; } = 1.3f;
            /// <summary>A condition TargetHasStatus that an earlier stage of the art makes sure of (its status chance at least
            /// ConditionSelfChance %): this share of its bonus. The conditions read the enemies within ConditionReach of where
            /// the stage acts (its radius + this; at least this).</summary>
            public int ConditionSelfChance { get; set; } = 50;
            public float ConditionSelfShare { get; set; } = 0.5f;
            public float ConditionReach { get; set; } = 1.5f;

            /// <summary>Drafts the player keeps (Dao Insight); chance to note the structure of an NPC's forged art that hits the player (x the comprehension chance).</summary>
            public int MaxDrafts { get; set; } = 10;
            public float TechniqueChanceFactor { get; set; } = 0.5f;

            /// <summary>Damage bonus of a fused martial art (all its stages).</summary>
            public float FusionDamageBonus { get; set; } = 1.25f;

            /// <summary>Insight (talent) and luck weights of the quality roll; score at which the mean quality is 6.</summary>
            public float QualityTalentWeight { get; set; } = 0.7f;
            public float QualityLuckWeight { get; set; } = 0.3f;
            public float QualityFullScore { get; set; } = 150f;

            /// <summary>Effects the player knows at the start of a save.</summary>
            public int StarterEffects { get; set; } = 12;
            /// <summary>Chance to comprehend an effect seen in a battle (once per effect and battle), plus per point of insight.</summary>
            public float UnlockChance { get; set; } = 0.03f;
            public float UnlockChancePerTalent { get; set; } = 0.0004f;
            /// <summary>
            /// The chance by the martial art that showed the effect: x (1 + UnlockGradeFactor x (player realm - its realm)),
            /// between UnlockMinFactor and UnlockMaxFactor, x (1 - UnlockLevelFactor x (its quality - 1)) (at least UnlockMinFactor).
            /// An effect shown by no martial art (scene, weather...) is not comprehended.
            /// </summary>
            public float UnlockGradeFactor { get; set; } = 0.25f;
            public float UnlockLevelFactor { get; set; } = 0.12f;
            public float UnlockMinFactor { get; set; } = 0.1f;
            public float UnlockMaxFactor { get; set; } = 3f;

            /// <summary>Comprehension points to open Arts Fusion (1 per use of a forged martial art in battle, at most InsightPerBattleMax a battle).</summary>
            public int FusionInsightNeeded { get; set; } = 100;
            public int InsightPerBattleMax { get; set; } = 10;
            /// <summary>Realm needed to open Arts Fusion.</summary>
            public int FusionMinGrade { get; set; } = 3;
            /// <summary>Training (mastery) level a learnt martial art needs to be fused (0: the highest of the game).</summary>
            public int FusionMastery { get; set; } = 0;
            /// <summary>Most stages (effects) of a fused martial art.</summary>
            public int MaxStages { get; set; } = 4;

            /// <summary>Chance a year an NPC creates a martial art, x (1 + insight / 100), a twelfth of it on each growth turn of the NPC (with Taoist slower: a turn every GrowUpSpeed months); most books of NPCs remembered.</summary>
            public float NpcYearlyChance { get; set; } = 0.003f;
            public int NpcMaxBooks { get; set; } = 300;
        }

        /// <summary>General switches of the mod.</summary>
        public _BaseConfigs BaseConfigs { get; set; } = new _BaseConfigs();
        /// <summary>Dao Insight / Arts Fusion.</summary>
        public _SkillForge SkillForge { get; set; } = new _SkillForge();
    }
}
