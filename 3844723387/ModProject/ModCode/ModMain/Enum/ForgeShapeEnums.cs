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
        // special zones (own manuals, upkeep): they act on the enemies standing in them, and hit as a steady field
        /// <summary>Slowed time: moves, cooldowns and the projectiles they cast slower.</summary>
        TimeSlow = 7,
        /// <summary>Binding: an enemy that comes in is bound (cannot move, still casts) for a while, then not again for a while.</summary>
        Bind = 8,
        /// <summary>Gravity: pulled to its centre all the time.</summary>
        Gravity = 9,
        /// <summary>Gale: pushed out to its edge, cannot walk in.</summary>
        Gale = 10,
    }

    /// <summary>How a homing projectile chooses its target (ForgeStage.Seek; special effect "Seek" for the locks).</summary>
    public enum ForgeSeekEnum
    {
        /// <summary>The nearest target not hit yet in front of it (it never turns back).</summary>
        Front = 0,
        /// <summary>Locked on the nearest target at its launch, any direction, the next nearest when it dies.</summary>
        LockNearest = 1,
        /// <summary>Locked on the target lowest on HP.</summary>
        LockWeakest = 2,
        /// <summary>Locked on a target with the caster's marks (else the nearest).</summary>
        LockMarked = 3,
    }

    /// <summary>Marks of the hits of a stage (ForgeStage.Mark): put, or burst for more damage.</summary>
    public enum ForgeMarkEnum
    {
        None = 0,
        Apply = 1,
        Detonate = 2,
    }
}
