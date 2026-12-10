namespace KingdomZombies.Core.Combat;

internal sealed record ArmorDefinition
{
    internal ArmorDefinition(decimal reduction, decimal wear)
    {
        Reduction = reduction;
        Wear = wear;
    }

    internal decimal Reduction { get; }
    internal decimal Wear { get; }
}
