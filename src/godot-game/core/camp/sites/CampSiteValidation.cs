using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Camp.Sites.RunCampSites;

namespace KingdomZombies.Core.Camp.Sites;

/// <summary>
/// Checks restored structure records and their paid orders against the run they join. A record never stands above
/// the last level of its kind and no order aims above it, so the step never asks for a level that does not exist.
/// </summary>
internal static class CampSiteValidation
{
    internal static void Validate(RunPublication root, CampSitesState state)
    {
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (CampStructure structure in state.Structures)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: structure.Id) && ids.Add(item: structure.Id)
                    && Enum.IsDefined(value: structure.Kind) && structure.Kind != SiteKind.Clearing
                    && Enum.IsDefined(value: structure.Side) && RunCamp.ValidX(x: structure.X)
                    && structure.CompletedTier >= 0 && structure.CompletedTier <= structure.LastCompletedTier
                    && structure.LastCompletedTier <= CampBuildingSites.HighestTier(definitions: root.Definitions,
                            kind: structure.Kind), problem: "STRUCTURE");
            if (structure.Order is { } order)
            {
                ValidOrder(root: root, order: order);
                RunCamp.Require(valid: ValidKind(structure: structure, order: order)
                        && order.TargetTier <= CampBuildingSites.HighestTier(definitions: root.Definitions,
                                kind: structure.Kind), problem: "ORDER_KIND");
            }

            RunCamp.Require(valid: !CampWildlifeResources.AuthoredMap(camp: root.Camp)
                    || Sited(definitions: root.Definitions, structure: structure), problem: "STRUCTURE_SITE");
            RunCamp.Require(valid: DefenseOf(world: root.World, id: structure.Id) is not { } defense
                    || defense.IsWall == (structure.Kind == SiteKind.Wall), problem: "STRUCTURE_DEFENSE");
            RunCamp.Require(valid: !CampWildlifeResources.AuthoredMap(camp: root.Camp) || Bodied(structure: structure,
                    defense: DefenseOf(world: root.World, id: structure.Id)), problem: "STRUCTURE_STATE");
        }
    }

    internal static void ValidOrder(RunPublication root, SiteOrder order)
    {
        RunCamp.Require(valid: order.Contributors.Length <= MaximumContributors, problem: "ORDER_CONTRIBUTORS");
        RunCamp.Require(valid: Enum.IsDefined(value: order.Kind) && order.TargetTier is >= 1 and <= HighestTier
                && order.Paid >= 0 && (order.WorkTotal is null || order.WorkTotal > 0) && order.WorkDone >= 0
                && (order.WorkTotal is not { } total || order.WorkDone <= total)
                && order.AcceptedAt >= 0 && order.AcceptedAt <= root.ElapsedMilliseconds
                && order.Contributors.Zip(second: order.Contributors.Skip(count: 1)).All(predicate: pair =>
                        StringComparer.Ordinal.Compare(x: pair.First, y: pair.Second) < 0)
                && order.Contributors.All(predicate: id => root.Population.Survivors.Any(predicate: survivor =>
                        !survivor.Hostile && StringComparer.Ordinal.Equals(x: survivor.Id, y: id))),
                problem: "ORDER");
    }

    /// <summary>
    /// The configuration-independent restore ceiling of an order's Contributors: the DT-07 <c>maximumWorkers</c>
    /// loader range maximum (jobs.json and structures.json, 1 to 100). Restore checks it before any distinctness work
    /// and never compares against the configured cap; the next Step's contributor rewrite and the claim rule trim to
    /// the current cap (AC-44, 07-32 planning decision 2).
    /// </summary>
    private const int MaximumContributors = 100;

    /// <summary>
    /// Is true when a structure on the authored map sits on a site of its own kind. A record with the ID of a
    /// building site of buildings.json must have the kind of that site. Any other record must not have a building
    /// kind, and must be the main building or name a DT-09 wall or tower site. IDs are compared ordinally, so a case,
    /// normalization, full-width or appended-character spelling of a site ID, or an unknown site ID, never matches
    /// (E160, E163). Later code finds a building by site ID and by kind, so the two must agree.
    /// </summary>
    private static bool Sited(RunDefinitions definitions, CampStructure structure)
    {
        BuildingSettings buildings = definitions.Camp.Buildings;
        if (buildings.SiteKinds.TryGetValue(key: structure.Id, value: out StructureKind kind))
        {
            return KindOf(kind: structure.Kind) == kind;
        }

        return (KindOf(kind: structure.Kind) is not { } own
                || CampBuildingSites.Tier(buildings: buildings, kind: own, tier: 1) is null)
                && (StringComparer.Ordinal.Equals(x: structure.Id, y: MainId)
                        || SiteOf(definitions: definitions, id: structure.Id) is not null);
    }

    /// <summary>
    /// Is true when a structure record agrees with its Defense row (07-29 1B-IN-01), so a restored paid order is
    /// always one the tick advances or ends: a Construction or Rebuild needs a frame row, an Upgrade or a Repair a
    /// completed row with a maximum health, and a completed tier is never drawn by a living frame. A dead row is
    /// always legal: the next Step ends its order once (<see cref="CampSiteOrders.Destroy"/>). A record without a
    /// row and without an order stays legal for the seeded witnesses that replace the world's rows.
    /// </summary>
    private static bool Bodied(CampStructure structure, WorldDefense? defense)
    {
        bool order = defense is { Living: false } || structure.Order switch
        {
            null => true,
            { Kind: SiteOrderKind.Construction or SiteOrderKind.Rebuild } => defense is { Completed: false },
            _ => defense is { Completed: true, Maximum: not null },
        };
        return order && !(structure.CompletedTier >= 1 && defense is { Living: true, Completed: false });
    }

    /// <summary>
    /// Applies the kind rules of the one order type (B-16): construction starts tier 1 from nothing, an upgrade
    /// targets the next tier of a completed structure, a rebuild restores the last completed tier, a repair has no
    /// fixed work, clearing orders never sit on a structure and the main building holds only upgrades or repairs. An
    /// upgrade may omit its work total, as the seeded fireside witnesses do; the tick never advances such an order.
    /// </summary>
    private static bool ValidKind(CampStructure structure, SiteOrder order)
    {
        if (structure.Kind == SiteKind.Main && order.Kind is not (SiteOrderKind.Upgrade or SiteOrderKind.Repair))
        {
            return false;
        }

        return order.Kind switch
        {
            SiteOrderKind.Construction => order.TargetTier == 1 && structure.CompletedTier == 0
                    && structure.LastCompletedTier == 0 && order.WorkTotal is not null,
            SiteOrderKind.Upgrade => structure.CompletedTier >= 1 && order.TargetTier == structure.CompletedTier + 1,
            SiteOrderKind.Rebuild => structure.CompletedTier == 0 && structure.LastCompletedTier >= 1
                    && order.TargetTier == structure.LastCompletedTier && order.WorkTotal is not null,
            SiteOrderKind.Repair => structure.CompletedTier >= 1 && order.WorkTotal is null,
            _ => false,
        };
    }
}
