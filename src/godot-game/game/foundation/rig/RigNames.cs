namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The names the generated rig scenes and the game share: animation tree inputs, clip lengths and bow stages. The
/// rig generator (tools/character-rig) writes the same names into every rig scene.
/// </summary>
internal static class RigNames
{
    internal const string Idle = "idle";
    internal const string Move = "move";
    internal const string Air = "air";
    internal const string Death = "death";
    internal const string Gather = "gather";
    internal const string Carry = "carry";
    internal const string Hammer = "hammer";
    internal const string Chop = "chop";
    internal const string Axe = "axe";
    internal const string BowFront = "bow_front";
    internal const string BowBack = "bow_back";
    internal const string BowInactive = "inactive";
    internal const string BowPrepare = "prepare";
    internal const string BowAim = "aim";
    internal const string BowRecovery = "recovery";
    internal const double IdleSeconds = 3;
    internal const double JumpSeconds = 0.8;
    internal const double CarrySeconds = 0.8;
    internal const double AimLimitDegrees = 90;
    internal const double RigPixelsPerUnit = 128;

    /// <summary>
    /// The height above the feet where an arrow leaves, in world subunits: 1.6 u, the shoulder of the standard body.
    /// The game core owns this rule (the release height of a character shot). The game may not read core internals,
    /// so this copy exists for the bow pose and a test fails when the two values differ.
    /// </summary>
    internal const double ReleaseHeightSubunits = 1600;
}
