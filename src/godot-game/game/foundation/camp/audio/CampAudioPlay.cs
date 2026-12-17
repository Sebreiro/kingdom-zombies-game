namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>One play the ledger allows for a committed event.</summary>
internal sealed record CampAudioPlay
{
    internal CampAudioPlay(long eventId, string kind, long at, string cueKey, string routeId, string sampleId,
            int priority)
    {
        EventId = eventId;
        Kind = kind;
        At = at;
        CueKey = cueKey;
        RouteId = routeId;
        SampleId = sampleId;
        Priority = priority;
    }

    internal long EventId { get; }
    internal string Kind { get; }
    internal long At { get; }
    internal string CueKey { get; }
    internal string RouteId { get; }
    internal string SampleId { get; }
    internal int Priority { get; }
}
