using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// What one rigged actor shows at one moment of the game clock: the animation tree parameters and the layers that
/// follow the motion. The motion computes it without the engine; the rig actor applies it.
/// </summary>
internal sealed record RigFrame
{
    /// <summary>Gets the side the body is drawn to, 1 for right; it changes in the middle of a turn.</summary>
    internal int Facing { get; init; } = 1;

    /// <summary>Gets the width of the body from 0 to 1; it is narrow for a moment in the middle of a turn.</summary>
    internal double Width { get; init; } = 1;

    /// <summary>Gets the head's side relative to the body: 1 with it, -1 while the head already looks back.</summary>
    internal double Head { get; init; } = 1;

    internal string Loco { get; init; } = RigNames.Idle;

    /// <summary>Gets the position in the clip of the current locomotion state, in seconds.</summary>
    internal double LocoSeek { get; init; }

    internal double IdleBlend { get; init; }
    internal double GaitBlend { get; init; }
    internal string? Fidget { get; init; }

    /// <summary>Gets the action clip; the upper-body and the whole-body input take the same one.</summary>
    internal string? Act { get; init; }

    internal double ActSeek { get; init; }
    internal double UpperMix { get; init; }
    internal double FullMix { get; init; }
    internal double BowDraw { get; init; }

    /// <summary>Gets how far the shield of the left hand is up, from 0 to 1.</summary>
    internal double GuardLeft { get; init; }

    /// <summary>Gets how far the shield of the right hand is up, from 0 to 1.</summary>
    internal double GuardRight { get; init; }

    internal double Lean { get; init; }
    internal double Tired { get; init; }
    internal double Flinch { get; init; }
    internal string BowStage { get; init; } = RigNames.BowInactive;
    internal string? Tool { get; init; }
    internal string? Expression { get; init; }

    /// <summary>Gets the food the near hand holds instead of its item.</summary>
    internal string? Food { get; init; }

    internal bool LeftArrow { get; init; }
    internal bool RightArrow { get; init; }

    /// <summary>Gets whether the item of the left hand is put away for the moment.</summary>
    internal bool HideLeft { get; init; }

    /// <summary>Gets whether the item of the right hand is put away for the moment.</summary>
    internal bool HideRight { get; init; }

    internal bool PackFront { get; init; }

    /// <summary>Gets whether this is a body: the physics moves it, and no clip shows any more.</summary>
    internal bool Dead { get; init; }

    internal double Delta { get; init; }

    /// <summary>Gets the audible moments since the last frame.</summary>
    internal ImmutableArray<RigBeat> Beats { get; init; } = [];
}
