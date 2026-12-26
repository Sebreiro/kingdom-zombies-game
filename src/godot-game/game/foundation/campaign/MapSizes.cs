namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// The sizes of the fixed markers in pixels. Both maps have the same horizontal scale, so the large one has higher
/// markers, but not much wider ones: a tower stands only 7.6 px behind its wall.
/// </summary>
internal sealed record MapSizes
{
    /// <summary>Gets the sizes on the strip.</summary>
    internal static MapSizes Strip { get; } = new()
    {
        Picture = 1,
        WallWidth = 4,
        WallHeight = 12,
        TowerWidth = 6,
        TowerHeight = 8,
    };

    /// <summary>Gets the sizes in the band of the large map.</summary>
    internal static MapSizes Band { get; } = new()
    {
        Picture = 2,
        WallWidth = 4,
        WallHeight = 24,
        TowerWidth = 8,
        TowerHeight = 16,
    };

    /// <summary>Gets the screen pixels of one authored pixel of the camp and the portals.</summary>
    internal int Picture { get; private init; }

    internal int WallWidth { get; private init; }
    internal int WallHeight { get; private init; }
    internal int TowerWidth { get; private init; }
    internal int TowerHeight { get; private init; }
}
