namespace KingdomZombies.Foundation.Campaign;

/// <summary>Holds the look of the sky at one time: the one body that shows, its place and both colours.</summary>
internal sealed record SkyLook
{
    /// <summary>Gets <see cref="SkyCycle.Sun"/> or <see cref="SkyCycle.Moon"/>.</summary>
    internal required string Body { get; init; }

    /// <summary>Gets the screen X of the middle of the body.</summary>
    internal required double X { get; init; }

    /// <summary>Gets the screen Y of the middle of the body.</summary>
    internal required double Y { get; init; }

    /// <summary>Gets the colour behind everything.</summary>
    internal required (double r, double g, double b) Sky { get; init; }

    /// <summary>Gets the light on the world and the backdrop. White changes nothing.</summary>
    internal required (double r, double g, double b) Tint { get; init; }
}
