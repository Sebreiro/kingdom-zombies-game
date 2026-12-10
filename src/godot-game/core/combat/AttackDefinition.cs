namespace KingdomZombies.Core.Combat;

internal sealed record AttackDefinition
{
    internal AttackDefinition(decimal damage, decimal interval, decimal? reach, decimal stamina)
    {
        Damage = damage;
        Interval = interval;
        Reach = reach;
        Stamina = stamina;
    }

    internal decimal Damage { get; }
    internal decimal Interval { get; }
    internal decimal? Reach { get; }
    internal decimal Stamina { get; }
}
