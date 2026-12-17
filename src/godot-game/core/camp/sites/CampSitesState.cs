using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Sites;

internal sealed record CampSitesState
{
    internal CampSitesState(ImmutableArray<CampStructure> structures)
    {
        Structures = structures;
    }

    internal ImmutableArray<CampStructure> Structures { get; }
}
