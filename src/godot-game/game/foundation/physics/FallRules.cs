namespace KingdomZombies.Foundation.Physics;

/// <summary>
/// How a thing behaves when it meets the ground and how fast it comes to rest. The bounce is the share of the speed
/// that it keeps, the grip is the friction, the drag is the share of its speed that it loses in a second, and still is
/// how far it may turn in radians while it counts as lying still.
/// </summary>
internal sealed record FallRules
{
    /// <summary>Gets the rules of a body: heavy and soft, so it hardly bounces and does not slide far.</summary>
    internal static FallRules Flesh { get; } = new() { Bounce = 0.05, Grip = 0.75, Drag = 0.6, Still = 0.05 };

    /// <summary>Gets the rules of a thing: it bounces a little, slides on and ends flat.</summary>
    internal static FallRules Thing { get; } = new() { Bounce = 0.28, Grip = 0.55, Drag = 0.2, Still = 0.01 };

    internal required double Bounce { get; init; }
    internal required double Grip { get; init; }
    internal required double Drag { get; init; }
    internal required double Still { get; init; }
}
