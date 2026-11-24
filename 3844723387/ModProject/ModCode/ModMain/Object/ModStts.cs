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
        public class _SkillForge
        {
            /// <summary>Dao Essence of a unit that never forged.</summary>
            public float StartEssence { get; set; } = 50f;
            /// <summary>Most Dao Essence a unit can hold.</summary>
            public float MaxEssence { get; set; } = 100f;
            /// <summary>Dao Essence back every year: YearlyEssence + YearlyEssencePerTalent x insight (talent) - insight 80: 9.6.</summary>
            public float YearlyEssence { get; set; } = 0f;
            public float YearlyEssencePerTalent { get; set; } = 0.12f;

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
            public float SummonHpShare { get; set; } = 0.5f;
            public float SummonAttackShare { get; set; } = 0.3f;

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
