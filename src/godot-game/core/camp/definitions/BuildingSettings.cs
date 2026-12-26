using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// The validated content of buildings.json: the sites and levels of the barracks, the sawmill and the workshop,
/// and the rules of sawing, crafting, the alarm and foraging. Positions and distances are subunits; durations and
/// work quantities are milliseconds.
/// </summary>
internal sealed record BuildingSettings
{
    internal BuildingSettings(ImmutableArray<StructureSite> sites,
            ImmutableDictionary<string, StructureKind> siteKinds, ImmutableArray<StructureTier> tiers,
            ImmutableDictionary<string, BuildingCapacity> capacities, decimal sawMillisecondsPerWood,
            int sawCarryPerTrip, int queueLimit, int workshopWoodPerTrip, ImmutableArray<WorkshopRecipe> recipes,
            AlarmSettings alarm, ForageSettings foraging, BuildingPresentation presentation)
    {
        Sites = sites;
        SiteKinds = siteKinds;
        Tiers = tiers;
        Capacities = capacities;
        SawMillisecondsPerWood = sawMillisecondsPerWood;
        SawCarryPerTrip = sawCarryPerTrip;
        QueueLimit = queueLimit;
        WorkshopWoodPerTrip = workshopWoodPerTrip;
        Recipes = recipes;
        Alarm = alarm;
        Foraging = foraging;
        Presentation = presentation;
    }

    internal ImmutableArray<StructureSite> Sites { get; }
    internal ImmutableDictionary<string, StructureKind> SiteKinds { get; }
    internal ImmutableArray<StructureTier> Tiers { get; }
    internal ImmutableDictionary<string, BuildingCapacity> Capacities { get; }
    internal decimal SawMillisecondsPerWood { get; }
    internal int SawCarryPerTrip { get; }
    internal int QueueLimit { get; }
    internal int WorkshopWoodPerTrip { get; }
    internal ImmutableArray<WorkshopRecipe> Recipes { get; }
    internal AlarmSettings Alarm { get; }
    internal ForageSettings Foraging { get; }
    internal BuildingPresentation Presentation { get; }
}
