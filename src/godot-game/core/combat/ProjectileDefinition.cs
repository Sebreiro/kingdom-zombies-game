namespace KingdomZombies.Core.Combat;

/// <summary>The flight rules of an arrow.</summary>
internal sealed record ProjectileDefinition
{
    internal ProjectileDefinition(decimal speed, decimal lifetime, decimal gravity)
    {
        Speed = speed;
        Lifetime = lifetime;
        Gravity = gravity;
    }

    /// <summary>Gets the launch speed at full draw in units per second: the same as subunits per millisecond.</summary>
    internal decimal Speed { get; }

    /// <summary>Gets the longest flight in milliseconds.</summary>
    internal decimal Lifetime { get; }

    /// <summary>Gets the downward acceleration in subunits per square millisecond.</summary>
    internal decimal Gravity { get; }
}
