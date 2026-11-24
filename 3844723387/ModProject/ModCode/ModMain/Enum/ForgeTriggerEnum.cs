namespace MOD_rLvJjS.Enum
{
    /// <summary>
    /// When a forged heart art (passive, Mind slots) casts its stages by itself in a battle (ForgePassives). Each has a
    /// chance, a cooldown and, for some, a value (TriggerValue).
    /// </summary>
    public enum ForgeTriggerEnum
    {
        /// <summary>When the battle starts (once).</summary>
        BattleStart = 0,
        /// <summary>Every TriggerValue seconds.</summary>
        Periodic = 1,
        /// <summary>When the unit is hit.</summary>
        OnHit = 2,
        /// <summary>When the unit kills an enemy.</summary>
        OnKill = 3,
        /// <summary>When the HP of the unit falls below TriggerValue % (once a battle).</summary>
        LowHp = 4,
        /// <summary>After the unit uses a martial art (attack, spell, ultimate).</summary>
        AfterSkill = 5,
        /// <summary>After the unit uses its step.</summary>
        AfterStep = 6,
        /// <summary>When the MP of the unit falls below TriggerValue % (once a battle).</summary>
        LowMp = 7,
        /// <summary>Every TriggerValue hits the unit gives.</summary>
        EveryHits = 8,
    }
}
