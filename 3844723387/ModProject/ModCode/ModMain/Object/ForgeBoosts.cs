namespace MOD_rLvJjS.Object
{
    /// <summary>
    /// Power options of a forged attack (page 2 of Dao Insight): more damage for a price paid at every cast (MP, HP), a
    /// longer casting / cooldown, or a condition (below half HP). A cast whose price cannot be paid does not happen.
    /// </summary>
    public class ForgeBoosts
    {
        /// <summary>Max MP spent at each cast (%).</summary>
        public int MpPercent { get; set; }
        /// <summary>Max HP sacrificed at each cast (%).</summary>
        public int HpPercent { get; set; }
        /// <summary>Longer casting before the first stage (ms).</summary>
        public int ExtraDelayMs { get; set; }
        /// <summary>Cooldown x this (1: normal).</summary>
        public float CooldownMul { get; set; } = 1f;
        /// <summary>Usable only below half HP.</summary>
        public bool Desperate { get; set; }

        public ForgeBoosts Clone() => (ForgeBoosts)MemberwiseClone();
    }
}
