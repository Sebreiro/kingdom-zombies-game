namespace KingdomZombies.Core.Combat;

internal sealed record DamageHit
{
    internal DamageHit(string sourceId, string targetId, decimal raw, decimal damage, decimal healthBefore,
            decimal healthAfter, decimal at, DamageSourceKind sourceKind = DamageSourceKind.Survivor)
    {
        SourceKind = sourceKind;
        SourceId = sourceId;
        TargetId = targetId;
        Raw = raw;
        Damage = damage;
        HealthBefore = healthBefore;
        HealthAfter = healthAfter;
        At = at;
    }

    /// <summary>Gets whether <see cref="SourceId"/> names a survivor or a structural guard slot.</summary>
    internal DamageSourceKind SourceKind { get; }

    internal string SourceId { get; }
    internal string TargetId { get; }
    internal decimal Raw { get; }
    internal decimal Damage { get; }
    internal decimal HealthBefore { get; }
    internal decimal HealthAfter { get; }
    internal decimal At { get; }
    internal bool Lethal => HealthBefore > 0 && HealthAfter == 0;
}
