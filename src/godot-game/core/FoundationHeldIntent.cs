namespace KingdomZombies.Core;

/// <summary>Holds accepted sequence, direction and look separately from elapsed state.</summary>
internal sealed class FoundationHeldIntent
{
    internal FoundationHeldIntent(long sequence, int direction, bool sprint = false, int look = 0)
    {
        Sequence = sequence;
        Direction = direction;
        Sprint = sprint;
        Look = look;
    }

    internal long Sequence { get; }
    internal int Direction { get; }
    internal bool Sprint { get; }

    /// <summary>Gets the side the survivor looks at: -1, 1, or 0 to look where it travels.</summary>
    internal int Look { get; }

    /// <summary>Gets the side the survivor faces under this intent, or 0 when the intent leaves it unchanged.</summary>
    internal int Facing => Look != 0 ? Look : Direction;

    /// <summary>Gets whether the survivor travels against the side it looks at.</summary>
    internal bool Backward => Direction != 0 && Facing != Direction;

    /// <summary>Gets whether the survivor asks to sprint; it can sprint only toward the side it faces.</summary>
    internal bool Sprinting => Sprint && Direction != 0 && !Backward;
}
