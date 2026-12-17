namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>One authored clearing tree: its trunk and leaves nodes and its offset from the centre.</summary>
internal sealed record CampArtTree
{
    internal CampArtTree(string trunk, string leaves, double offset)
    {
        Trunk = trunk;
        Leaves = leaves;
        Offset = offset;
    }

    internal string Trunk { get; }
    internal string Leaves { get; }
    internal double Offset { get; }
}
