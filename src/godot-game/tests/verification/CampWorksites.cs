using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The shared set-up of the tests of the sawmill, the workshop and foraging (specification 17.9). It holds no test.
/// The camp is the one of <see cref="CampNights"/>. Its stash has no clothes, no bags and no food, so everybody
/// carries only what a test gives it and nobody stops to change clothes or to take a food reserve.
/// </summary>
internal static class CampWorksites
{
    internal const string Sawmill = "right.sawmill.1";
    internal const string Workshop = "right.workshop.1";
    internal const string Arrows = "IT-02";
    internal const string Club = "IT-04";
    internal const string Bow = "IT-07";
    internal const string Hammer = "IT-25";
    internal const string Axe = "IT-26";
    internal const string Wood = "IT-27";

    /// <summary>The first moment of the evening of day 1: the last 45 seconds of the daylight.</summary>
    internal const long Evening = 555_000;

    /// <summary>Starts the camp of <see cref="CampNights.Camp"/> with a stash without clothes, bags and food.</summary>
    internal static FoundationSession Yard()
    {
        FoundationSession session = Camp();
        CampRolesTests.NoUpgrades(session: session);
        CampRolesTests.NoFood(session: session);
        return session;
    }

    /// <summary>
    /// Starts the yard with a main building and a sawmill of this level and these lumberjacks, who went inside in the
    /// first second of the day.
    /// </summary>
    internal static FoundationSession Sawing(int tier, params string[] ids)
    {
        FoundationSession session = Yard();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: tier);
        CampCrew.Building(session: session, kind: SiteKind.Sawmill, tier: tier).ShouldBe(expected: Sawmill);
        CampCrew.Employ(session: session, role: "lumberjack", ids: ids);
        foreach (string id in ids)
        {
            CampReservesTests.Place(session: session, survivorId: id, x: 13_000);
        }

        CampHuntTests.Stepped(session: session);
        foreach (string id in ids)
        {
            Inside(session: session, id: id).ShouldBe(expected: Sawmill, customMessage: id);
        }

        return session;
    }

    /// <summary>
    /// Starts the yard with a workshop and survivor-02 as its master, who stands at the bench after the first second
    /// of the day.
    /// </summary>
    internal static FoundationSession Crafting()
    {
        FoundationSession session = Yard();
        CampCrew.Building(session: session, kind: SiteKind.Workshop).ShouldBe(expected: Workshop);
        CampReservesTests.Place(session: session, survivorId: Second, x: 6000, role: "workshop-master");
        CampHuntTests.Stepped(session: session);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Crafting, Workshop,
                CraftDuty.BenchStage));
        return session;
    }

    /// <summary>
    /// Starts the yard without one berry or fruit and with these gatherers at x. No time has passed, so the first
    /// step decides their first trip.
    /// </summary>
    internal static FoundationSession Barren(decimal x, params string[] ids)
    {
        FoundationSession session = Yard();
        session.Step(elapsedMilliseconds: 0);
        CampGatherTests.Barren(session: session);
        foreach (string id in ids)
        {
            CampReservesTests.Place(session: session, survivorId: id, x: x, role: "gatherer");
        }

        return session;
    }

    /// <summary>Goes on for whole seconds, one step for each.</summary>
    internal static void Go(FoundationSession session, int seconds)
    {
        for (int step = 0; step < seconds; step++)
        {
            CampHuntTests.Stepped(session: session);
        }
    }

    /// <summary>Puts wood and work toward the next wood into the store of the sawmill.</summary>
    internal static void Store(FoundationSession session, int wood, long work = 0)
    {
        Rewrite(session: session, name: "Stores", row: new JsonObject
        {
            ["Id"] = Sawmill,
            ["Wood"] = wood,
            ["WorkMilliseconds"] = work,
        });
    }

    /// <summary>Reads the wood and the work toward the next wood in the store of the sawmill.</summary>
    internal static (int wood, decimal work) Stored(FoundationSession session)
    {
        SawmillStore? store = Works(session: session).Stores.SingleOrDefault();
        return (store?.Wood ?? 0, store?.WorkMilliseconds ?? 0);
    }

    /// <summary>Puts wood, a queue, work on its first product and finished recipes on the bench.</summary>
    internal static void Put(FoundationSession session, int wood, string[] queue, long work = 0,
            params (string product, int quantity)[] products)
    {
        Rewrite(session: session, name: "Benches", row: new JsonObject
        {
            ["SiteId"] = Workshop,
            ["Wood"] = wood,
            ["Queue"] = new JsonArray(items: [.. queue.Select(selector: id => (JsonNode)id)]),
            ["Work"] = work,
            ["Products"] = new JsonArray(items: [.. products.Select(selector: row => new JsonObject
            {
                ["ProductId"] = row.product,
                ["Quantity"] = row.quantity,
            })]),
        });
    }

    /// <summary>Says how often products left a queue of a workshop in this run.</summary>
    internal static void Moved(FoundationSession session, int moves)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
                CampSeamTests.Section(root: root, name: "Works")["QueueMoves"] = moves);
    }

    /// <summary>Reads the bench of the workshop; one without anything on it is empty.</summary>
    internal static WorkshopBench Bench(FoundationSession session)
    {
        return WorkshopBench.Of(state: Works(session: session), siteId: Workshop);
    }

    /// <summary>Lists the finished recipes on the bench, the oldest first.</summary>
    internal static (string product, int quantity)[] Finished(FoundationSession session)
    {
        return [.. Bench(session: session).Products.Select(selector: row => (row.ProductId, row.Quantity))];
    }

    /// <summary>
    /// Lets the gatherers search the ground where they stand, in the middle of a search that has this much time. The
    /// draw counter gets this value, so the test knows the next draw.
    /// </summary>
    internal static void Searching(FoundationSession session, long work, long draws, params string[] ids)
    {
        foreach (string id in ids)
        {
            Record(session: session, id: id, kind: CampActivityKind.Foraging, stage: 1);
        }

        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSeamTests.Section(root: root, name: "Works")["ForageDraws"] = draws;
            JsonArray rows = CampSeamTests.Rows(root: root, section: "Works", name: "Trips");
            rows.Clear();
            foreach (string id in ids.Order(comparer: StringComparer.Ordinal))
            {
                rows.Add(item: new JsonObject
                {
                    ["SurvivorId"] = id,
                    ["X"] = (long)CampSafetyTests.Survivor(root: root, id: id)["Position"].ShouldNotBeNull()
                            .GetValue<decimal>(),
                    ["WorkMilliseconds"] = work,
                });
            }
        });
    }

    /// <summary>Gets the trip of the gatherer, or null.</summary>
    internal static ForageTrip? Trip(FoundationSession session, string id)
    {
        return Works(session: session).Trips.SingleOrDefault(predicate: row => CampSafetyTests.Same(
                left: row.SurvivorId, right: id));
    }

    /// <summary>Reads the works section of the camp.</summary>
    internal static CampWorksState Works(FoundationSession session)
    {
        return CampSafetyTests.Root(session: session).Camp.Works;
    }

    /// <summary>Gets the foraging numbers of the configuration.</summary>
    internal static ForageSettings Foraging(FoundationSession session)
    {
        return session.Definitions.Camp.Buildings.Foraging;
    }

    /// <summary>Gets the public row of a building of the works section.</summary>
    internal static WorksRow Row(FoundationSession session, string id)
    {
        return CampWorksRows.Rows(root: CampSafetyTests.Root(session: session)).Single(predicate: row =>
                CampSafetyTests.Same(left: row.Id, right: id));
    }

    /// <summary>Sends one command of the workshop panel, without a player that of the local one.</summary>
    internal static (CampActionStatus status, bool replayed) Send(FoundationSession session, long sequence,
            string kind, string request, ItemActionController? controller = null)
    {
        using var body = JsonDocument.Parse(json: request);
        return RunCampActions.Submit(session: session, controller: controller ?? SurvivorsMeleeTests.Control(),
                sequence: sequence, kind: kind, request: body.RootElement);
    }

    /// <summary>Clicks on a product of the workshop.</summary>
    internal static (CampActionStatus status, bool replayed) Craft(FoundationSession session, long sequence,
            string product, ItemActionController? controller = null)
    {
        return Send(session: session, sequence: sequence, kind: "camp-craft", request: JsonSerializer.Serialize(
                value: new
                {
                    Site = Workshop,
                    Product = product,
                }), controller: controller);
    }

    /// <summary>
    /// Adds a survivor without clothes, bags and things: nothing fits into its pack, because it has none.
    /// </summary>
    internal static string Bare(FoundationSession session, string role)
    {
        CampRecruitTests.Grow(session: session, count: 1, role: role);
        string id = session.Population.Ordinary().Select(selector: row => row.Id)
                .Order(comparer: StringComparer.Ordinal).Last();
        session.Inventory.CarriedBy(survivorId: id).ShouldBeEmpty();
        return id;
    }

    /// <summary>
    /// Puts a hostile 10 u left of the stash, so that the way to the stash is not safe. The people of these ids stand
    /// at 12 u on the other side, where it does not frighten them.
    /// </summary>
    internal static void CloseTheWay(FoundationSession session, params string[] ids)
    {
        foreach (string id in ids)
        {
            CampReservesTests.Place(session: session, survivorId: id, x: 12_000);
        }

        CampSafetyTests.Threat(session: session, id: "zombie", x: -10_000);
    }

    /// <summary>Takes one item out of the run, as if a player had taken it.</summary>
    internal static void Remove(FoundationSession session, long itemId)
    {
        session.Inventory.Find(itemId: itemId).ShouldNotBeNull();
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [.. inventory.Items.Where(
                predicate: item => item.Id != itemId)])).ShouldBeTrue();
    }

    /// <summary>
    /// Makes the survivor a melee warrior with a club of the stash in its hand. <see cref="CampCrew.Employ"/> cannot do
    /// this, because a warrior needs only one of the weapons of its job.
    /// </summary>
    internal static void Guard(FoundationSession session, string id)
    {
        CampReservesTests.Place(session: session, survivorId: id, x: CampSafetyTests.Position(session: session,
                id: id), role: "melee-warrior");
        _ = CampCrew.Give(session: session, survivorId: id, item: Club);
    }

    /// <summary>Lets the zombies destroy a building of the camp.</summary>
    internal static void Fall(FoundationSession session, string id)
    {
        RunWorld world = CampSafetyTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: [.. world.Defenses.Select(selector: row =>
                CampSafetyTests.Same(left: row.Id, right: id) ? row with { Living = false, Health = 0 } : row)]))
                .ShouldBeTrue();
    }

    /// <summary>Gets the item of the definition in a hand of the survivor.</summary>
    internal static InventoryItem Held(FoundationSession session, string id, string definition)
    {
        return session.Inventory.CarriedBy(survivorId: id).Single(predicate: item => CampSafetyTests.Same(
                left: item.DefinitionId, right: definition) && RunCombatRefill.InHand(item: item));
    }

    private static void Rewrite(FoundationSession session, string name, JsonObject row)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            JsonArray rows = CampSeamTests.Rows(root: root, section: "Works", name: name);
            rows.Clear();
            rows.Add(item: row);
        });
    }
}
