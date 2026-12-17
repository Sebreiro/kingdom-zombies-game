namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>One authored map node: environment part, map-pixel position, z and rotation.</summary>
internal sealed record CampMapNode
{
    internal CampMapNode(string part, int x, int y, int z, double rotation)
    {
        Part = part;
        X = x;
        Y = y;
        Z = z;
        Rotation = rotation;
    }

    internal string Part { get; }
    internal int X { get; }
    internal int Y { get; }
    internal int Z { get; }
    internal double Rotation { get; }
}
