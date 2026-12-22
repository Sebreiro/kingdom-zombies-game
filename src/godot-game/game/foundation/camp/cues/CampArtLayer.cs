namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// One drawn layer of a camp object: its pack and key, its top-left offset from the object's ground anchor, its
/// scale (world pixels per art pixel) and its drawn size, all in world pixels.
/// </summary>
internal sealed record CampArtLayer
{
    internal CampArtLayer(string pack, string key, double x, double y, double scale, double width, double height)
    {
        Pack = pack;
        Key = key;
        X = x;
        Y = y;
        Scale = scale;
        Width = width;
        Height = height;
    }

    internal string Pack { get; }
    internal string Key { get; }
    internal double X { get; }
    internal double Y { get; }
    internal double Scale { get; }
    internal double Width { get; }
    internal double Height { get; }

    /// <summary>Gets the layer's rotation in radians about its top-left.</summary>
    internal double Rotation { get; init; }

    /// <summary>Gets the layer's draw order inside its group.</summary>
    internal int Z { get; init; }
}
