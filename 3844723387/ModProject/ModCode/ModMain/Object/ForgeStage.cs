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
        /// <summary>Projectiles that home: the target they choose (a lock is a special effect).</summary>
        public ForgeSeekEnum Seek { get; set; }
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
        /// <summary>Stance: chance (%) to shrug off each harmful effect of a forged art (statuses, pulls, binding zones) for
        /// LifeMs; a zone that acts all the time (time slowed, gravity, gale) is that much weaker.</summary>
        public int ResistPercent { get; set; }
        /// <summary>Stance cast again while it lasts: true - its attack / defense are added once more (each cast its own end),
        /// dearer (StanceStackPoints, StanceStackEssence); false - only renewed. Written only when true (the codes of the arts
        /// without it stay the same).</summary>
        [Newtonsoft.Json.JsonProperty(DefaultValueHandling = Newtonsoft.Json.DefaultValueHandling.Ignore)]
        public bool StanceStack { get; set; }

        /// <summary>Status put on the targets hit (page 3): which, chance of a hit (%), how long (s).</summary>
        public ForgeStatusEnum Status { get; set; }
        public int StatusChance { get; set; } = 30;
        public float StatusSec { get; set; } = 3f;
        /// <summary>A status that deals damage: time between two ticks (ms), damage added to each tick (flat, and % of the
        /// caster's attack; less than 0: softer ticks).</summary>
        public int StatusTickMs { get; set; } = 500;
        public int StatusFlat { get; set; }
        public float StatusAtkPercent { get; set; }
        /// <summary>The status stacks on a target hit again (lowered values, damage ticks: up to StatusStackMax, each a share
        /// StatusStackValue of the status); false: a hit again only renews it. Dearer (StatusStackPoints, StatusStackEssence).</summary>
        public bool StatusStack { get; set; }
        /// <summary>The status Seal: what it seals (every art, one slot, the heart arts, the treasures).</summary>
        public ForgeSealEnum SealKind { get; set; }
        /// <summary>A stage after the first: when it plays (Arts Fusion), its value (TargetLowHp: HP %).</summary>
        public ForgeConditionEnum Condition { get; set; }
        public int ConditionValue { get; set; } = 50;
        /// <summary>Hits this stage gives on one target that stands in all of it.</summary>
        [Newtonsoft.Json.JsonIgnore]
        public int ExpectedHits => Pattern == ForgePatternEnum.Projectile && Path == ForgePathEnum.Boomerang ? 2 * System.Math.Max(1, Count)
            : Pattern == ForgePatternEnum.Projectile || Pattern == ForgePatternEnum.Rain ? System.Math.Max(1, Count)
            : Pattern == ForgePatternEnum.Summon || Pattern == ForgePatternEnum.Stance || Pattern == ForgePatternEnum.Trap || Pattern == ForgePatternEnum.Clone ? 1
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
        public bool DoesHit => Pattern != ForgePatternEnum.Summon && Pattern != ForgePatternEnum.Stance && Pattern != ForgePatternEnum.Clone && !IsSupport;

        /// <summary>A field that helps instead of hitting.</summary>
        [Newtonsoft.Json.JsonIgnore]
        public bool IsSupport => Pattern == ForgePatternEnum.Field && (Field == ForgeFieldEnum.Heal || Field == ForgeFieldEnum.Might || Field == ForgeFieldEnum.Guard);

        /// <summary>A special zone (slowed time, binding, gravity, gale): acts on the enemies in it while it lasts.</summary>
        [Newtonsoft.Json.JsonIgnore]
        public bool IsZone => Pattern == ForgePatternEnum.Field && Field >= ForgeFieldEnum.TimeSlow;

        /// <summary>A copy (fusion, page 2 edits).</summary>
        public ForgeStage Clone() => (ForgeStage)MemberwiseClone();
    }
}
