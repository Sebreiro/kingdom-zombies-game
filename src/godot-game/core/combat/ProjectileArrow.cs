namespace KingdomZombies.Core.Combat;

internal sealed record ProjectileArrow
{
    internal ProjectileArrow(long id, string sourceId, bool hostile, decimal damage, decimal launchedAt,
            decimal expiresAt, (decimal x, decimal y) position, (decimal x, decimal y) velocity, CombatAim aim,
            DamageSourceKind sourceKind = DamageSourceKind.Survivor)
    {
        Id = id;
        SourceId = sourceId;
        SourceKind = sourceKind;
        Hostile = hostile;
        Damage = damage;
        LaunchedAt = launchedAt;
        ExpiresAt = expiresAt;
        Position = position;
        Velocity = velocity;
        Aim = aim;
    }

    internal long Id { get; }

    /// <summary>Gets a survivor ID, or a guard slot ID when <see cref="SourceKind"/> is Structure.</summary>
    internal string SourceId { get; }

    /// <summary>Gets whether a survivor or an intrinsic structural guard slot released the arrow.</summary>
    internal DamageSourceKind SourceKind { get; }

    internal bool Hostile { get; }
    internal decimal Damage { get; }
    internal decimal LaunchedAt { get; }
    internal decimal ExpiresAt { get; }
    internal (decimal x, decimal y) Position { get; }
    internal (decimal x, decimal y) Velocity { get; }
    internal CombatAim Aim { get; }

    internal (decimal x, decimal y) At(decimal now)
    {
        decimal elapsed = now - LaunchedAt;
        return (Position.x + elapsed * Velocity.x, Position.y + elapsed * Velocity.y);
    }
}
