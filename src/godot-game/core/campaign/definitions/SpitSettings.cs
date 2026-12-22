namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>The DT-05 spit attack with its projectile: milliseconds, subunits, and units per second.</summary>
internal sealed record SpitSettings
{
    internal SpitSettings(decimal damage, decimal interval, long reach, decimal stamina, decimal speed,
            decimal lifetime)
    {
        Damage = damage;
        Interval = interval;
        Reach = reach;
        Stamina = stamina;
        Speed = speed;
        Lifetime = lifetime;
    }

    internal decimal Damage { get; }
    internal decimal Interval { get; }
    internal long Reach { get; }
    internal decimal Stamina { get; }
    internal decimal Speed { get; }
    internal decimal Lifetime { get; }
}
