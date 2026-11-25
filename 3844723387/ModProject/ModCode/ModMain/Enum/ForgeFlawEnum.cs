namespace MOD_rLvJjS.Enum
{
    /// <summary>
    /// A flaw taken by a forged martial art (page 3 of Dao Insight): a drawback in battle for creation points given back,
    /// a cheaper book and a better quality. Numbers in mod_configs.json (SkillForge.Flaws).
    /// </summary>
    public enum ForgeFlawEnum
    {
        /// <summary>The caster loses Value % of its max HP at every cast.</summary>
        Backlash = 0,
        /// <summary>Value % of the casts fail (the price is paid).</summary>
        Unstable = 1,
        /// <summary>After a cast the caster's defense is Value % lower for Sec seconds.</summary>
        Drained = 2,
        /// <summary>The aim turns by up to Value degrees.</summary>
        Wild = 3,
        /// <summary>Usable only above half HP.</summary>
        Bound = 4,
        /// <summary>The caster cannot move while it casts.</summary>
        Rooted = 5,
        /// <summary>The caster loses Value % of the damage it deals.</summary>
        SelfHurt = 6,
        /// <summary>While it is equipped, the caster's defense is Value % lower in battle.</summary>
        Exposed = 7,
        /// <summary>Range and radius of the stages Value % shorter.</summary>
        ShortReach = 8,
        /// <summary>After a cast the caster moves Value % slower for Sec seconds.</summary>
        Sluggish = 9,
        /// <summary>Not usable in the first Sec seconds of a battle.</summary>
        SlowStart = 10,
        /// <summary>Every cast also burns Value % of the max MP.</summary>
        ManaBurn = 11,
    }
}
