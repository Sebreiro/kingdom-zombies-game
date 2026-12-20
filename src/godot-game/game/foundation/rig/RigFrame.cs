namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// What one rigged actor shows at one moment of the game clock: the animation tree parameters and the props that
/// follow the motion. The motion computes it without the engine; the rig actor applies it.
/// </summary>
internal sealed class RigFrame
{
    internal int Facing { get; init; } = 1;
    internal string Loco { get; init; } = RigNames.Idle;
    internal double IdleSeek { get; init; }
    internal double GaitBlend { get; init; }
    internal double GaitSeek { get; init; }
    internal double JumpSeek { get; init; }
    internal string? Act { get; init; }
    internal double ActSeek { get; init; }
    internal double UpperMix { get; init; }
    internal double BowDraw { get; init; }
    internal string? Full { get; init; }
    internal double FullSeek { get; init; }
    internal double FullMix { get; init; }
    internal double Flinch { get; init; }
    internal string BowStage { get; init; } = RigNames.BowInactive;
    internal string? Tool { get; init; }
    internal bool LeftArrow { get; init; }
    internal bool RightArrow { get; init; }
    internal double Delta { get; init; }
}
