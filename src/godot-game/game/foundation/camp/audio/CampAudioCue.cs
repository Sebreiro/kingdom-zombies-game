namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>One camp cue: its stable key, its AU category and its catalog route.</summary>
internal sealed record CampAudioCue
{
    internal CampAudioCue(string key, string category, string routeId)
    {
        Key = key;
        Category = category;
        RouteId = routeId;
    }

    internal string Key { get; }
    internal string Category { get; }
    internal string RouteId { get; }
}
