using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation.Camp;
using static KingdomZombies.Inspection.Camp.CampJson;

namespace KingdomZombies.Inspection.Camp;

/// <summary>
/// Gives the camp rows of a building sample what the host sends for its buildings: the clock, the real health and work
/// of every building, the store and the bench of the shown one, and the offers for a player at that building. The
/// statuses follow the order of the checks of the host, with the money as the last check. <see cref="CampJobWire"/>
/// makes the camp first and checks the finished rows as a guest does.
/// </summary>
internal static class CampSiteWire
{
    /// <summary>Puts the clock and the numbers of the buildings into the world of the camp.</summary>
    internal static JsonElement World(CampSiteSample sample, JsonElement world)
    {
        JsonNode root = JsonSerializer.SerializeToNode(value: world)
                ?? throw new InvalidDataException(message: "World");
        root["Clock"] = JsonSerializer.SerializeToNode(value: new
        {
            Day = 1,
            Night = Same(left: sample.Camp.Time, right: CampJobSample.Night),
            PhaseStartedAt = 0,
            PhaseEndsAt = (long?)null,
        });
        foreach (JsonObject row in Rows(root: root, key: "Sites"))
        {
            WriteSite(sample: sample, row: row);
        }

        foreach (JsonObject row in Rows(root: root, key: "Works").Where(predicate: row => Same(
                left: Word(row: row, key: "Id"), right: sample.Id)))
        {
            WriteWorks(sample: sample, row: row);
        }

        return JsonSerializer.SerializeToElement(value: root);
    }

    /// <summary>
    /// Makes the header of the camp scope for a player away from the main building: the stash stays unknown there, the
    /// people and the places do not.
    /// </summary>
    internal static JsonElement AwayHeader(CampJobSample camp)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            AtMainBuilding = false,
            StashMoney = (int?)null,
            Foods = (object?)null,
            Tools = (object?)null,
            Population = camp.People.Length,
            PopulationCap = camp.Places,
        });
    }

    /// <summary>
    /// Makes the offers of the shown building in the order of the host: its purchases, then the bench of a standing
    /// workshop. An unfinished first building has none.
    /// </summary>
    internal static ImmutableArray<JsonElement> Rows(CampSiteSample sample)
    {
        return sample.State switch
        {
            "Unbuilt" => [Buy(sample: sample, kind: CampOrderLines.BuildKind, tier: 1,
                    price: sample.Level(kind: sample.Kind, tier: 1).Price)],
            "Destroyed" => [Buy(sample: sample, kind: CampOrderLines.RebuildKind, tier: sample.Tier,
                    price: sample.Level(kind: sample.Kind, tier: sample.Tier).Price)],
            "Completed" => [Upgrade(sample: sample), Repair(sample: sample), .. Bench(sample: sample)],
            _ => [],
        };
    }

    private static IEnumerable<JsonObject> Rows(JsonNode root, string key)
    {
        return root[propertyName: key] is JsonArray rows ? rows.OfType<JsonObject>()
                : throw new InvalidDataException(message: key);
    }

    private static string Word(JsonObject row, string key)
    {
        return row[propertyName: key]?.GetValue<string>() ?? "";
    }

    /// <summary>
    /// Writes the health and the work of one building. A building that the sample does not show has full health, an
    /// unfinished one a quarter of it, and a third of its paid work is done.
    /// </summary>
    private static void WriteSite(CampSiteSample sample, JsonObject row)
    {
        string id = Word(row: row, key: "Id"), state = Word(row: row, key: "State");
        if (state is "Unbuilt")
        {
            return;
        }

        string kind = Word(row: row, key: "Kind").ToLowerInvariant();
        bool shown = Same(left: id, right: sample.Id);
        int full = sample.Level(kind: kind, tier: Math.Max(val1: 1, val2: row[propertyName: "Tier"]?.GetValue<int>()
                ?? 0)).Health;
        row["Maximum"] = full;
        row["Health"] = state is "Destroyed" ? 0 : shown ? sample.Health : state is "Frame" ? full / 4m : full;
        if (row[propertyName: "OrderTier"]?.GetValue<int>() is { } tier)
        {
            int total = sample.Level(kind: kind, tier: tier).Work;
            row["WorkTotal"] = total;
            row["WorkDone"] = shown ? sample.Work : total / 3;
        }
    }

    /// <summary>Writes the store and the bench of the shown building. A master who waits works on nothing.</summary>
    private static void WriteWorks(CampSiteSample sample, JsonObject row)
    {
        if (sample.State is not "Completed" || sample.Kind is not (CampSiteSample.Sawmill or CampSiteSample.Workshop))
        {
            return;
        }

        row["Wood"] = sample.Wood;
        if (sample.Kind is CampSiteSample.Sawmill)
        {
            return;
        }

        row["Queue"] = JsonSerializer.SerializeToNode(value: sample.Queue);
        row["Products"] = JsonSerializer.SerializeToNode(value: sample.Products.OrderBy(keySelector: product =>
                product.id, comparer: StringComparer.Ordinal).Select(selector: product => new
                {
                    DefinitionId = product.id,
                    Quantity = product.quantity,
                }));
        row["StashWood"] = sample.StashWood;
        if (sample.Queue.IsEmpty || sample.Building?.Waiting is not null)
        {
            row["Working"] = false;
            row["Progress"] = 0;
        }
    }

    private static JsonElement Upgrade(CampSiteSample sample)
    {
        int next = sample.Tier + 1;
        return next > sample.Top(kind: sample.Kind)
                ? CampJobWire.Offer(kind: CampOrderLines.UpgradeKind, target: sample.Id, price: null,
                        status: "HighestTier")
                : Buy(sample: sample, kind: CampOrderLines.UpgradeKind, tier: next,
                        price: sample.Level(kind: sample.Kind, tier: next).Price);
    }

    private static JsonElement Repair(CampSiteSample sample)
    {
        CampSiteLevel level = sample.Level(kind: sample.Kind, tier: sample.Tier);
        return Buy(sample: sample, kind: CampOrderLines.RepairKind, tier: 0, price: level.Repair,
                unhurt: sample.Health >= level.Health);
    }

    /// <summary>
    /// Makes the offer of one purchase. A paid order stops every other one, then a level needs the main building at
    /// that level, except for the main building itself, and a repair needs a hurt building.
    /// </summary>
    private static JsonElement Buy(CampSiteSample sample, string kind, int tier, int price, bool unhurt = false)
    {
        bool main = sample.Building is null;
        string status = main && sample.Camp.PendingTier > 0 ? "OrderInProgress"
                : !main && tier > sample.Camp.MainTier ? "TierRequired"
                        : unhurt ? "FullHealth" : sample.Camp.Money < price ? "InsufficientMoney" : "Accepted";
        return CampJobWire.Offer(kind: kind, target: sample.Id, price: price, status: status);
    }

    private static IEnumerable<JsonElement> Bench(CampSiteSample sample)
    {
        return sample.Kind is not CampSiteSample.Workshop ? [] : sample.Recipes.Select(selector: product =>
                CampJobWire.Offer(kind: CampActionRows.CraftKind, target: product, price: null,
                        status: sample.Queue.Length >= sample.QueueLimit ? "QueueFull" : "Accepted")).Append(
                                element: CampJobWire.Offer(kind: CampActionRows.UncraftKind, target: sample.Id,
                                        price: null, status: sample.Queue.IsEmpty ? "NotEligible" : "Accepted"));
    }
}
