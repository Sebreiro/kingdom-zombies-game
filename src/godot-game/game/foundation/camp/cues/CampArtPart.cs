namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>
/// One chosen produced part: pack, key, art-local ground anchor, the scaffold overlay and whether it is drawn
/// mirrored.
/// </summary>
internal sealed record CampArtPart
{
    internal CampArtPart(string pack, string key, int anchorX, int anchorY, bool scaffold)
    {
        Pack = pack;
        Key = key;
        AnchorX = anchorX;
        AnchorY = anchorY;
        Scaffold = scaffold;
    }

    internal string Pack { get; }
    internal string Key { get; }
    internal int AnchorX { get; }
    internal int AnchorY { get; }
    internal bool Scaffold { get; }

    /// <summary>
    /// Gets whether the part is drawn mirrored about its ground anchor. The wall and tower art is authored for the
    /// right side of the camp, looking away from it, so a left wall or tower is its mirror image.
    /// </summary>
    internal bool Mirrored { get; init; }
}
