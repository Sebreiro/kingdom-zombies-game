namespace KingdomZombies.Foundation.Campaign;

/// <summary>Holds one authored light key: the colour of the sky and the tint of the world at a place in the cycle.
/// </summary>
internal sealed record SkyKey
{
    /// <summary>Gets the place in the cycle, from 0 at dawn to 1 at the next dawn.</summary>
    internal required double Time { get; init; }

    internal required (double r, double g, double b) Sky { get; init; }

    internal required (double r, double g, double b) Tint { get; init; }
}
