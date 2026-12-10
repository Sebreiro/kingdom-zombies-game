namespace KingdomZombies.Core.World;

internal readonly record struct LocomotionMotion
{
    internal LocomotionMotion(decimal from, decimal to, decimal x, decimal velocity, long? jump)
    {
        From = from;
        To = to;
        X = x;
        Velocity = velocity;
        Jump = jump;
    }

    internal decimal From { get; }
    internal decimal To { get; }
    internal decimal X { get; }
    internal decimal Velocity { get; }
    internal long? Jump { get; }
}
