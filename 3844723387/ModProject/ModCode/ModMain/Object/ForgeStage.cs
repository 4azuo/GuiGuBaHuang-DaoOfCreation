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
        /// <summary>How long an effect stays (ms) - looping effects are removed after it.</summary>
        public int LifeMs { get; set; } = 1500;
        /// <summary>Projectiles (Projectile) or strikes (Rain).</summary>
        public int Count { get; set; } = 1;
        /// <summary>Fan of the projectiles (degrees).</summary>
        public float SpreadDeg { get; set; } = 30f;
        /// <summary>Projectile speed and range (world units).</summary>
        public float Speed { get; set; } = 10f;
        public float Range { get; set; } = 10f;
        /// <summary>Radius of a strike / rain / area.</summary>
        public float Radius { get; set; } = 2.5f;
        /// <summary>Hits of a strike / area.</summary>
        public int Hits { get; set; } = 1;
        /// <summary>Time between two hits / strikes (ms).</summary>
        public int IntervalMs { get; set; } = 300;
        /// <summary>Summon: monster called (BattleUnitAttr id, SummonCatalogHelper).</summary>
        public int SummonId { get; set; }
        /// <summary>Stance: HP healed, attack and defense added for LifeMs (% of the caster's).</summary>
        public int HealPercent { get; set; }
        public int AttackPercent { get; set; }
        public int DefensePercent { get; set; }

        /// <summary>Hits this stage gives on one target that stands in all of it.</summary>
        [Newtonsoft.Json.JsonIgnore]
        public int ExpectedHits => Pattern == ForgePatternEnum.Projectile || Pattern == ForgePatternEnum.Rain ? System.Math.Max(1, Count)
            : Pattern == ForgePatternEnum.Summon || Pattern == ForgePatternEnum.Stance ? 1 : System.Math.Max(1, Hits);

        /// <summary>A stage that hits (not a summon / stance).</summary>
        [Newtonsoft.Json.JsonIgnore]
        public bool DoesHit => Pattern != ForgePatternEnum.Summon && Pattern != ForgePatternEnum.Stance;

        /// <summary>A copy (fusion, page 2 edits).</summary>
        public ForgeStage Clone() => (ForgeStage)MemberwiseClone();
    }
}
