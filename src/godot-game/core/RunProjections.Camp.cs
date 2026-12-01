using System;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Core;

/// <summary>
/// Builds the detached camp clock, the seven public camp collections, the survivor ordinal and the private camp
/// scope from the current root. Values travel as IDs, numbers and Core enum names only; clients format all text.
/// </summary>
internal static partial class RunProjections
{
    internal static JsonElement CampClock(FoundationSession.RunPublication root)
    {
        RunCampClock.HeaderRow clock = RunCampClock.Header(camp: root.Camp);
        return JsonSerializer.SerializeToElement(value: new
        {
            clock.Day,
            clock.Night,
            clock.PhaseStartedAt,
            clock.PhaseEndsAt,
        });
    }

    internal static ImmutableArray<JsonElement> CampSites(FoundationSession.RunPublication root)
    {
        return [.. RunCampSites.Rows(root: root).Concat(second: RunCampTerritory.ClearingRows(root: root))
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
                    Waiting = (row.Kind == RunCampSites.SiteKind.Clearing ? row.Waiting
                            : RunCampDuty.Build.Waiting(root: root, row: row))?.ToString(),
                }))];
    }

    internal static ImmutableArray<JsonElement> CampPortals(FoundationSession.RunPublication root)
    {
        return [.. RunCampTerritory.PortalRows(root: root).OrderBy(keySelector: row => row.Id,
                comparer: StringComparer.Ordinal).Select(selector: row => JsonSerializer.SerializeToElement(
                        value: new { row.Id, row.X, row.Active }))];
    }

    internal static ImmutableArray<JsonElement> CampPlants(FoundationSession.RunPublication root)
    {
        return [.. RunCampResources.PlantRows(root: root).OrderBy(keySelector: row => row.Id,
                comparer: StringComparer.Ordinal).Select(selector: row => JsonSerializer.SerializeToElement(
                        value: new { row.Id, row.Food, row.X, row.Stock }))];
    }

    internal static ImmutableArray<JsonElement> CampWildlife(FoundationSession.RunPublication root)
    {
        return [.. RunCampResources.WildlifeRows(root: root).OrderBy(keySelector: row => row.Id,
                comparer: StringComparer.Ordinal).Select(selector: row => JsonSerializer.SerializeToElement(
                        value: new { row.Id, row.Species, row.X, row.Facing }))];
    }

    internal static ImmutableArray<JsonElement> CampPeople(FoundationSession.RunPublication root)
    {
        return [.. RunCampPeople.Rows(root: root).Select(selector: row => JsonSerializer.SerializeToElement(value: new
        {
            Id = row.SurvivorId,
            Ordinal = SurvivorOrdinal(survivorId: row.SurvivorId),
            row.Role,
            Activity = row.Activity.ToString(),
            row.TargetId,
            Reason = row.Reason?.ToString(),
            row.AtMainBuilding,
            row.ControllerSlot,
        }))];
    }

    internal static ImmutableArray<JsonElement> CampGuards(FoundationSession.RunPublication root)
    {
        return [.. RunCampGuards.Rows(root: root).OrderBy(keySelector: row => row.Id,
                comparer: StringComparer.Ordinal).Select(selector: row => JsonSerializer.SerializeToElement(
                        value: new { row.Id, row.StructureId, row.TargetId }))];
    }

    internal static ImmutableArray<JsonElement> CampEvents(FoundationSession.RunPublication root)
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
        const string Prefix = "survivor-";
        if (survivorId.StartsWith(value: Prefix, comparisonType: StringComparison.Ordinal)
                && long.TryParse(s: survivorId.AsSpan(start: Prefix.Length), style: NumberStyles.None,
                        provider: CultureInfo.InvariantCulture, result: out long ordinal)
                && ordinal >= 1 && StringComparer.Ordinal.Equals(x: survivorId,
                        y: Prefix + ordinal.ToString(format: "D2", provider: CultureInfo.InvariantCulture)))
        {
            return ordinal;
        }

        throw new InvalidDataException(message: "RUN_CAMP_ORDINAL");
    }

    /// <summary>
    /// Builds the requester's private camp scope: main-building presence, direct stash money and food stock only
    /// while the stash is in reach, the population counts, and the actor's eligibility rows without OutOfReach.
    /// </summary>
    internal static (string scope, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows)
            CampView(FoundationSession.RunPublication root, RunPopulation.Survivor actor, long generation)
    {
        bool atMain = root.World.Reachable(actor: root.World.ActorContact(survivor: actor),
                kind: RunWorld.Access.Stash, id: RunWorld.StashId);
        RunCampPeople.Limits? limits = RunCampPeople.Capacity(root: root);
        JsonElement? foods = atMain ? JsonSerializer.SerializeToElement(value: root.Definitions.Camp.Food.SalePrices
                .Keys.Order(comparer: StringComparer.Ordinal).Select(selector: id => new
                {
                    DefinitionId = id,
                    Stock = StashStock(inventory: root.Inventory, definitionId: id),
                })) : null;
        JsonElement header = JsonSerializer.SerializeToElement(value: new
        {
            AtMainBuilding = atMain,
            StashMoney = atMain ? StashStock(inventory: root.Inventory,
                    definitionId: root.Definitions.Camp.Jobs.MoneyItemId) : (int?)null,
            Foods = foods,
            Fireside = limits?.Fireside,
            FiresideLimit = limits?.FiresideLimit,
            Population = limits?.Population,
            PopulationCap = limits?.PopulationCap,
        });
        ImmutableArray<JsonElement> rows = [.. RunCampActions.Eligibilities(root: root, actor: actor)
                .Where(predicate: row => row.Status != RunCamp.Status.OutOfReach)
                .Select(selector: row => JsonSerializer.SerializeToElement(value: new
                {
                    row.Kind,
                    row.TargetId,
                    row.Price,
                    Status = row.Status.ToString(),
                }))];
        return ("camp", generation, 0, header, rows);
    }

    // Same rule as the food-sale plan's stash quantity: items directly in a stash cell, never inside a container.
    private static int StashStock(RunInventory inventory, string definitionId)
    {
        int total = 0;
        foreach (RunInventory.Item item in inventory.Items)
        {
            if (item.Location is RunInventory.StashCell
                    && StringComparer.Ordinal.Equals(x: item.DefinitionId, y: definitionId))
            {
                total = checked(total + item.Quantity);
            }
        }

        return total;
    }
}
