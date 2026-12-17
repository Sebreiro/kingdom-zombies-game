namespace KingdomZombies.Core.World;

internal sealed record LocomotionBurden
{
    internal LocomotionBurden(decimal weight, LocomotionLoadLevel level, decimal speed, decimal actionCost)
    {
        Weight = weight;
        Level = level;
        Speed = speed;
        ActionCost = actionCost;
    }

    internal static LocomotionBurden Unloaded { get; } = new(weight: 0, level: LocomotionLoadLevel.Normal, speed: 1,
            actionCost: 1);
    internal decimal Weight { get; }
    internal LocomotionLoadLevel Level { get; }
    internal decimal Speed { get; }
    internal decimal ActionCost { get; }
}
