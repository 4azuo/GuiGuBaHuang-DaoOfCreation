namespace MOD_rLvJjS.Enum
{
    /// <summary>How the projectiles of a stage fly (ForgeStage.Path).</summary>
    public enum ForgePathEnum
    {
        /// <summary>Straight (or homing).</summary>
        Straight = 0,
        /// <summary>Swaying from side to side.</summary>
        Wave = 1,
        /// <summary>Out to the sides, then closing in on the target point.</summary>
        Arc = 2,
        /// <summary>Through the enemies to its range, then back to the caster: may hit twice.</summary>
        Boomerang = 3,
        /// <summary>From the target hit to the nearest other one (BounceCount times, weaker each time).</summary>
        Bounce = 4,
    }

    /// <summary>When the projectiles of a stage leave (ForgeStage.Rhythm).</summary>
    public enum ForgeRhythmEnum
    {
        /// <summary>All at once.</summary>
        Together = 0,
        /// <summary>One after the other (IntervalMs).</summary>
        Sequence = 1,
        /// <summary>They gather around the caster, then all leave for the target.</summary>
        Hover = 2,
    }

    /// <summary>Where the traps of a stage are laid (ForgeStage.Layout).</summary>
    public enum ForgeLayoutEnum
    {
        /// <summary>In a ring around the target point.</summary>
        Ring = 0,
        /// <summary>In a line across the aim, at the target point.</summary>
        Line = 1,
        /// <summary>Along the way from the caster to the target point.</summary>
        Path = 2,
        /// <summary>In a ring around the caster.</summary>
        Caster = 3,
    }

    /// <summary>What a field does (ForgeStage.Field): hits, or helps the caster and its allies who stand in it.</summary>
    public enum ForgeFieldEnum
    {
        Steady = 0,
        /// <summary>Its radius grows.</summary>
        Grow = 1,
        /// <summary>Its radius shrinks to its centre.</summary>
        Shrink = 2,
        /// <summary>Its hits pull to its centre.</summary>
        Pull = 3,
        /// <summary>Heals, at every interval.</summary>
        Heal = 4,
        /// <summary>Attack up.</summary>
        Might = 5,
        /// <summary>Defense up.</summary>
        Guard = 6,
    }

    /// <summary>Marks of the hits of a stage (ForgeStage.Mark): put, or burst for more damage.</summary>
    public enum ForgeMarkEnum
    {
        None = 0,
        Apply = 1,
        Detonate = 2,
    }
}
