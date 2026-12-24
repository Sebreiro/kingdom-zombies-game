using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Camp.Works;

namespace KingdomZombies.Core.Camp;

internal sealed class CampData
{
    public required CampEventData[] Events { get; init; }
    public required long NextEventSequence { get; init; }
    public required CampClockData Clock { get; init; }
    public required CampTerritoryData Territory { get; init; }
    public required CampSitesData Sites { get; init; }
    public required CampPeopleData People { get; init; }
    public required CampResourcesData Resources { get; init; }
    public required CampGuardsData Guards { get; init; }
    public required CampWorksData Works { get; init; }
}
