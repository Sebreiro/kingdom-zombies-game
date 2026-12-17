namespace KingdomZombies.Core.Combat;

internal sealed record ProjectileDefinition
{
    internal ProjectileDefinition(decimal speed, decimal lifetime)
    {
        Speed = speed;
        Lifetime = lifetime;
    }

    internal decimal Speed { get; }
    internal decimal Lifetime { get; }
}
