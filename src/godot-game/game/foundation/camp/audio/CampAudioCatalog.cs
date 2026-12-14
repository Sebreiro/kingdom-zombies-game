using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp.Audio;

/// <summary>The parsed table routes keyed by route ID, and the default mix.</summary>
internal sealed record CampAudioCatalog
{
    internal CampAudioCatalog(ImmutableDictionary<string, CampAudioRoute> routes, CampAudioMix mix)
    {
        Routes = routes;
        Mix = mix;
    }

    internal ImmutableDictionary<string, CampAudioRoute> Routes { get; }
    internal CampAudioMix Mix { get; }
}
