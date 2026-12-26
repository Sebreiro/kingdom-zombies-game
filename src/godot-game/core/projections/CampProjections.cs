using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Builds the detached camp clock, the public camp collections, the survivor ordinal and the private camp
/// scope from the current root. Values travel as IDs, numbers and Core enum names only; clients format all text.
/// </summary>
internal static class CampProjections
{
    internal static JsonElement CampClock(RunPublication root)
    {
        ClockHeaderRow clock = RunCampClock.Header(camp: root.Camp);
        return JsonSerializer.SerializeToElement(value: new
        {
            clock.Day,
            clock.Night,
            clock.PhaseStartedAt,
            clock.PhaseEndsAt,
            Stage = CampaignStage.Of(definitions: root.Definitions, day: clock.Day),
        });
    }

    internal static ImmutableArray<JsonElement> CampSites(RunPublication root)
    {
        return [.. CampSiteRecords.Rows(root: root).Concat(second: CampTerritoryRecords.ClearingRows(root: root))
                .OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => JsonSerializer.SerializeToElement(value: new
                {
                    row.Id,
                    Kind = row.Kind.ToString(),
                    Side = row.Side.ToString(),
                    row.X,
                    row.Tier,
                    State = row.State.ToString(),
                    row.Health,
                    row.Maximum,
                    Order = row.Order?.ToString(),
                    row.OrderTier,
                    row.WorkDone,
                    row.WorkTotal,
                    row.Workers,
                    Waiting = (row.Kind == SiteKind.Clearing ? row.Waiting
                            : BuildDuty.Waiting(root: root, row: row))?.ToString(),
                }))];
    }

    internal static ImmutableArray<JsonElement> CampPortals(RunPublication root)
    {
        return CampaignProjections.Portals(root: root);
    }

    internal static ImmutableArray<JsonElement> CampPlants(RunPublication root)
    {
        return [.. RunCampResources.PlantRows(root: root).OrderBy(keySelector: row => row.Id,
                comparer: StringComparer.Ordinal).Select(selector: row => JsonSerializer.SerializeToElement(
                        value: new { row.Id, row.Food, row.X, row.Stock }))];
    }

    internal static ImmutableArray<JsonElement> CampWildlife(RunPublication root)
    {
        return [.. RunCampResources.WildlifeRows(root: root).OrderBy(keySelector: row => row.Id,
                comparer: StringComparer.Ordinal).Select(selector: row => JsonSerializer.SerializeToElement(
                        value: new { row.Id, row.Species, row.X, row.Facing }))];
    }

    internal static ImmutableArray<JsonElement> CampPeople(RunPublication root)
    {
        return [.. RunCampPeople.Rows(root: root).Select(selector: row => JsonSerializer.SerializeToElement(value: new
        {
            Id = row.SurvivorId,
            Ordinal = SurvivorOrdinal(survivorId: row.SurvivorId),
            row.Role,
            Activity = row.Activity.ToString(),
            TargetId = CampaignProjections.Target(root: root, id: row.TargetId),
            Reason = row.Reason?.ToString(),
            row.AtMainBuilding,
            row.ControllerSlot,
        }))];
    }

    internal static ImmutableArray<JsonElement> CampGuards(RunPublication root)
    {
        return [.. RunCampGuards.Rows(root: root).OrderBy(keySelector: row => row.Id,
                comparer: StringComparer.Ordinal).Select(selector: row => JsonSerializer.SerializeToElement(
                        value: new
                        {
                            row.Id,
                            row.StructureId,
                            TargetId = CampaignProjections.Target(root: root, id: row.TargetId),
                        }))];
    }

    internal static ImmutableArray<JsonElement> CampEvents(RunPublication root)
    {
        return [.. root.Camp.Events.OrderBy(keySelector: item => item.Sequence).Select(selector: item =>
                JsonSerializer.SerializeToElement(value: new
                {
                    Id = item.Sequence,
                    Kind = item.Kind.ToString(),
                    item.At,
                    item.Subject,
                }))];
    }

    /// <summary>
    /// Derives the D-22 display ordinal from a canonical survivor ID: the prefix <c>survivor-</c> and an ASCII
    /// ordinal of at least 1 written with at least two digits. Every other form throws RUN_CAMP_ORDINAL.
    /// </summary>
    internal static long SurvivorOrdinal(string survivorId)
    {
        return RunPopulation.Ordinal(id: survivorId) ?? throw new InvalidDataException(message: "RUN_CAMP_ORDINAL");
    }

    /// <summary>
    /// Builds the requester's private camp scope: main-building presence, the population counts, and the actor's
    /// eligibility rows without OutOfReach. The direct stash money, the food stock and the stash stock of each
    /// job's tool are published only at the main building.
    /// </summary>
    internal static (string scope, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows)
            CampView(RunPublication root, RunSurvivor actor, long generation)
    {
        bool atMain = CampEconomyActions.AtMainBuilding(root: root, survivor: actor);
        CampPeopleLimits? limits = RunCampPeople.Capacity(root: root);
        JsonElement? foods = atMain ? JsonSerializer.SerializeToElement(value: root.Definitions.Camp.Food.SalePrices
                .Keys.Order(comparer: StringComparer.Ordinal).Select(selector: id => new
                {
                    DefinitionId = id,
                    Stock = RunStash.StashQuantity(inventory: root.Inventory, definitionId: id),
                })) : null;
        JsonElement? tools = atMain ? JsonSerializer.SerializeToElement(value: root.Definitions.Camp.Jobs.Roles
                .Where(predicate: role => !role.RequiredItems.IsEmpty).Select(selector: role => new
                {
                    Role = role.Id,
                    Stock = CampJobLimits.ToolStock(root: root, role: role),
                })) : null;
        JsonElement header = JsonSerializer.SerializeToElement(value: new
        {
            AtMainBuilding = atMain,
            StashMoney = atMain ? RunStash.StashQuantity(inventory: root.Inventory,
                    definitionId: root.Definitions.Camp.Jobs.MoneyItemId) : (int?)null,
            Foods = foods,
            Tools = tools,
            Population = limits?.Population,
            PopulationCap = limits?.PopulationCap,
        });
        ImmutableArray<JsonElement> rows = [.. RunCampActions.Eligibilities(root: root, actor: actor)
                .Where(predicate: row => row.Status != CampActionStatus.OutOfReach)
                .Select(selector: row => JsonSerializer.SerializeToElement(value: new
                {
                    row.Kind,
                    row.TargetId,
                    row.Price,
                    Status = row.Status.ToString(),
                }))];
        return ("camp", generation, 0, header, rows);
    }
}
