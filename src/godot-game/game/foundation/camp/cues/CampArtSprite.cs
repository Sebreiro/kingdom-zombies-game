namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>One common sprite with its registration offset from the ground contact, in art pixels.</summary>
internal sealed record CampArtSprite
{
    /// <summary>
    /// The layer of an animal, a carcass pile and the stump of a tree: in front of the stain of a bloater and the ruin
    /// of a portal, behind the plants and the characters.
    /// </summary>
    internal const int Layer = 1;

    internal CampArtSprite(string id, double offsetX, double offsetY, bool flip, string? clip)
    {
        Id = id;
        OffsetX = offsetX;
        OffsetY = offsetY;
        Flip = flip;
        Clip = clip;
    }

    internal string Id { get; }
    internal double OffsetX { get; }
    internal double OffsetY { get; }
    internal bool Flip { get; }
    internal string? Clip { get; }

    /// <summary>Gets the layer; only the ruin of a portal has another one.</summary>
    internal int Z { get; init; } = Layer;

    /// <summary>Gets the drawn species scale (<see cref="CampArtScale.Species"/>), 1 by default.</summary>
    internal double Factor { get; init; } = 1;
}
