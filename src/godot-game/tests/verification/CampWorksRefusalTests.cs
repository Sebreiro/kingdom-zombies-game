using System;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;
using static KingdomZombies.Verification.Tests.CampWorksites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks which saved works section is refused (specification 11.2): one that the game cannot write under any
/// configuration. The error names the problem, and the run that should take the document stays as it is.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWorksRefusalTests
{
    /// <summary>
    /// A document without the works section, or without one member of it or of one of its rows, is refused.
    /// </summary>
    [Fact]
    public void Restore_MissingMember_IsRefused()
    {
        FoundationSession session = CampWorksSnapshotTests.Busy();
        CampSafetyTests.Seed(session: session, edit: root => Section(root: root)["Alarm"] = Rung(at: 10, quiet: 20));
        byte[] baseline = session.CaptureRunSnapshot();
        CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root =>
                _ = CampSeamTests.Camp(root: root).Remove(propertyName: "Works"));
        int members = 0;
        foreach ((string name, Func<JsonObject, JsonObject> find) in new (string, Func<JsonObject, JsonObject>)[]
        {
            ("Alarm Borrowers Stores Benches QueueMoves Trips ForageSeed ForageDraws", Section),
            ("RungAt QuietSince", root => Section(root: root)["Alarm"].ShouldNotBeNull().AsObject()),
            ("Id Wood WorkMilliseconds", StoreRow), ("SiteId Wood Queue Work Products", BenchRow),
            ("ProductId Quantity", root => BenchRow(root: root)["Products"].ShouldNotBeNull().AsArray()[0]
                    .ShouldNotBeNull().AsObject()),
            ("SurvivorId X WorkMilliseconds", TripRow),
        })
        {
            foreach (string member in name.Split(separator: ' '))
            {
                CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root =>
                        find(arg: root).Remove(propertyName: member).ShouldBeTrue(customMessage: member));
                members++;
            }
        }

        members.ShouldBe(expected: 23);
    }

    /// <summary>
    /// The alarm must have started inside the run, and the quiet time must lie between the ring and now. The borrowers
    /// are known, living people of the camp, each once and in the order of their ids.
    /// </summary>
    [Fact]
    public void Restore_ImpossibleAlarm_IsRefused()
    {
        FoundationSession session = WithTheDead();
        byte[] baseline = session.CaptureRunSnapshot();
        long now = CampSafetyTests.Root(session: session).ElapsedMilliseconds;
        foreach ((long rung, long? quiet) in new (long, long?)[]
                { (-1, null), (now + 1, null), (500, 499), (500, now + 1) })
        {
            Refuse(session: session, baseline: baseline, problem: "WORKS_ALARM", edit: root =>
                    Section(root: root)["Alarm"] = Rung(at: rung, quiet: quiet));
        }

        foreach (string[] ids in (string[][])
                [[""], [Fourth, Second], [Second, Second], ["survivor-77"], [Third], ["killer"]])
        {
            Refuse(session: session, baseline: baseline, problem: "WORKS_BORROWER", edit: root =>
                    Section(root: root)["Borrowers"] = Texts(texts: ids));
        }
    }

    /// <summary>
    /// A store belongs to a sawmill, is there once, is not empty and has numbers that some configuration can give.
    /// </summary>
    [Fact]
    public void Restore_ImpossibleStore_IsRefused()
    {
        FoundationSession session = CampWorksSnapshotTests.Busy();
        byte[] baseline = session.CaptureRunSnapshot();
        foreach ((string id, long wood, long work) in new[]
        {
            (Workshop, 1L, 0L), ("right.sawmill.9", 1, 0), (Sawmill, -1, 5), (Sawmill, 10_001, 0), (Sawmill, 1, -1),
            (Sawmill, 1, 600_000), (Sawmill, 0, 0),
        })
        {
            Refuse(session: session, baseline: baseline, problem: "SAWMILL_STORE", edit: root =>
                    (StoreRow(root: root)["Id"], StoreRow(root: root)["Wood"], StoreRow(root: root)["WorkMilliseconds"])
                            = (id, wood, work));
        }

        Refuse(session: session, baseline: baseline, problem: "SAWMILL_STORE", edit: root =>
                Twice(root: root, name: "Stores"));
    }

    /// <summary>
    /// A bench belongs to a workshop, is there once and is not empty. Its products have recipes, its queue is not
    /// longer than any configuration allows, and there is work only on a product. The counter of the queues lies from
    /// 0 to the number before its end.
    /// </summary>
    [Fact]
    public void Restore_ImpossibleBench_IsRefused()
    {
        FoundationSession session = CampWorksSnapshotTests.Busy();
        byte[] baseline = session.CaptureRunSnapshot();
        string[] full = [.. Enumerable.Repeat(element: Axe, count: 33)];
        foreach ((string about, Action<JsonObject> edit) in new (string, Action<JsonObject>)[]
        {
            ("site", bench => bench["SiteId"] = Sawmill), ("wood below 0", bench => bench["Wood"] = -1),
            ("wood", bench => bench["Wood"] = 10_001), ("long queue", bench => bench["Queue"] = Texts(texts: full)),
            ("unknown product", bench => bench["Queue"] = Texts(texts: [Axe, "IT-99"])),
            ("no recipe", bench => bench["Queue"] = Texts(texts: [Wood])),
            ("work without a queue", bench => bench["Queue"] = Texts()), ("work below 0", bench => bench["Work"] = -1),
            ("work", bench => bench["Work"] = 600_000),
            ("product without a recipe", bench => bench["Products"] = Made(product: Scraps, quantity: 1)),
            ("no item", bench => bench["Products"] = Made(product: Axe, quantity: 0)),
            ("items below 0", bench => bench["Products"] = Made(product: Axe, quantity: -1)),
            ("too many items", bench => bench["Products"] = Made(product: Axe, quantity: 10_001)),
            ("empty", bench => (bench["Wood"], bench["Work"], bench["Queue"], bench["Products"])
                    = (0, 0, Texts(), Texts())),
        })
        {
            about.ShouldNotBeEmpty();
            Refuse(session: session, baseline: baseline, problem: "WORKSHOP_BENCH", edit: root =>
                    edit(obj: BenchRow(root: root)));
        }

        Refuse(session: session, baseline: baseline, problem: "WORKSHOP_BENCH", edit: root =>
                Twice(root: root, name: "Benches"));
        foreach (int moves in (int[])[-1, CampWorksState.QueueMovesEnd])
        {
            Refuse(session: session, baseline: baseline, problem: "WORKSHOP_BENCH", edit: root =>
                    Section(root: root)["QueueMoves"] = moves);
        }
    }

    /// <summary>
    /// The numbers on the limits are taken: a store and a bench of 10,000 wood, work one millisecond below the longest
    /// time, 32 products in the queue, and an alarm that started this moment.
    /// </summary>
    [Fact]
    public void Restore_NumbersOnTheLimits_AreTaken()
    {
        FoundationSession session = CampWorksSnapshotTests.Busy();
        long now = CampSafetyTests.Root(session: session).ElapsedMilliseconds;
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            (StoreRow(root: root)["Wood"], StoreRow(root: root)["WorkMilliseconds"]) = (10_000, 599_999);
            (BenchRow(root: root)["Wood"], BenchRow(root: root)["Work"]) = (10_000, 599_999);
            BenchRow(root: root)["Queue"] = Texts(texts: [.. Enumerable.Repeat(element: Axe, count: 32)]);
            BenchRow(root: root)["Products"] = Made(product: Arrows, quantity: 10_000);
            TripRow(root: root)["WorkMilliseconds"] = 599_999;
            Section(root: root)["QueueMoves"] = CampWorksState.QueueMovesEnd - 1;
            Section(root: root)["Alarm"] = Rung(at: now, quiet: now);
        });
        Stored(session: session).ShouldBe(expected: (10_000, 599_999));
        Bench(session: session).Queue.Length.ShouldBe(expected: 32);
        Finished(session: session).ShouldBe(expected: [(Arrows, 10_000)]);
        Alarmed(session: session).ShouldBeTrue();
    }

    /// <summary>
    /// Nobody is inside a building without a record at stage 1 that names it and fits the building, and nobody is
    /// inside a building that does not stand.
    /// </summary>
    [Fact]
    public void Restore_ImpossibleStayInside_IsRefused()
    {
        FoundationSession session = CampWorksSnapshotTests.Busy();
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (Action<JsonObject> edit in (Action<JsonObject>[])
        [
            root => CampSafetyTests.Survivor(root: root, id: Second)["InsideId"] = Main,
            root => CampSafetyTests.Survivor(root: root, id: Sixth)["InsideId"] = Sawmill,
            root => CampSafetyTests.Survivor(root: root, id: Owner)["InsideId"] = Main,
            root => Activity(root: root, id: Second)["Stage"] = 0,
            root => Activity(root: root, id: Second)["Stage"] = SawDuty.NoRoomStage,
            root => Activity(root: root, id: Second)["Kind"] = (int)CampActivityKind.Building,
            root => (Activity(root: root, id: Second)["Kind"], Activity(root: root, id: Second)["TargetId"])
                    = ((int)CampActivityKind.Sheltering, Main),
            root =>
            {
                JsonNode body = root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray().Single(
                        predicate: row => CampSafetyTests.Same(left: row.ShouldNotBeNull()["Id"].ShouldNotBeNull()
                                .GetValue<string>(), right: Sawmill)).ShouldNotBeNull();
                (body["Living"], body["Health"]) = (false, 0);
            },
        ])
        {
            Refuse(session: session, baseline: baseline, problem: "INSIDE", edit: edit);
        }
    }

    /// <summary>
    /// At night a zombie near the door may keep a lumberjack inside the sawmill, and the distance is a number of today,
    /// so a restore does not ask for the zombie. Without one the lumberjack comes out at the first step, unharmed, and
    /// goes to bed. The record of the saw lets nobody into another building, also at night.
    /// </summary>
    [Fact]
    public void Restore_InsideTheSawmillAtNight_ComesOutWithoutAZombie()
    {
        FoundationSession session = Yard();
        CampRepairTests.Completed(session: session, id: Main, tier: 1);
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampSafetyTests.StepTo(session: session, elapsed: Dusk);
        CampCrew.Employ(session: session, role: "lumberjack", ids: Second);
        Sleep(session: session, ids: Second);
        Doing(session: session, id: Second).ShouldBe(expected: (CampActivityKind.Sheltering, Main, 1));
        Refuse(session: session, baseline: session.CaptureRunSnapshot(), problem: "INSIDE", edit: root =>
                Activity(root: root, id: Second)["Kind"] = (int)CampActivityKind.Sawing);
        Refuse(session: session, baseline: session.CaptureRunSnapshot(), problem: "INSIDE", edit: root =>
                (Activity(root: root, id: Second)["Kind"], Activity(root: root, id: Second)["TargetId"])
                        = ((int)CampActivityKind.Sawing, Sawmill));
        CampReservesTests.Place(session: session, survivorId: Second, x: 13_000);
        Record(session: session, id: Second, kind: CampActivityKind.Sawing, target: Sawmill, stage: 1);
        RunPublication outside = CampSafetyTests.Root(session: session);
        CampShelter.Settle(population: outside.Population, camp: outside.Camp, inventory: outside.Inventory,
                world: outside.World, definitions: outside.Definitions).ShouldBeSameAs(expected: outside.Population,
                        customMessage: "at night the record of the saw lets nobody in");
        CampSafetyTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: Second)["InsideId"] = Sawmill);
        Inside(session: session, id: Second).ShouldBe(expected: Sawmill);
        CampHuntTests.Stepped(session: session);
        Inside(session: session, id: Second).ShouldBeNull();
        SurvivorsMeleeTests.Survivor(session: session, id: Second).Health.ShouldBe(expected: 100);
        Sleep(session: session, ids: Second);
        Inside(session: session, id: Second).ShouldBe(expected: Main);
    }

    /// <summary>
    /// A guard, a dead person and a zombie are never inside a building. The guard and the dead person have the same
    /// record in the document that lets a lumberjack in.
    /// </summary>
    [Fact]
    public void Restore_GuardDeadOrZombieInside_IsRefused()
    {
        FoundationSession session = CampWorksSnapshotTests.Busy();
        Refuse(session: session, baseline: session.CaptureRunSnapshot(), problem: "INSIDE", edit: root =>
                CampSafetyTests.Survivor(root: root, id: Second)["Role"] = "melee-warrior");
        session = WithTheDead();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        byte[] baseline = session.CaptureRunSnapshot();
        Refuse(session: session, baseline: baseline, problem: "INSIDE", edit: root =>
        {
            CampSafetyTests.Survivor(root: root, id: Third)["InsideId"] = Sawmill;
            JsonArray rows = CampSafetyTests.Activities(root: root);
            foreach (JsonNode? old in rows.Where(predicate: row => CampSafetyTests.Same(left: row.ShouldNotBeNull()[
                    "SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: Third)).ToArray())
            {
                _ = rows.Remove(item: old);
            }

            JsonNode record = CampSafetyTests.ActivityRow(id: Third, kind: CampActivityKind.Sawing, target: Sawmill,
                    cargo: []);
            record["Stage"] = 1;
            rows.Add(item: record);
        });
        Refuse(session: session, baseline: baseline, problem: "INSIDE", edit: root =>
                CampSafetyTests.Survivor(root: root, id: "killer")["InsideId"] = Main);
    }

    /// <summary>
    /// The draw counter stays in its range. A trip belongs to one known, living person of the camp, has a place in the
    /// range of the map and a time that some configuration can give.
    /// </summary>
    [Fact]
    public void Restore_ImpossibleForaging_IsRefused()
    {
        FoundationSession session = CampWorksSnapshotTests.Busy();
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (long draws in (long[])[-1, 1_000_000_000_001])
        {
            Refuse(session: session, baseline: baseline, problem: "FORAGE_RANDOM", edit: root =>
                    Section(root: root)["ForageDraws"] = draws);
        }

        foreach ((string member, JsonNode value) in new (string, JsonNode)[]
        {
            ("SurvivorId", "survivor-77"), ("SurvivorId", ""), ("X", 1_000_000_001), ("X", -1_000_000_001),
            ("WorkMilliseconds", -1), ("WorkMilliseconds", 600_000),
        })
        {
            Refuse(session: session, baseline: baseline, problem: "FORAGE_TRIP", edit: root =>
                    TripRow(root: root)[member] = value.DeepClone());
        }

        Refuse(session: session, baseline: baseline, problem: "FORAGE_TRIP", edit: root =>
                Twice(root: root, name: "Trips"));
        session = WithTheDead();
        Searching(session: session, work: 0, draws: 0, ids: Second);
        baseline = session.CaptureRunSnapshot();
        foreach (string id in (string[])[Third, "killer"])
        {
            Refuse(session: session, baseline: baseline, problem: "FORAGE_TRIP", edit: root =>
                    TripRow(root: root)["SurvivorId"] = id);
        }
    }

    /// <summary>A camp in which the zombie "killer" just killed survivor-03, far from the others.</summary>
    private static FoundationSession WithTheDead()
    {
        FoundationSession session = Camp();
        CampHuntTests.Stepped(session: session);
        CampReservesTests.Place(session: session, survivorId: Third, x: 40_000);
        CampSafetyTests.Threat(session: session, id: "killer", x: 40_500);
        session.TryUpdateVitals(survivorId: Third, health: 1, stamina: 100).ShouldBeTrue();
        DamageHit hit = session.AttackUncontrolled(survivorId: "killer", sequence: 1).Hits.Single();
        (hit.TargetId, hit.Lethal).ShouldBe(expected: (Third, true));
        return session;
    }

    private static void Refuse(FoundationSession session, byte[] baseline, string problem, Action<JsonObject> edit)
    {
        CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: edit,
                problem: "RUN_SNAPSHOT_CAMP_" + problem);
    }

    private static JsonObject Section(JsonObject root)
    {
        return CampSeamTests.Section(root: root, name: "Works");
    }

    private static JsonObject StoreRow(JsonObject root)
    {
        return Only(root: root, name: "Stores");
    }

    private static JsonObject BenchRow(JsonObject root)
    {
        return Only(root: root, name: "Benches");
    }

    private static JsonObject TripRow(JsonObject root)
    {
        return Only(root: root, name: "Trips");
    }

    private static JsonObject Only(JsonObject root, string name)
    {
        return CampSeamTests.Rows(root: root, section: "Works", name: name).Single().ShouldNotBeNull().AsObject();
    }

    private static void Twice(JsonObject root, string name)
    {
        CampSeamTests.Rows(root: root, section: "Works", name: name).Add(item: Only(root: root, name: name)
                .DeepClone());
    }

    private static JsonNode Activity(JsonObject root, string id)
    {
        return CampSafetyTests.Activities(root: root).Single(predicate: row => CampSafetyTests.Same(
                left: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: id))
                .ShouldNotBeNull();
    }

    private static JsonObject Rung(long at, long? quiet)
    {
        return new JsonObject
        {
            ["RungAt"] = at,
            ["QuietSince"] = quiet,
        };
    }

    private static JsonArray Made(string product, int quantity)
    {
        return new JsonArray(items: new JsonObject
        {
            ["ProductId"] = product,
            ["Quantity"] = quantity,
        });
    }

    private static JsonArray Texts(params string[] texts)
    {
        return new JsonArray(items: [.. texts.Select(selector: text => (JsonNode)text)]);
    }
}
