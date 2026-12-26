using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>One catalog route with the mix values the player uses.</summary>
internal sealed record CampAudioRoute
{
    internal CampAudioRoute(string id, string category, ImmutableArray<string> variants, string bus, double gain,
            int priority, long cooldownMilliseconds, int maximumOverlap, int maximumUnits)
    {
        Id = id;
        Category = category;
        Variants = variants;
        Bus = bus;
        Gain = gain;
        Priority = priority;
        CooldownMilliseconds = cooldownMilliseconds;
        MaximumOverlap = maximumOverlap;
        MaximumUnits = maximumUnits;
    }

    internal string Id { get; }
    internal string Category { get; }
    internal ImmutableArray<string> Variants { get; }
    internal string Bus { get; }
    internal double Gain { get; }
    internal int Priority { get; }
    internal long CooldownMilliseconds { get; }
    internal int MaximumOverlap { get; }

    /// <summary>Gets the distance in units from which the sound of a place is not heard any more.</summary>
    internal int MaximumUnits { get; }
}
