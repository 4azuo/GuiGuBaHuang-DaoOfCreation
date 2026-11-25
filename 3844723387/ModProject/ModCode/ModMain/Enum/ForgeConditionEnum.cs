namespace MOD_rLvJjS.Enum
{
    /// <summary>
    /// When a stage after the first plays (set in step 3 of Arts Fusion): a stage with a condition hits harder
    /// (SkillForge.Condition* of mod_configs.json); when the condition fails the stage is skipped.
    /// </summary>
    public enum ForgeConditionEnum
    {
        /// <summary>Always played.</summary>
        Always = 0,
        /// <summary>The previous stage hit a target.</summary>
        PrevHit = 1,
        /// <summary>A target is below ConditionValue % of its HP.</summary>
        TargetLowHp = 2,
        /// <summary>A target has a status (ForgeStatusEnum).</summary>
        TargetHasStatus = 3,
    }
}
