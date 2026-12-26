namespace KingdomZombies.Core.Combat;

internal sealed record ProjectileImpact
{
    internal ProjectileImpact(ProjectileContact contact, decimal damage, DamageHit? hit = null)
            : this(arrowId: contact.Arrow.Id, targetId: contact.TargetId, kind: contact.Kind, at: contact.At,
                    damage: damage, hit: hit, sourceId: contact.Arrow.SourceId,
                    sourceKind: contact.Arrow.SourceKind, type: contact.Arrow.Type)
    {
    }

    internal ProjectileImpact(long arrowId, string targetId, ProjectileKind kind, decimal at, decimal damage,
            DamageHit? hit, string sourceId, DamageSourceKind sourceKind, ProjectileType type = ProjectileType.Arrow)
    {
        Type = type;
        SourceId = sourceId;
        SourceKind = sourceKind;
        ArrowId = arrowId;
        TargetId = targetId;
        Kind = kind;
        At = at;
        Damage = damage;
        Hit = hit;
    }

    internal long ArrowId { get; }

    /// <summary>
    /// Gets the source of the spent arrow (a survivor ID or a guard slot ID); the arrow leaves combat before the
    /// camp tick, so the impact itself names its source.
    /// </summary>
    internal string SourceId { get; }

    /// <summary>Gets whether <see cref="SourceId"/> names a survivor or a structural guard slot.</summary>
    internal DamageSourceKind SourceKind { get; }

    /// <summary>Gets what ended here.</summary>
    internal ProjectileType Type { get; }

    internal string TargetId { get; }
    internal ProjectileKind Kind { get; }
    internal decimal At { get; }
    internal decimal Damage { get; }
    internal DamageHit? Hit { get; }
}
