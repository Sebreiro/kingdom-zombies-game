namespace KingdomZombies.Core.World;

internal sealed record LocomotionLoadCurve
{
    internal LocomotionLoadCurve(decimal soft, decimal severe, decimal minimumSpeed, decimal maximumCost)
    {
        Soft = soft;
        Severe = severe;
        MinimumSpeed = minimumSpeed;
        MaximumCost = maximumCost;
    }

    internal decimal Soft { get; }
    internal decimal Severe { get; }
    internal decimal MinimumSpeed { get; }
    internal decimal MaximumCost { get; }
}
