namespace KingdomZombies.Core.Combat;

internal sealed record AttackDefinition
{
    internal AttackDefinition(decimal damage, decimal interval, decimal? reach, decimal stamina, decimal force)
    {
        Damage = damage;
        Interval = interval;
        Reach = reach;
        Stamina = stamina;
        Force = force;
    }

    internal decimal Damage { get; }
    internal decimal Interval { get; }
    internal decimal? Reach { get; }
    internal decimal Stamina { get; }

    /// <summary>
    /// Gets the force of a blow. What it has above the weight of the body that it hits pushes that body, delays it and
    /// can throw it down. The bow has none, because an arrow moves nobody.
    /// </summary>
    internal decimal Force { get; }
}
