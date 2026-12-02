namespace MOD_rLvJjS.Enum
{
    /// <summary>
    /// Status a forged stage may put on the targets it hits (page 3 of Dao Insight, by the element of its effect:
    /// ForgeFormula.StatusesFor), played by ForgeStatuses in a battle. Each has a price (creation points, Dao Essence,
    /// damage cut, MP) set in mod_configs.json (SkillForge.Statuses).
    /// </summary>
    public enum ForgeStatusEnum
    {
        None = 0,
        /// <summary>Fire: damage every second.</summary>
        Burn = 1,
        /// <summary>Poison, wood: damage every second, long.</summary>
        Poison = 2,
        /// <summary>Blades, blood: damage every second, double while the target moves.</summary>
        Bleed = 3,
        /// <summary>Frost, water, wind, wood: slower moves.</summary>
        Chill = 4,
        /// <summary>Frost, water: cannot move nor use martial arts (short).</summary>
        Freeze = 5,
        /// <summary>Thunder: loses control (short).</summary>
        Paralyze = 6,
        /// <summary>Earth, fist, palm: loses control (short).</summary>
        Stun = 7,
        /// <summary>Earth, spear: lower defense.</summary>
        ArmorBreak = 8,
        /// <summary>Dark, blood, light...: lower attack.</summary>
        Weaken = 9,
        /// <summary>Wind, fist, palm: pushed away.</summary>
        Knockback = 10,
        /// <summary>Thunder, finger, light, spirit: cannot use martial arts.</summary>
        Seal = 11,
        /// <summary>Earth, wood: cannot move nor step, still uses martial arts (special effect: own manual).</summary>
        Root = 12,
        /// <summary>Thunder, wind: blinded - the player's screen dark but a circle around them; another unit's forged casts
        /// aimed wide (Value: degrees at most).</summary>
        Blind = 13,
    }
}
