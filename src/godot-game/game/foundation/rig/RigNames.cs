namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The names the generated rig scenes and the game share: animation tree inputs, clips, clip lengths and bow stages.
/// The rig generator (tools/character-rig) writes the same names into every rig scene.
/// </summary>
internal static class RigNames
{
    internal const string Idle = "idle";
    internal const string Move = "move";
    internal const string Air = "air";
    internal const string Back = "back";
    internal const string Land = "land";
    internal const string Skid = "skid";
    internal const string Turn = "turn";
    internal const string Fidget = "fidget";
    internal const string Gather = "gather";
    internal const string Forage = "forage";
    internal const string Carry = "carry";
    internal const string Hammer = "hammer";
    internal const string Chop = "chop";
    internal const string Axe = "axe";
    internal const string Eat = "eat";
    internal const string Reach = "reach";
    internal const string Spit = "spit";
    internal const string BowFront = "bow_front";
    internal const string BowBack = "bow_back";
    internal const string BowInactive = "inactive";
    internal const string BowPrepare = "prepare";
    internal const string BowAim = "aim";
    internal const string BowRecovery = "recovery";
    internal const string Blink = "blink";
    internal const string Strain = "strain";
    internal const string Pain = "pain";
    internal const string Punch = "punch";
    internal const string Thrust = "thrust";
    internal const string Swing = "swing";
    internal const string Kick = "kick";
    internal const double IdleSeconds = 6;
    internal const double FidgetSeconds = 3.2;
    internal const double JumpSeconds = 0.8;
    internal const double LandSeconds = 0.3;
    internal const double SkidSeconds = 0.3;
    internal const double CarrySeconds = 0.8;
    internal const double GatherSeconds = 2;
    internal const double ForageSeconds = 3;

    /// <summary>
    /// How long before the drawn hand touches the ground its beat comes: the sound <c>forage.dig</c> has its hit this
    /// long after its start.
    /// </summary>
    internal const double DigLeadSeconds = 0.05;

    internal const double HeavySeconds = 1.2;
    internal const double KickSeconds = 0.7;
    internal const double StaggerSeconds = 0.75;
    internal const double FallSeconds = 0.8;
    internal const double RiseSeconds = 0.6;
    internal const double OpenSeconds = 0.55;
    internal const double SearchSeconds = 2;
    internal const double CloseSeconds = 0.4;
    internal const double AimLimitDegrees = 90;
    internal const double RigPixelsPerUnit = 128;

    /// <summary>
    /// The size of a pixel of the rig in the world, for the rigs and for everything they hold and drop.
    /// </summary>
    internal const float WorldScale = 0.125f;

    /// <summary>How far a lying thing sinks into the line of the ground, in pixels of the rig.</summary>
    internal const double Sink = 2;

    /// <summary>
    /// The height above the feet where an arrow leaves, in world subunits: 1.6 u, the shoulder of the standard body.
    /// The game core owns this rule (the release height of a character shot). The game may not read core internals,
    /// so this copy exists for the bow pose and a test fails when the two values differ.
    /// </summary>
    internal const double ReleaseHeightSubunits = 1600;
}
