using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp.Cues;

/// <summary>A work-special action: its length, tool and samples.</summary>
internal sealed record CampWorkClip
{
    internal CampWorkClip(double seconds, string? tool,
            ImmutableArray<(string Pose, double Duration, double Angle)> samples)
    {
        Seconds = seconds;
        Tool = tool;
        Samples = samples;
    }

    internal double Seconds { get; }
    internal string? Tool { get; }
    internal ImmutableArray<(string Pose, double Duration, double Angle)> Samples { get; }
}
