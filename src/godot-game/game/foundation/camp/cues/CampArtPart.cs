namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>One chosen produced part: pack, key, art-local ground anchor and the scaffold overlay.</summary>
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
}
