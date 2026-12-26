using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// The DT-02 day and night lengths, the evening lead (the last part of the daylight, in which the evening
/// starts) and the dawn events in authored order.
/// </summary>
internal sealed record TimeSettings
{
    internal TimeSettings(decimal daylightMilliseconds, decimal nightMilliseconds,
            decimal eveningLeadMilliseconds, ImmutableArray<string> dawnEvents)
    {
        DaylightMilliseconds = daylightMilliseconds;
        NightMilliseconds = nightMilliseconds;
        EveningLeadMilliseconds = eveningLeadMilliseconds;
        DawnEvents = dawnEvents;
    }

    internal decimal DaylightMilliseconds { get; }
    internal decimal NightMilliseconds { get; }
    internal decimal EveningLeadMilliseconds { get; }
    internal ImmutableArray<string> DawnEvents { get; }
}
