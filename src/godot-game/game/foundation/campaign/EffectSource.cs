namespace KingdomZombies.Foundation.Campaign;

/// <summary>One thing of the drawn state that can have an effect picture. Places are in subunits.</summary>
internal sealed record EffectSource
{
    internal EffectKind Kind { get; init; }

    /// <summary>Gets the ID of the projectile or of the body. A burst and a stain can have the same one.</summary>
    internal string Id { get; init; } = "";

    internal double X { get; init; }
    internal double Y { get; init; }

    /// <summary>Gets the velocity of a flying spit in subunits per millisecond.</summary>
    internal double VelocityX { get; init; }

    internal double VelocityY { get; init; }

    /// <summary>Gets the run time in milliseconds when it started. A flying spit has none and keeps 0.</summary>
    internal double At { get; init; }
}
