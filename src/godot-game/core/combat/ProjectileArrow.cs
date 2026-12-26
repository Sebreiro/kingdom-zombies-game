namespace KingdomZombies.Core.Combat;

/// <summary>
/// One arrow or spit in flight: who shot it, what it does and the parabola it follows until it expires.
/// </summary>
internal sealed record ProjectileArrow
{
    internal ProjectileArrow(long id, string sourceId, bool hostile, decimal damage, decimal launchedAt,
            decimal expiresAt, (decimal x, decimal y) position, (decimal x, decimal y) velocity, CombatAim aim,
            DamageSourceKind sourceKind = DamageSourceKind.Survivor, decimal gravity = 0,
            ProjectileType type = ProjectileType.Arrow)
    {
        Type = type;
        Id = id;
        SourceId = sourceId;
        SourceKind = sourceKind;
        Hostile = hostile;
        Damage = damage;
        LaunchedAt = launchedAt;
        ExpiresAt = expiresAt;
        Path = new Trajectory(start: launchedAt, position: position, velocity: velocity, acceleration: -gravity);
        Aim = aim;
    }

    internal long Id { get; }

    /// <summary>Gets a survivor ID, or a guard slot ID when <see cref="SourceKind"/> is Structure.</summary>
    internal string SourceId { get; }

    /// <summary>Gets whether a survivor or an intrinsic structural guard slot released the arrow.</summary>
    internal DamageSourceKind SourceKind { get; }

    /// <summary>Gets what flies. Only a zombie spits.</summary>
    internal ProjectileType Type { get; }

    internal bool Hostile { get; }
    internal decimal Damage { get; }
    internal decimal LaunchedAt { get; }
    internal decimal ExpiresAt { get; }

    /// <summary>Gets the flight from the release; an arrow without gravity flies straight.</summary>
    internal Trajectory Path { get; }

    /// <summary>Gets the release point.</summary>
    internal (decimal x, decimal y) Position => Path.Position;

    /// <summary>Gets the launch velocity.</summary>
    internal (decimal x, decimal y) Velocity => Path.Velocity;

    internal CombatAim Aim { get; }

    internal (decimal x, decimal y) At(decimal now)
    {
        return Path.At(now: now);
    }
}
