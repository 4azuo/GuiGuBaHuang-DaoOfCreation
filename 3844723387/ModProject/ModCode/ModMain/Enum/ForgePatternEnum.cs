namespace MOD_rLvJjS.Enum
{
    /// <summary>
    /// How a stage of a forged martial art hits (ForgeStage.Pattern, ForgeSim).
    /// </summary>
    public enum ForgePatternEnum
    {
        /// <summary>Projectiles fly from the caster towards the aim (count, spread, speed, range); each hits once.</summary>
        Projectile = 0,
        /// <summary>The effect strikes the target point (radius, hits, interval).</summary>
        Strike = 1,
        /// <summary>Effects fall at random points around the target (count, radius, interval).</summary>
        Rain = 2,
        /// <summary>The effect stays on the caster and hits around it (radius, hits, interval).</summary>
        Area = 3,
        /// <summary>Monsters of the game called to fight for the caster for a while (monster, count, duration).</summary>
        Summon = 4,
        /// <summary>A stance on the caster for a while: heal, attack and defense up (semi-active: cast from an active slot).</summary>
        Stance = 5,
    }
}
