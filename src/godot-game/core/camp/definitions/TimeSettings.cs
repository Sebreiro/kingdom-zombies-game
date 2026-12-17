using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>The DT-02 day and night lengths and the dawn events in authored order.</summary>
internal sealed record TimeSettings
{
    internal TimeSettings(decimal daylightMilliseconds, decimal nightMilliseconds,
            ImmutableArray<string> dawnEvents)
    {
        DaylightMilliseconds = daylightMilliseconds;
        NightMilliseconds = nightMilliseconds;
        DawnEvents = dawnEvents;
    }

    internal decimal DaylightMilliseconds { get; }
    internal decimal NightMilliseconds { get; }
    internal ImmutableArray<string> DawnEvents { get; }
}
