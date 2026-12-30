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

    /// <summary>Gets whether the action clip exists only for the whole body.</summary>
    internal bool Whole { get; init; }

    internal double ActSeek { get; init; }
    internal double UpperMix { get; init; }
    internal double FullMix { get; init; }
    internal double BowDraw { get; init; }
    internal double Lean { get; init; }
    internal double Tired { get; init; }
    internal double Flinch { get; init; }

    /// <summary>
    /// Gets which switch from one action to another the frame belongs to. A new number tells the rig to keep the pose
    /// that it shows, because the clips themselves change at once.
    /// </summary>
    internal int Switch { get; init; }

    /// <summary>Gets how much of the kept pose still shows, 1 right at the switch and then falling to 0.</summary>
    internal double Kept { get; init; }

    /// <summary>Gets the share of the limping walk in the gait.</summary>
    internal double Limp { get; init; }

    /// <summary>Gets how far the left hand presses on a wound.</summary>
    internal double PressLeft { get; init; }

    /// <summary>Gets how far the right hand presses on a wound.</summary>
    internal double PressRight { get; init; }

    /// <summary>Gets how far wounds bend the body.</summary>
    internal double Hurt { get; init; }

    /// <summary>Gets how far a dead body rears up for its blow.</summary>
    internal double WindUp { get; init; }

    /// <summary>Gets how far a punch throws the head back.</summary>
    internal double HitHead { get; init; }

    /// <summary>Gets how far a thrust or a kick folds the body.</summary>
    internal double HitFold { get; init; }

    /// <summary>Gets how far a swing turns the shoulders away.</summary>
    internal double HitTurn { get; init; }

    /// <summary>Gets how far a blow in the back drives the chest forward.</summary>
    internal double HitBack { get; init; }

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

    /// <summary>
    /// Gets how fast the body turns over while the ground has it, in radians in a second and above zero toward its
    /// face; none while it stands. A body that dies in this moment goes on with it.
    /// </summary>
    internal double? Roll { get; init; }

    /// <summary>Gets whether this is a body: the physics moves it, and no clip shows any more.</summary>
    internal bool Dead { get; init; }

    internal double Delta { get; init; }

    /// <summary>Gets the audible moments since the last frame.</summary>
    internal ImmutableArray<RigBeat> Beats { get; init; } = [];
}
