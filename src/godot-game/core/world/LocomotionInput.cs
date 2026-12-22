namespace KingdomZombies.Core.World;

internal sealed record LocomotionInput
{
    internal LocomotionInput(bool left = false, bool right = false, bool sprint = false, bool jump = false,
            int look = 0)
    {
        Direction = (right ? 1 : 0) - (left ? 1 : 0);
        Sprint = sprint;
        Jump = jump;
        Look = look;
    }

    internal int Direction { get; }
    internal bool Sprint { get; }
    internal bool Jump { get; }
    internal int Look { get; }
}
