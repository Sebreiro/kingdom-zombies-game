using System;
using System.Collections.Immutable;
using System.IO;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Sites;

/// <summary>
/// The lookups of the barracks, the sawmill and the workshop. Their sites and levels come from buildings.json, not
/// from the DT-09 map and the DT-10 tier table. A building is an ordinary structure record with a Defense row that is
/// no wall, so it blocks nobody and does not move the camp borders.
/// </summary>
internal static class CampBuildingSites
{
    /// <summary>
    /// Is true for the kinds a player orders on a site and rebuilds: a wall, a tower, a barracks, a sawmill and a
    /// workshop. This is the one place in the core that holds this list.
    /// </summary>
    internal static bool Buildable(SiteKind kind)
    {
        return kind is SiteKind.Wall or SiteKind.Tower or SiteKind.Barracks or SiteKind.Sawmill or SiteKind.Workshop;
    }

    /// <summary>
    /// Gets the last level of a kind: the highest level buildings.json has for a building kind, and the fixed
    /// <see cref="RunCampSites.HighestTier"/> for every kind with no level there (main, wall, tower, clearing).
    /// </summary>
    internal static int HighestTier(RunDefinitions definitions, SiteKind kind)
    {
        ArgumentNullException.ThrowIfNull(argument: definitions);
        if (RunCampSites.KindOf(kind: kind) is not { } structure)
        {
            return RunCampSites.HighestTier;
        }

        int highest = 0;
        foreach (StructureTier row in definitions.Camp.Buildings.Tiers)
        {
            if (row.Kind == structure && row.Tier > highest)
            {
                highest = row.Tier;
            }
        }

        return highest == 0 ? RunCampSites.HighestTier : highest;
    }

    /// <summary>Finds the level of a building kind in buildings.json, or null.</summary>
    internal static StructureTier? Tier(BuildingSettings buildings, StructureKind kind, int tier)
    {
        ArgumentNullException.ThrowIfNull(argument: buildings);
        foreach (StructureTier row in buildings.Tiers)
        {
            if (row.Kind == kind && row.Tier == tier)
            {
                return row;
            }
        }

        return null;
    }

    /// <summary>Finds the building site with the ordinal ID, or null.</summary>
    internal static StructureSite? Site(BuildingSettings buildings, string id)
    {
        ArgumentNullException.ThrowIfNull(argument: buildings);
        foreach (StructureSite site in buildings.Sites)
        {
            if (StringComparer.Ordinal.Equals(x: site.Id, y: id))
            {
                return site;
            }
        }

        return null;
    }

    /// <summary>
    /// Gets the room of the completed, living level of one building record, or null. The completed tier of a record
    /// is 0 while its first frame or a rebuild frame stands and after a destruction, so such a building gives no
    /// room. During an upgrade the completed tier is still the old level and its Defense row stays living, so the old
    /// level gives its room until the upgrade is done. A record whose Defense row is missing or dead gives none.
    /// Main, a wall, a tower and a clearing have no level in buildings.json and give none.
    /// </summary>
    internal static BuildingCapacity? Capacity(RunWorld world, RunDefinitions definitions, CampStructure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        ArgumentNullException.ThrowIfNull(argument: structure);
        BuildingSettings buildings = definitions.Camp.Buildings;
        if (structure.CompletedTier < 1 || RunCampSites.KindOf(kind: structure.Kind) is not { } kind
                || Tier(buildings: buildings, kind: kind, tier: structure.CompletedTier) is not { } level
                || RunCampSites.DefenseOf(world: world, id: structure.Id) is not { Living: true })
        {
            return null;
        }

        return buildings.Capacities.TryGetValue(key: level.Id, value: out BuildingCapacity? capacity)
                ? capacity : null;
    }

    /// <summary>
    /// Gets the places of the camp (specification 17.9, Places): the places of the completed main building level
    /// plus the places of every completed, living building level. A site that is unbuilt, a frame or destroyed
    /// gives none. A level in upgrade keeps the places of the old level. A camp without such a record gives none
    /// for it.
    /// </summary>
    internal static int Places(RunPublication root)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        int tier = RunCampPeople.CompletedMainTier(root: root);
        int places = tier < 1 ? 0 : root.Definitions.Camp.Jobs.Recruitment.Places(completedMainTier: tier);
        foreach (CampStructure structure in root.Camp.Sites.Structures)
        {
            BuildingCapacity? capacity = Capacity(world: root.World, definitions: root.Definitions,
                    structure: structure);
            places = checked(places + (capacity?.Places ?? 0));
        }

        return places;
    }

    /// <summary>
    /// Lists every building site with its site kind, in the order of the file. A site whose kind is no building kind
    /// is invalid.
    /// </summary>
    internal static ImmutableArray<(StructureSite site, SiteKind kind)> Seeds(BuildingSettings buildings)
    {
        ArgumentNullException.ThrowIfNull(argument: buildings);
        ImmutableArray<(StructureSite site, SiteKind kind)>.Builder seeds =
                ImmutableArray.CreateBuilder<(StructureSite site, SiteKind kind)>(
                        initialCapacity: buildings.Sites.Length);
        foreach (StructureSite site in buildings.Sites)
        {
            if (!buildings.SiteKinds.TryGetValue(key: site.Id, value: out StructureKind kind))
            {
                throw new InvalidDataException(message: "RUN_CAMP_SITE_KIND");
            }

            seeds.Add(item: (site, SiteKindOf(kind: kind)));
        }

        return seeds.MoveToImmutable();
    }

    /// <summary>Maps a building structure kind onto the site kind of the same name.</summary>
    private static SiteKind SiteKindOf(StructureKind kind)
    {
        return kind switch
        {
            StructureKind.Barracks => SiteKind.Barracks,
            StructureKind.Sawmill => SiteKind.Sawmill,
            StructureKind.Workshop => SiteKind.Workshop,
            _ => throw new InvalidDataException(message: "RUN_CAMP_SITE_KIND"),
        };
    }
}
