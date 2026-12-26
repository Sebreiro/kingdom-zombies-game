namespace KingdomZombies.Core.Combat;

/// <summary>
/// One hit on a portal that the campaign has not settled yet. The time is exact run time in milliseconds. No published
/// root and no snapshot holds one.
/// </summary>
internal sealed record PortalHit
{
    internal PortalHit(string portalId, string sourceId, DamageSourceKind sourceKind, decimal damage, decimal at)
    {
        PortalId = portalId;
        SourceId = sourceId;
        SourceKind = sourceKind;
        Damage = damage;
        At = at;
    }

    internal string PortalId { get; }
    internal string SourceId { get; }
    internal DamageSourceKind SourceKind { get; }
    internal decimal Damage { get; }
    internal decimal At { get; }
}
