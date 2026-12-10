using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>A wildlife clip: its name, length and sprite keys by time.</summary>
internal sealed record CampWildlifeClip
{
    internal CampWildlifeClip(string name, double seconds, ImmutableArray<(double Time, string Sprite)> frames)
    {
        Name = name;
        Seconds = seconds;
        Frames = frames;
    }

    internal string Name { get; }
    internal double Seconds { get; }
    internal ImmutableArray<(double Time, string Sprite)> Frames { get; }
}
