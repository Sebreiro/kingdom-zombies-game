namespace KingdomZombies.Foundation.Rig;

/// <summary>The moments of a motion that make a sound of their own.</summary>
internal enum RigBeatKind
{
    StepWalk,
    StepRun,
    StepBack,
    Takeoff,
    Land,
    Turn,
    Skid,

    /// <summary>The hand of a forager goes into the ground a moment later.</summary>
    Dig,
}
