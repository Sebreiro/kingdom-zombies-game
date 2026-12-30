using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The numbers of one rig that its motion needs. The rig scene carries them as metadata: the gaits, the moments a blow
/// lands as a fraction of its clip, the moments the pack changes between the back and the front and the moments a
/// hand goes into the ground, in seconds. The offset from 0 to 1 is the actor's own, so that two actors do not breathe
/// in step.
/// </summary>
internal sealed record RigFacts
{
    internal required RigCycle Walk { get; init; }
    internal required RigCycle Jog { get; init; }
    internal required RigCycle Run { get; init; }
    internal required RigCycle Back { get; init; }
    internal required double Punch { get; init; }
    internal required double Thrust { get; init; }
    internal required double Swing { get; init; }

    /// <summary>Gets the moment a punch clip draws the arm back farthest, as a fraction of the clip.</summary>
    internal required double DrawnPunch { get; init; }

    /// <summary>Gets the same moment of a thrust.</summary>
    internal required double DrawnThrust { get; init; }

    /// <summary>Gets the same moment of a swing.</summary>
    internal required double DrawnSwing { get; init; }

    /// <summary>
    /// Gets the second from which and the one until which the wind-up of a heavy blow is held in its clip.
    /// </summary>
    internal required (double from, double until) Held { get; init; }

    /// <summary>Gets the second in which a heavy blow lands.</summary>
    internal required double Heavy { get; init; }

    /// <summary>Gets the second of the kick in which the knee is highest.</summary>
    internal required double Chamber { get; init; }

    /// <summary>Gets the second in which the kick lands.</summary>
    internal required double Kick { get; init; }

    /// <summary>Gets the moment the left hand lands its blow in a strike with both hands.</summary>
    internal required double Second { get; init; }

    /// <summary>Gets the second of the opening clip from which the pack hangs in front.</summary>
    internal required double PackFront { get; init; }

    /// <summary>Gets the second of the closing clip from which the pack hangs on the back again.</summary>
    internal required double PackBack { get; init; }

    /// <summary>Gets the seconds of the foraging clip in which the near hand is lowest, in the ground.</summary>
    internal required ImmutableArray<double> Digs { get; init; }

    internal required double Offset { get; init; }

    /// <summary>Gets the part of a strike clip in which a blow of this style lands.</summary>
    internal double Contact(string style)
    {
        return style switch
        {
            RigNames.Thrust => Thrust,
            RigNames.Swing => Swing,
            _ => Punch,
        };
    }

    /// <summary>Gets the part of a strike clip in which the arm of this style is drawn back farthest.</summary>
    internal double Drawn(string style)
    {
        return style switch
        {
            RigNames.Thrust => DrawnThrust,
            RigNames.Swing => DrawnSwing,
            _ => DrawnPunch,
        };
    }
}
