namespace KingdomZombies.Foundation.Campaign;

/// <summary>Holds how one repeated row of the backdrop follows the camera.</summary>
internal sealed record SkyLayer
{
    /// <summary>Gets the ID of the layer in <c>content/world/map.json</c>.</summary>
    internal required string Id { get; init; }

    /// <summary>Gets the authored share of the camera way that the layer moves.</summary>
    internal required double Factor { get; init; }

    /// <summary>Gets the width in screen pixels after which the row repeats.</summary>
    internal required double Period { get; init; }

    /// <summary>Gets the screen pixels of one authored pixel. It is less than in the world, so the layer looks far.
    /// </summary>
    internal required double Scale { get; init; }
}
