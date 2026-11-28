namespace MOD_rLvJjS.Const
{
    /// <summary>
    /// Dao of Creation constants: version, required ModLib version, event cache ids.
    /// </summary>
    public static class ModConst
    {
        /// <summary>Version of the mod (release tag DaoOfCreation-&lt;version&gt;, title screen button, autotest reports).</summary>
        public const string DAO_OF_CREATION_VERSION = "1.0.03";
        /// <summary>Lowest ModLib version this mod is built for (warning on the title screen when older).</summary>
        public const string MODLIB_REQUIRED_VERSION = "2.3.06";

        //Events
        public const string UI_TITLE_SCREEN_EVENT = "DOC_UITitleScreenEvent";
        public const string AUTOTEST_EVENT = "DOC_AutoTestEvent";
        public const string SKILL_FORGE_EVENT = "DOC_SkillForgeEvent";
        public const string FORGE_HIT_EVENT = "DOC_ForgeHitEvent";

        //Skills (ModSkill)
        public const string FORGED_SKILL = "DOC_ForgedSkill";
    }
}
