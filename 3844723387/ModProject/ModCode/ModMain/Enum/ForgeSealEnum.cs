namespace MOD_rLvJjS.Enum
{
    /// <summary>
    /// What the status Seal seals (ForgeStage.SealKind): every art (the default), one slot, one slot at random, the heart arts
    /// or the treasures (magic weapon, pills, items). A narrower seal is cheaper and may last longer (SkillForge.SealKinds).
    /// </summary>
    public enum ForgeSealEnum
    {
        /// <summary>Every martial art and heart art.</summary>
        All = 0,
        /// <summary>The martial art slot.</summary>
        SkillLeft = 1,
        /// <summary>The spirit art slot.</summary>
        SkillRight = 2,
        /// <summary>The movement slot.</summary>
        Step = 3,
        /// <summary>The ultimate slot.</summary>
        Ultimate = 4,
        /// <summary>One of the four slots, drawn at each hit.</summary>
        Random = 5,
        /// <summary>The forged heart arts.</summary>
        Heart = 6,
        /// <summary>Magic weapon, pills, items.</summary>
        Treasure = 7,
    }
}
