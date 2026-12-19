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
    internal const double AimLimitDegrees = 75;
    internal const double RigPixelsPerUnit = 128;
}
