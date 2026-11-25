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
            /// <summary>Dao Essence back every year: YearlyEssence + YearlyEssencePerTalent x insight (talent) = insight/100: insight 80 -> 0.8 a year (the years of a cultivator are long).</summary>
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
            /// Hit power of one cast (all hits, before the defense of the target) = attack in battle x multiplier of the kind
            /// x (1 + DamagePerLevel x (quality - 1)). Measured (TB-03, realm 1): about the damage of an attack of the game.
            /// </summary>
            public float DamageSkillLeft { get; set; } = 0.06f;
            public float DamageSkillRight { get; set; } = 0.13f;
            public float DamageUltimate { get; set; } = 0.36f;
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

            /// <summary>Hit power of a heart art cast by its trigger = attack in battle x this.</summary>
            public float DamageAbility { get; set; } = 0.05f;
            /// <summary>Dao Essence of a summon / stance stage: per monster called, per 10% of heal / attack / defense.</summary>
            public float CostPerSummon { get; set; } = 6f;
            public float CostPerStance10 { get; set; } = 2f;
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
            /// <summary>Share of the hit value of a forged hit the target loses (the game reduces it: measured ~0.1 by TB-05),
            /// used for the estimate on the target until the player's own battles measured it (SkillForgeEvent.LandedRatio).</summary>
            public float DefaultLandedRatio { get; set; } = 0.1f;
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
                ["Burn"] = new _Status { Points = 12, Essence = 8, DamageCut = 0.15f, Value = 0.3f, DefaultSec = 4, MaxSec = 8, Effect = "Effect\\Battle\\Unit\\huoyan" },
                ["Poison"] = new _Status { Points = 12, Essence = 8, DamageCut = 0.15f, Value = 0.2f, DefaultSec = 6, MaxSec = 10, Effect = "Effect\\Battle\\Unit\\zhongdu" },
                ["Bleed"] = new _Status { Points = 10, Essence = 7, DamageCut = 0.12f, Value = 0.2f, DefaultSec = 4, MaxSec = 8, Effect = "Effect\\Battle\\Unit\\liuxue" },
                ["Chill"] = new _Status { Points = 8, Essence = 6, DamageCut = 0.1f, Value = 40f, DefaultSec = 3, MaxSec = 6, Effect = "Effect\\Battle\\Unit\\jiansubing" },
                ["Freeze"] = new _Status { Points = 20, Essence = 14, DamageCut = 0.3f, MpPercent = 5, DefaultSec = 1, MaxSec = 2, Effect = "Effect\\Battle\\Unit\\bingdong" },
                ["Paralyze"] = new _Status { Points = 18, Essence = 12, DamageCut = 0.25f, MpPercent = 4, DefaultSec = 1, MaxSec = 2, Effect = "Effect\\Battle\\Unit\\mabi" },
                ["Stun"] = new _Status { Points = 18, Essence = 12, DamageCut = 0.25f, MpPercent = 4, DefaultSec = 1, MaxSec = 2, Effect = "Effect\\Battle\\Unit\\xuanyun" },
                ["ArmorBreak"] = new _Status { Points = 10, Essence = 7, DamageCut = 0.1f, Value = 25f, DefaultSec = 4, MaxSec = 8, Effect = "Effect\\Battle\\Unit\\boss_chujian_yandun_posui" },
                ["Weaken"] = new _Status { Points = 10, Essence = 7, DamageCut = 0.1f, Value = 25f, DefaultSec = 4, MaxSec = 8, Effect = "Effect\\Battle\\Unit\\huoyanhei" },
                ["Knockback"] = new _Status { Points = 8, Essence = 5, DamageCut = 0.1f, Value = 2.5f, DefaultSec = 1, MaxSec = 1, Effect = "" },
                ["Seal"] = new _Status { Points = 15, Essence = 10, DamageCut = 0.2f, MpPercent = 3, DefaultSec = 2, MaxSec = 3, Effect = "Effect\\Battle\\Unit\\jiansuwuji" },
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

            /// <summary>Chance a year an NPC creates a martial art, x (1 + insight / 100); most books of NPCs remembered.</summary>
            public float NpcYearlyChance { get; set; } = 0.003f;
            public int NpcMaxBooks { get; set; } = 300;
        }

        /// <summary>General switches of the mod.</summary>
        public _BaseConfigs BaseConfigs { get; set; } = new _BaseConfigs();
        /// <summary>Dao Insight / Arts Fusion.</summary>
        public _SkillForge SkillForge { get; set; } = new _SkillForge();
    }
}
