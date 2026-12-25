namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>One authored clearing tree: its trunk and leaves nodes and the side to which it falls.</summary>
internal sealed record CampArtTree
{
    internal CampArtTree(string trunk, string leaves, bool fallsLeft)
    {
        Trunk = trunk;
        Leaves = leaves;
        FallsLeft = fallsLeft;
    }

    internal string Trunk { get; }
    internal string Leaves { get; }
    internal bool FallsLeft { get; }
}
