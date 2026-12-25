using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The shared set-up of the tests of the night shelter and the bell (specification 17.9). It holds no test. The camp
/// is the opening camp of six people without walls, so its borders are 12 u on both sides. The local player has
/// survivor-01. A position is the world x of the survivor, because the origin of the world is 0.
/// </summary>
internal static class CampNights
{
    internal const string Owner = "survivor-01";
    internal const string Second = "survivor-02";
    internal const string Third = "survivor-03";
    internal const string Fourth = "survivor-04";
    internal const string Fifth = "survivor-05";
    internal const string Sixth = "survivor-06";
    internal const string Main = "main";
    internal const string Barracks = "left.barracks.1";

    /// <summary>The metal scraps: nobody eats, wears or fights with them, so they are cargo and no more.</summary>
    internal const string Scraps = "IT-29";

    /// <summary>The start of the first night: a day has 600 seconds.</summary>
    internal const long Dusk = 600_000;

    /// <summary>The end of the first night: a night has 300 seconds.</summary>
    internal const long Dawn = 900_000;

    /// <summary>
    /// Starts the camp in the morning of day 1. Everybody, also the player, stands at the fire: 2 u left of the main
    /// building, in reach of it and of the stash.
    /// </summary>
    internal static FoundationSession Camp()
    {
        FoundationSession session = CampOrderTests.Authored(contactX: RunPopulation.StartingPosition);
        CampSafetyTests.AtFire(session: session);
        CampReservesTests.Place(session: session, survivorId: Owner, x: CampSafetyTests.FireX);
        return session;
    }

    /// <summary>Starts the camp and goes to the first moment of the night, when everybody just went to sleep.</summary>
    internal static FoundationSession Asleep()
    {
        FoundationSession session = Camp();
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        return session;
    }

    /// <summary>Gives the survivor one record in place of the one it has, with the goods as its cargo.</summary>
    internal static void Record(FoundationSession session, string id, CampActivityKind kind, string? target = null,
            int stage = 0, params long[] cargo)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampReservesTests.DropWalk(root: root, survivorId: id);
            JsonArray rows = CampSafetyTests.Activities(root: root);
            if (rows.FirstOrDefault(predicate: row => CampSafetyTests.Same(left: row.ShouldNotBeNull()["SurvivorId"]
                    .ShouldNotBeNull().GetValue<string>(), right: id)) is { } old)
            {
                _ = rows.Remove(item: old);
            }

            JsonNode added = CampSafetyTests.ActivityRow(id: id, kind: kind, target: target, cargo: cargo);
            added["Stage"] = stage;
            rows.Add(item: added);
        });
    }

    /// <summary>
    /// Puts new scraps into the clothes of the survivor as goods of the camp and gives it a record with them; returns
    /// the item id.
    /// </summary>
    internal static long Goods(FoundationSession session, string id, CampActivityKind kind = CampActivityKind.Idle,
            int quantity = 2)
    {
        long item = CampReservesTests.Carry(session: session, survivorId: id, definitionId: Scraps,
                quantity: quantity);
        Record(session: session, id: id, kind: kind, cargo: item);
        return item;
    }

    /// <summary>Rings the bell through the camp command of a player, without a player the local one.</summary>
    internal static (CampActionStatus status, bool replayed) Ring(FoundationSession session, long sequence = 1,
            ItemActionController? controller = null, string request = "{}")
    {
        using var body = JsonDocument.Parse(json: request);
        return RunCampActions.Submit(session: session, controller: controller ?? SurvivorsMeleeTests.Control(),
                sequence: sequence, kind: "camp-bell", request: body.RootElement);
    }

    /// <summary>Rings the bell and expects that the alarm starts.</summary>
    internal static void Alarm(FoundationSession session, long sequence = 1)
    {
        Ring(session: session, sequence: sequence).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampSafetyTests.Root(session: session).Camp.Works.Alarm.ShouldNotBeNull();
    }

    /// <summary>Is true while the alarm is on.</summary>
    internal static bool Alarmed(FoundationSession session)
    {
        return CampSafetyTests.Root(session: session).Camp.Works.Alarm is not null;
    }

    /// <summary>Goes on until the alarm is over. The alarm has a quiet camp, so this takes the calm time.</summary>
    internal static void Calm(FoundationSession session)
    {
        CampHuntTests.Until(session: session, done: () => !Alarmed(session: session), limit: 25);
    }

    /// <summary>Takes a hostile out of the world, as if it had never been there.</summary>
    internal static void Leave(FoundationSession session, string hostile)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            Drop(rows: root["Population"].ShouldNotBeNull()["Survivors"].ShouldNotBeNull().AsArray(), id: hostile);
            Drop(rows: root["World"].ShouldNotBeNull()["Hostiles"].ShouldNotBeNull().AsArray(), id: hostile);
        });
    }

    /// <summary>Reads what the survivor does: the kind, the target and the stage of its record.</summary>
    internal static (CampActivityKind kind, string? target, int stage) Doing(FoundationSession session, string id)
    {
        CampActivity activity = CampReservesTests.Activity(session: session, survivorId: id);
        return (activity.Kind, activity.TargetId, activity.Stage);
    }

    /// <summary>Gets the building that the survivor is inside, or null.</summary>
    internal static string? Inside(FoundationSession session, string id)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: id).InsideId;
    }

    /// <summary>Goes on until the survivors are inside a building.</summary>
    internal static void Sleep(FoundationSession session, params string[] ids)
    {
        CampHuntTests.Until(session: session, done: () => ids.All(predicate: id =>
                Inside(session: session, id: id) is not null), limit: 20);
    }

    /// <summary>Lists the definitions in the two hands of the survivor in ordinal order.</summary>
    internal static string[] Hands(FoundationSession session, string id)
    {
        return [.. Held(session: session, id: id).Select(selector: item => item.DefinitionId)
                .Order(comparer: StringComparer.Ordinal)];
    }

    /// <summary>Counts the units of the definition that the survivor carries, in the hands and in the pack.</summary>
    internal static int Carried(FoundationSession session, string id, string definition)
    {
        return session.Inventory.CarriedBy(survivorId: id).Where(predicate: item => CampSafetyTests.Same(
                left: item.DefinitionId, right: definition)).Sum(selector: item => item.Quantity);
    }

    /// <summary>Counts the units of the definition that lie in the stash.</summary>
    internal static int Stock(FoundationSession session, string definition)
    {
        return RunStash.StashQuantity(inventory: session.Inventory, definitionId: definition);
    }

    /// <summary>
    /// Gives the same camp with a stash whose pages have one cell, so it takes no weapon. The game cannot reach this
    /// state now, because the stash opens new pages without end. It stands for every reason why a stash may refuse.
    /// </summary>
    internal static CampBundle Refusing(FoundationSession session)
    {
        CampBundle bundle = RunCampPolicy.Of(root: CampSafetyTests.Root(session: session));
        RunInventory inventory = bundle.Inventory;
        InventoryItem[] worn = [.. inventory.Items.Where(predicate: item =>
                inventory.PathTo(itemId: item.Id)?.Root is Equipment)];
        var cell = new GridSize(width: 1, height: 1);
        return bundle.WithInventory(inventory: new RunInventory(items: [.. worn], stashGrid: cell, stashPageCount: 1,
                nextItemId: inventory.NextItemId));
    }

    private static InventoryItem[] Held(FoundationSession session, string id)
    {
        return [.. session.Inventory.CarriedBy(survivorId: id).Where(predicate: item => item.Location is Equipment
        {
            Slot: "left-hand" or "right-hand",
        })];
    }

    private static void Drop(JsonArray rows, string id)
    {
        JsonNode row = rows.Single(predicate: node => CampSafetyTests.Same(left: node.ShouldNotBeNull()["Id"]
                .ShouldNotBeNull().GetValue<string>(), right: id)).ShouldNotBeNull();
        _ = rows.Remove(item: row);
    }
}
