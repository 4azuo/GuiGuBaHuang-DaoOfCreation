using MOD_rLvJjS.Enum;

namespace MOD_rLvJjS.Object
{
    /// <summary>
    /// One stage of a forged martial art: an effect and how it hits (set on page 2 of the Dao Insight window). A fused
    /// martial art has the stages of its two sources, played one after the other.
    /// </summary>
    public class ForgeStage
    {
        /// <summary>Resource path of the effect ("Effect\Battle\Skill\Aixin").</summary>
        public string EffectPath { get; set; }
        public ForgePatternEnum Pattern { get; set; }
        /// <summary>Casting time: delay after the previous stage (the first: after the cast), ms.</summary>
        public int DelayMs { get; set; }
        /// <summary>Size of the effect (1 = as made).</summary>
        public float Scale { get; set; } = 1f;
        /// <summary>Degrees the effect is turned from its own direction (an effect drawn sideways, a sword flying flat):
        /// added to the direction of a projectile, to the angle of every other effect of the stage.</summary>
        public float AngleDeg { get; set; }
        /// <summary>How long an effect stays (ms) - looping effects are removed after it.</summary>
        public int LifeMs { get; set; } = 1500;
        /// <summary>Projectiles (Projectile) or strikes (Rain).</summary>
        public int Count { get; set; } = 1;
        /// <summary>Fan of the projectiles (degrees).</summary>
        public float SpreadDeg { get; set; } = 30f;
        /// <summary>Projectile speed and range (world units).</summary>
        public float Speed { get; set; } = 10f;
        public float Range { get; set; } = 10f;
        /// <summary>Projectiles: how fast they turn to the nearest enemy in front (degrees a second, 0: straight), targets they go
        /// through beyond the first.</summary>
        public float HomingDeg { get; set; }
        public int Pierce { get; set; }
        /// <summary>Projectiles: how they fly, when they leave.</summary>
        public ForgePathEnum Path { get; set; }
        public ForgeRhythmEnum Rhythm { get; set; }
        /// <summary>Damage given up (%) for cheaper and more projectiles / strikes / traps.</summary>
        public int Scatter { get; set; }
        /// <summary>Traps: where they are laid; a trap touched / a field laid waits this long (ms), then hits harder.</summary>
        public ForgeLayoutEnum Layout { get; set; }
        public int FuseMs { get; set; }
        /// <summary>What a field does.</summary>
        public ForgeFieldEnum Field { get; set; }
        /// <summary>Marks put / burst by the hits.</summary>
        public ForgeMarkEnum Mark { get; set; }
        /// <summary>Radius of a strike / rain / area.</summary>
        public float Radius { get; set; } = 2.5f;
        /// <summary>Hits of a strike / area.</summary>
        public int Hits { get; set; } = 1;
        /// <summary>Time between two hits / strikes (ms).</summary>
        public int IntervalMs { get; set; } = 300;
        /// <summary>Summon: monster called (BattleUnitAttr id, SummonCatalogHelper).</summary>
        public int SummonId { get; set; }
        /// <summary>Summon: the monsters stay where they are called (each at a random spot within Radius of the caster)
        /// instead of moving to fight.</summary>
        public bool SummonStay { get; set; }
        /// <summary>Stance: HP healed, attack and defense added for LifeMs (% of the caster's).</summary>
        public int HealPercent { get; set; }
        public int AttackPercent { get; set; }
        public int DefensePercent { get; set; }

        /// <summary>Status put on the targets hit (page 3): which, chance of a hit (%), how long (s).</summary>
        public ForgeStatusEnum Status { get; set; }
        public int StatusChance { get; set; } = 30;
        public float StatusSec { get; set; } = 3f;
        /// <summary>A status that deals damage: time between two ticks (ms), damage added to each tick (flat, and % of the
        /// caster's attack; less than 0: softer ticks).</summary>
        public int StatusTickMs { get; set; } = 500;
        public int StatusFlat { get; set; }
        public float StatusAtkPercent { get; set; }
        /// <summary>A stage after the first: when it plays (Arts Fusion), its value (TargetLowHp: HP %).</summary>
        public ForgeConditionEnum Condition { get; set; }
        public int ConditionValue { get; set; } = 50;
        /// <summary>Hits this stage gives on one target that stands in all of it.</summary>
        [Newtonsoft.Json.JsonIgnore]
        public int ExpectedHits => Pattern == ForgePatternEnum.Projectile && Path == ForgePathEnum.Boomerang ? 2 * System.Math.Max(1, Count)
            : Pattern == ForgePatternEnum.Projectile || Pattern == ForgePatternEnum.Rain ? System.Math.Max(1, Count)
            : Pattern == ForgePatternEnum.Summon || Pattern == ForgePatternEnum.Stance || Pattern == ForgePatternEnum.Trap ? 1
            : Pattern == ForgePatternEnum.Field ? FieldTicks : System.Math.Max(1, Hits);
        /// <summary>Hits of a field: its duration / its interval.</summary>
        [Newtonsoft.Json.JsonIgnore]
        public int FieldTicks => System.Math.Max(1, LifeMs / System.Math.Max(100, IntervalMs));
        /// <summary>Hits / traps / monsters this stage makes beyond the first (creation points, Dao Essence).</summary>
        [Newtonsoft.Json.JsonIgnore]
        public int Extras => Pattern == ForgePatternEnum.Trap ? System.Math.Max(0, Count - 1) : System.Math.Max(0, ExpectedHits - 1);

        /// <summary>Radius of the hits of a strike / area / trap / field: its radius x the size of the effect.</summary>
        [Newtonsoft.Json.JsonIgnore]
        public float AreaRadius => Radius * System.Math.Max(0.1f, Scale);

        /// <summary>A stage that hits (not a summon / stance).</summary>
        [Newtonsoft.Json.JsonIgnore]
        public bool DoesHit => Pattern != ForgePatternEnum.Summon && Pattern != ForgePatternEnum.Stance && !IsSupport;

        /// <summary>A field that helps instead of hitting.</summary>
        [Newtonsoft.Json.JsonIgnore]
        public bool IsSupport => Pattern == ForgePatternEnum.Field && Field >= ForgeFieldEnum.Heal;

        /// <summary>A copy (fusion, page 2 edits).</summary>
        public ForgeStage Clone() => (ForgeStage)MemberwiseClone();
    }
}
