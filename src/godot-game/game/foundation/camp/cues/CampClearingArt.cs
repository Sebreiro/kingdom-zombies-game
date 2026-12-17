using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>A clearing row's state, trees, stump and mark flags and its state rotation.</summary>
internal sealed record CampClearingArt
{
    internal CampClearingArt(string state, ImmutableArray<CampArtTree> trees, bool stump, bool mark, double rotation,
            double seconds)
    {
        State = state;
        Trees = trees;
        Stump = stump;
        Mark = mark;
        Rotation = rotation;
        Seconds = seconds;
    }

    internal string State { get; }
    internal ImmutableArray<CampArtTree> Trees { get; }
    internal bool Stump { get; }
    internal bool Mark { get; }
    internal double Rotation { get; }
    internal double Seconds { get; }
}
