using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves finite camp plants and gathering (spec R05, AC-08): six plants at the opening dawn, one refill to the limit
/// per dawn, 3 s of a gatherer's own work per unit into its real carried storage, delivery to the stash, and the seven
/// R05 edges E026 to E032.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampGatherTests
{
    /// <summary>
    /// One gatherer walks to a berry plant, works 3 s, receives a real berry and delivers it. No plant has food left
    /// then, so its next work is foraging outside the nearer border.
    /// </summary>
    [Fact]
    public void GatherTracer_OneGatherer_CollectsAndDeliversOneBerry()
    {
        FoundationSession session = CampSafetyTests.Camp();
        Plants(session: session).ShouldBeEmpty();
        Resources(session: session).PlantDay.ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 0);
        Plants(session: session).ShouldBe(expected: _opening);
        Resources(session: session).PlantDay.ShouldBe(expected: 1);
        Gatherer(session: session, survivorId: Worker, x: 4000);
        Stocks(session: session, edits: Only(plantId: RightBerry, stock: 1));
        long next = session.Inventory.NextItemId;
        int stash = StashStock(session: session, food: Berry);
        Stepped(session: session, elapsed: 0);
        ExpectActivity(session: session, kind: "Gathering", target: RightBerry, intent: 1);
        Stepped(session: session, elapsed: 1000);
        CampSafetyTests.Position(session: session, id: Worker).ShouldBe(expected: 7000);
        CampSafetyTests.Activity(session: session).Stage.ShouldBe(expected: 1);
        ExpectActivity(session: session, kind: "Gathering", target: RightBerry, intent: 0);
        Stepped(session: session, elapsed: 2999);
        Carried(session: session, food: Berry).ShouldBe(expected: 0);
        Resources(session: session).Harvests.Single().WorkMilliseconds.ShouldBe(expected: 2999m);
        Stepped(session: session, elapsed: 1);
        InventoryItem berry = session.Inventory.Find(itemId: next).ShouldNotBeNull();
        (berry.DefinitionId, berry.Quantity).ShouldBe(expected: (Berry, 1));
        Carried(session: session, food: Berry).ShouldBe(expected: 1);
        CampSafetyTests.Activity(session: session).Cargo.ToArray().ShouldBe(expected: [next]);
        Stock(session: session, plantId: RightBerry).ShouldBe(expected: 0);
        Resources(session: session).Harvests.ShouldBeEmpty();
        ExpectActivity(session: session, kind: "Delivering", target: RunWorld.StashId, intent: -1);
        (StashStock(session: session, food: Berry), Carried(session: session, food: Berry))
                .ShouldBe(expected: (stash, 1));
        Stepped(session: session, elapsed: 1000);
        (CampSafetyTests.Position(session: session, id: Worker), StashStock(session: session, food: Berry))
                .ShouldBe(expected: (4000m, stash + 1));
        Carried(session: session, food: Berry).ShouldBe(expected: 0);
        CampSafetyTests.Activity(session: session).Cargo.ShouldBeEmpty();
        ExpectActivity(session: session, kind: "Idle", target: null, intent: 0);
        Stepped(session: session, elapsed: 1000);
        CampSafetyTests.Position(session: session, id: Worker).ShouldBe(expected: 4000);
        ExpectActivity(session: session, kind: "Foraging", target: null, intent: 1);
        StashStock(session: session, food: Berry).ShouldBe(expected: stash + 1);
        CampSafetyTests.Activity(session: session).Cargo.ShouldBeEmpty();
        Stock(session: session, plantId: RightBerry).ShouldBe(expected: 0);
    }

    /// <summary>Plant day, plants and harvest rows round-trip byte-identically; nulled harvests reject.</summary>
    [Fact]
    public void PlantState_CaptureRestore_KeepsPlantDayAndHarvests()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 1500);
        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession fresh = CampSafetyTests.Camp();
        fresh.TryRestoreRunSnapshot(data: captured, error: out string? error).ShouldBeTrue(customMessage: error);
        fresh.CaptureRunSnapshot().ShouldBe(expected: captured);
        CampResourcesState restored = Resources(session: fresh);
        CampResourcesState original = Resources(session: session);
        restored.Harvests.ToArray().ShouldBe(expected: [new CampHarvest(survivorId: Worker,
                plantId: RightBerry, workMilliseconds: 1500)]);
        restored.Harvests.ShouldBe(expected: original.Harvests);
        restored.PlantDay.ShouldBe(expected: original.PlantDay);
        restored.Plants.ShouldBe(expected: original.Plants);
        CampSafetyTests.Activity(session: fresh).Stage.ShouldBe(expected: 1);
        CampSeamTests.RejectEdit(session: fresh, baseline: captured, edit: root =>
                CampSeamTests.Section(root: root, name: "Resources")["Harvests"] = null);
    }

    /// <summary>A capture before the first Step restores plantless; its first Step grows the plants once.</summary>
    [Fact]
    public void PlantSeeding_RestoreBeforeFirstStep_SeedsOnce()
    {
        FoundationSession source = CampSafetyTests.Camp();
        (Resources(session: source).PlantDay, Resources(session: source).Plants.Length).ShouldBe(expected: (0, 0));
        FoundationSession fresh = Restored(data: source.CaptureRunSnapshot());
        Plants(session: fresh).ShouldBeEmpty();
        Resources(session: fresh).PlantDay.ShouldBe(expected: 0);
        fresh.Step(elapsedMilliseconds: 1000);
        Plants(session: fresh).ShouldBe(expected: _opening);
        Resources(session: fresh).PlantDay.ShouldBe(expected: 1);
        fresh.Step(elapsedMilliseconds: 1000);
        fresh.Step(elapsedMilliseconds: 5000);
        Plants(session: fresh).ShouldBe(expected: _opening);
        Resources(session: fresh).PlantDay.ShouldBe(expected: 1);
    }

    /// <summary>
    /// Forged plant days, plant sets, stocks and harvest rows reject and keep the publication; the stock and progress
    /// bounds are the configuration-independent ceilings (10 000 units, 600 000 ms; 07-32, AC-44).
    /// </summary>
    [Fact]
    public void PlantSnapshot_ForgedPlants_RejectAtomically()
    {
        FoundationSession session = Opened();
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: 60_000);
        byte[] baseline = session.CaptureRunSnapshot();
        (Action<JsonObject> edit, string problem)[] cases =
        [
            (root => Section(root: root)["PlantDay"] = -1, "PLANT_DAY"),
            (root => Section(root: root)["PlantDay"] = 2, "PLANT_DAY"),
            (root => PlantRows(root: root).RemoveAt(index: 0), "PLANT_SET"),
            (root => PlantRows(root: root).Add(item: JsonNode.Parse(
                    json: """{"Id":"right.berry.9","Food":"IT-08","X":60000,"Stock":8}""")), "PLANT_SET"),
            (root => PlantRow(root: root, id: "left.fruit.1")["Food"] = Berry, "PLANT_SET"),
            (root => PlantRow(root: root, id: RightBerry)["X"] = 10_001, "PLANT_SET"),
            (root => PlantRow(root: root, id: RightBerry)["Stock"] = 10_001, "PLANT_STOCK"),
            (root => HarvestRows(root: root).Add(item: HarvestRow(survivorId: Worker, plantId: "nowhere",
                    work: 1)), "PLANT_HARVEST"),
            (root => HarvestRows(root: root).Add(item: HarvestRow(survivorId: "survivor-99", plantId: RightBerry,
                    work: 1)), "PLANT_HARVEST"),
            (root => HarvestRows(root: root).Add(item: HarvestRow(survivorId: "hostile-1", plantId: RightBerry,
                    work: 1)), "PLANT_HARVEST"),
            (root =>
            {
                HarvestRows(root: root).Add(item: HarvestRow(survivorId: Worker, plantId: RightBerry, work: 1));
                HarvestRows(root: root).Add(item: HarvestRow(survivorId: Worker, plantId: LeftBerry, work: 1));
            }, "PLANT_HARVEST"),
            (root => HarvestRows(root: root).Add(item: HarvestRow(survivorId: Worker, plantId: RightBerry,
                    work: 0)), "PLANT_HARVEST"),
            (root => HarvestRows(root: root).Add(item: HarvestRow(survivorId: Worker, plantId: RightBerry,
                    work: -1)), "PLANT_HARVEST"),
            (root => HarvestRows(root: root).Add(item: HarvestRow(survivorId: Worker, plantId: RightBerry,
                    work: 600_000)), "PLANT_HARVEST"),
        ];
        foreach ((Action<JsonObject> edit, string problem) in cases)
        {
            CampWildlifeTests.Reject(session: session, baseline: baseline, edit: edit)
                    .ShouldBe(expected: "RUN_SNAPSHOT_CAMP_" + problem);
        }

        HarvestRowsAccept(session: session, baseline: baseline);
    }

    /// <summary>E026: the 3 000 ms boundary, a last unit, the dawn refill and the last carried room.</summary>
    [Fact]
    public void Phase07_E026_CollectionStockAndRefillBoundaries()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 0);
        long next = session.Inventory.NextItemId;
        session.Step(elapsedMilliseconds: 2999);
        Carried(session: session, food: Berry).ShouldBe(expected: 0);
        Resources(session: session).Harvests.ToArray().ShouldBe(expected: [new CampHarvest(
                survivorId: Worker, plantId: RightBerry, workMilliseconds: 2999)]);
        session.Step(elapsedMilliseconds: 1);
        InventoryItem berry = session.Inventory.Find(itemId: next).ShouldNotBeNull();
        (berry.DefinitionId, berry.Quantity, Carried(session: session, food: Berry)).ShouldBe(expected: (Berry, 1, 1));
        Stock(session: session, plantId: RightBerry).ShouldBe(expected: 7);
        Resources(session: session).Harvests.ShouldBeEmpty();
        LastUnitLeavesTheStockAtZero();
        DawnRefillsToTheLimit();
        LastCarriedRoomFillsTheStack();
    }

    /// <summary>E030: exact decimal work over any Step shape, configured times and the nightfall split.</summary>
    [Fact]
    public void Phase07_E030_WorkAccruesExactly()
    {
        foreach ((int count, long step) in new[] { (1, 3000L), (3, 1000L), (6, 500L), (100, 30L) })
        {
            FoundationSession session = Opened();
            Gatherer(session: session, survivorId: Worker, x: 10_000);
            Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 0);
            for (int index = 0; index < count; index++)
            {
                session.Step(elapsedMilliseconds: step);
            }

            (Carried(session: session, food: Berry), Stock(session: session, plantId: RightBerry))
                    .ShouldBe(expected: (1, 7), customMessage: count.ToString(provider: CultureInfo.InvariantCulture));
            Resources(session: session).Harvests.ShouldBeEmpty();
        }

        FoundationSession slow = PerItem(seconds: "2.5");
        slow.Step(elapsedMilliseconds: 7500);
        (Carried(session: slow, food: Berry), Stock(session: slow, plantId: RightBerry)).ShouldBe(expected: (3, 5));
        Resources(session: slow).Harvests.ShouldBeEmpty();
        FoundationSession fast = PerItem(seconds: "0.0015");
        fast.Step(elapsedMilliseconds: 2);
        Carried(session: fast, food: Berry).ShouldBe(expected: 1);
        Resources(session: fast).Harvests.Single().WorkMilliseconds.ShouldBe(expected: 0.5m);
        fast.Step(elapsedMilliseconds: 1);
        Carried(session: fast, food: Berry).ShouldBe(expected: 2);
        Resources(session: fast).Harvests.ShouldBeEmpty();
        NightfallSplitsExteriorWork();
    }

    /// <summary>E031: Step(0), publishing, restore, refills and danger never repeat or lose an effect.</summary>
    [Fact]
    public void Phase07_E031_RefillAndCollectionApplyOnce()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 1500);
        CampResourcesState before = Resources(session: session);
        RunInventory inventory = session.Inventory;
        session.Step(elapsedMilliseconds: 0);
        session.TryUpdateVitals(survivorId: CampSafetyTests.Owner, health: 90, stamina: 100).ShouldBeTrue();
        Resources(session: session).Plants.ShouldBe(expected: before.Plants);
        Resources(session: session).Harvests.ShouldBe(expected: before.Harvests);
        CampSafetyTests.Activity(session: session).Cargo.ShouldBeEmpty();
        session.Inventory.NextItemId.ShouldBe(expected: inventory.NextItemId);
        session.Inventory.Items.Select(selector: item => (item.Id, item.Quantity)).ShouldBe(
                expected: inventory.Items.Select(selector: item => (item.Id, item.Quantity)));
        RestoredTwinCollectsAlike();
        OutstandingRefillIsNeverLost();
        DangerDiscardsProgress();
    }

    /// <summary>E027: collection touches only the worked plant and own storage; reach and refills are exact.</summary>
    [Fact]
    public void Phase07_E027_NeighbouringPlantsAndReachStayDistinct()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        Gatherer(session: session, survivorId: Third, x: 16_000);
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 0);
        Working(session: session, survivorId: Third, plantId: RightFruit, workMilliseconds: 0);
        RunInventory before = session.Inventory;
        session.Step(elapsedMilliseconds: 3000);
        (Carried(session: session, food: Berry), Carried(session: session, food: Fruit)).ShouldBe(expected: (1, 0));
        (Carried(session: session, food: Berry, survivorId: Third), Carried(session: session, food: Fruit,
                survivorId: Third)).ShouldBe(expected: (0, 1));
        Plants(session: session).ShouldBe(expected: [.. _opening.Select(selector: row => row.id is RightBerry
                or RightFruit ? row with { stock = row.stock - 1 } : row)]);
        Untouched(before: before, after: session.Inventory, gatherers: [Worker, Third]);
        int berries = StashStock(session: session, food: Berry);
        int fruit = StashStock(session: session, food: Fruit);
        Barren(session: session);
        for (int step = 0; step < 8; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        (StashStock(session: session, food: Berry), StashStock(session: session, food: Fruit))
                .ShouldBe(expected: (berries + 1, fruit + 1));
        (Carried(session: session, food: Berry), Carried(session: session, food: Fruit, survivorId: Third))
                .ShouldBe(expected: (0, 0));
        ReachIsInclusive();
        FoundationSession dawn = Opened();
        dawn.Step(elapsedMilliseconds: 899_000);
        Stocks(session: dawn, edits: new Dictionary<string, int>(comparer: StringComparer.Ordinal)
        {
            [RightBerry] = 3,
            [RightFruit] = 2,
        });
        dawn.Step(elapsedMilliseconds: 1000);
        (Stock(session: dawn, plantId: RightBerry), Stock(session: dawn, plantId: RightFruit))
                .ShouldBe(expected: (8, 6));
    }

    /// <summary>E028: empty stock, storage and cargo produce nothing; plain sessions grow no plants.</summary>
    [Fact]
    public void Phase07_E028_EmptyStockAndStorageYieldNothing()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        Stocks(session: session, edits: new Dictionary<string, int>(comparer: StringComparer.Ordinal)
        {
            [RightBerry] = 0,
        });
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 0);
        long next = session.Inventory.NextItemId;
        session.Step(elapsedMilliseconds: 9000);
        session.Inventory.NextItemId.ShouldBe(expected: next);
        ExpectActivity(session: session, kind: "Gathering", target: RightFruit, intent: 1);
        EmptyPlantsEndTheTrip(cargo: true, kind: "Delivering");
        EmptyPlantsEndTheTrip(cargo: false, kind: "Idle");
        NoRoomMakesRoomFirst();
        EmptyDeliveryKeepsTheStash();
        FoundationSession full = Opened();
        full.Step(elapsedMilliseconds: 899_000);
        full.Step(elapsedMilliseconds: 1000);
        Plants(session: full).ShouldBe(expected: _opening);
        Resources(session: full).PlantDay.ShouldBe(expected: 2);
        PlainSessionsGrowNothing();
    }

    /// <summary>
    /// E029: the dawn refill precedes collection, which precedes decisions; ties and claims use IDs. A gatherer that is
    /// asked before dawn stops for the night with its berry, so it earns nothing from the time after it.
    /// </summary>
    [Fact]
    public void Phase07_E029_RefillPrecedesCollectionAndTiesUseIds()
    {
        FoundationSession across = Dawning();
        across.Step(elapsedMilliseconds: 2000);
        FoundationSession split = Dawning();
        split.Step(elapsedMilliseconds: 1000);
        split.Step(elapsedMilliseconds: 1000);
        foreach (FoundationSession session in new[] { across, split })
        {
            (Stock(session: session, plantId: RightBerry), Carried(session: session, food: Berry)).ShouldBe(
                    expected: (7, 1));
            Resources(session: session).Harvests.Single().WorkMilliseconds.ShouldBe(expected: 1500m);
        }

        Resources(session: across).Plants.ShouldBe(expected: Resources(session: split).Plants);
        Resources(session: across).Harvests.ShouldBe(expected: Resources(session: split).Harvests);
        across.Inventory.Items.ShouldBe(expected: split.Inventory.Items);
        FoundationSession early = Dawning();
        early.Step(elapsedMilliseconds: 500);
        (Stock(session: early, plantId: RightBerry), Carried(session: early, food: Berry)).ShouldBe(expected: (2, 1));
        Resources(session: early).Harvests.ShouldBeEmpty();
        ExpectActivity(session: early, kind: "Hauling", target: RunWorld.StashId, intent: -1);
        early.Step(elapsedMilliseconds: 1500);
        Stock(session: early, plantId: RightBerry).ShouldBe(expected: 8);
        Resources(session: early).Harvests.ShouldBeEmpty();
        FoundationSession tie = Opened();
        Gatherer(session: tie, survivorId: Worker, x: 0);
        tie.Step(elapsedMilliseconds: 0);
        ExpectActivity(session: tie, kind: "Gathering", target: LeftBerry, intent: -1);
        FoundationSession order = Opened();
        Gatherer(session: order, survivorId: Worker, x: 10_000);
        Gatherer(session: order, survivorId: Third, x: 10_000);
        Stocks(session: order, edits: new Dictionary<string, int>(comparer: StringComparer.Ordinal)
        {
            [RightBerry] = 1,
        });
        order.Step(elapsedMilliseconds: 0);
        ExpectActivity(session: order, kind: "Gathering", target: RightBerry, intent: 0);
        ExpectActivity(session: order, kind: "Gathering", target: RightFruit, intent: 1, survivorId: Third);
        DeliveryAscendsById();
    }

    /// <summary>E032: simultaneous completions, spreading claims and lease races never duplicate food.</summary>
    [Fact]
    public void Phase07_E032_ConcurrentGatherersCollectOnce()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        Gatherer(session: session, survivorId: Third, x: 10_000);
        Stocks(session: session, edits: new Dictionary<string, int>(comparer: StringComparer.Ordinal)
        {
            [RightBerry] = 1,
        });
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 2000);
        Working(session: session, survivorId: Third, plantId: RightBerry, workMilliseconds: 2000);
        session.Step(elapsedMilliseconds: 1000);
        (Carried(session: session, food: Berry), Carried(session: session, food: Berry, survivorId: Third))
                .ShouldBe(expected: (1, 0));
        Stock(session: session, plantId: RightBerry).ShouldBe(expected: 0);
        Resources(session: session).Harvests.ShouldBeEmpty();
        FoundationSession spread = Opened();
        Gatherer(session: spread, survivorId: Worker, x: 10_000);
        Gatherer(session: spread, survivorId: Third, x: 10_000);
        Gatherer(session: spread, survivorId: Fourth, x: 10_000);
        Stocks(session: spread, edits: new Dictionary<string, int>(comparer: StringComparer.Ordinal)
        {
            [RightBerry] = 2,
        });
        spread.Step(elapsedMilliseconds: 0);
        ExpectActivity(session: spread, kind: "Gathering", target: RightBerry, intent: 0);
        ExpectActivity(session: spread, kind: "Gathering", target: RightBerry, intent: 0, survivorId: Third);
        ExpectActivity(session: spread, kind: "Gathering", target: RightFruit, intent: 1, survivorId: Fourth);
        LeaseRace(work: 1000, collected: 0);
        LeaseRace(work: 2000, collected: 1);
    }

    /// <summary>
    /// AC-04 for real gathering: danger near a target and the night. At night a gatherer inside the camp takes the unit
    /// that is ready, brings what it carries to the stash and sleeps in the main building; it gathers again after dawn.
    /// </summary>
    [Fact]
    public void GatherPermit_RealGathering_FollowsNightAndDanger()
    {
        foreach ((long threat, string target, int intent) in new[]
                { (28_000L, LeftBerry, -1), (28_001L, RightFruit, 1) })
        {
            FoundationSession session = Opened();
            Gatherer(session: session, survivorId: Worker, x: 12_000);
            Stocks(session: session, edits: new Dictionary<string, int>(comparer: StringComparer.Ordinal)
            {
                [RightBerry] = 0,
            });
            CampSafetyTests.Threat(session: session, id: "hostile-1", x: threat);
            session.Step(elapsedMilliseconds: 0);
            ExpectActivity(session: session, kind: "Gathering", target: target, intent: intent);
        }

        FoundationSession night = Opened();
        night.Step(elapsedMilliseconds: 600_000);
        Gatherer(session: night, survivorId: Worker, x: 10_000);
        long cargo = night.Inventory.NextItemId;
        Place(session: night, food: Berry, quantity: 2).ShouldBeTrue();
        Idle(session: night, cargo: cargo);
        int stash = StashStock(session: night, food: Berry);
        night.Step(elapsedMilliseconds: 1000);
        ExpectActivity(session: night, kind: "Hauling", target: RunWorld.StashId, intent: -1);
        CampSafetyTests.Activity(session: night).Cargo.ToArray().ShouldBe(expected: [cargo]);
        CampHuntTests.Until(session: night, done: () => Asleep(session: night), limit: 10);
        (StashStock(session: night, food: Berry), Carried(session: night, food: Berry)).ShouldBe(
                expected: (stash + 2, 0));
        CampSafetyTests.StepTo(session: night, elapsed: 899_000);
        Asleep(session: night).ShouldBeTrue();
        night.Step(elapsedMilliseconds: 1000);
        CampSeamTests.Root(session: night).Camp.Clock.Night.ShouldBeFalse();
        CampSafetyTests.Find(root: CampSeamTests.Root(session: night), id: Worker).InsideId.ShouldBeNull();
        ExpectActivity(session: night, kind: "Idle", target: null, intent: 0);
        night.Step(elapsedMilliseconds: 1000);
        ExpectActivity(session: night, kind: "Gathering", target: RightBerry, intent: 1);
        FoundationSession interior = Opened();
        interior.Step(elapsedMilliseconds: 600_000);
        Gatherer(session: interior, survivorId: Worker, x: 10_000);
        Working(session: interior, survivorId: Worker, plantId: RightBerry, workMilliseconds: 0);
        stash = StashStock(session: interior, food: Berry);
        interior.Step(elapsedMilliseconds: 3000);
        (Carried(session: interior, food: Berry), Stock(session: interior, plantId: RightBerry))
                .ShouldBe(expected: (1, 7));
        ExpectActivity(session: interior, kind: "Hauling", target: RunWorld.StashId, intent: -1);
        CampHuntTests.Until(session: interior, done: () => Asleep(session: interior), limit: 10);
        CampSeamTests.Root(session: interior).Camp.Clock.Night.ShouldBeTrue();
        (StashStock(session: interior, food: Berry), Stock(session: interior, plantId: RightBerry))
                .ShouldBe(expected: (stash + 1, 7));
    }

    /// <summary>The gather duty never decides another duty's record and starts no new trip at night.</summary>
    [Fact]
    public void GatherOwnership_ForeignActivities_StayWithTheirOwners()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 4000);
        RunPublication root = CampSeamTests.Root(session: session);
        RunSurvivor survivor = CampSafetyTests.Find(root: root, id: Worker);
        foreach (CampActivityKind kind in new[]
                {
                    CampActivityKind.Hauling, CampActivityKind.Eating,
                    CampActivityKind.Returning, CampActivityKind.Fleeing,
                    CampActivityKind.Retreating,
                })
        {
            GatherDuty.Decide(context: Context(root: root, night: false), survivor: survivor,
                    activity: Record(kind: kind)).ShouldBeNull(customMessage: kind.ToString());
        }

        GatherDuty.Decide(context: Context(root: root, night: true), survivor: survivor,
                activity: Record(kind: CampActivityKind.Idle)).ShouldBeNull();
        CampPolicyContext daylight = Context(root: root, night: false);
        CampPolicyOutcome day = GatherDuty.Decide(context: daylight, survivor: survivor,
                activity: Record(kind: CampActivityKind.Idle)).ShouldNotBeNull();
        (day.Activity.Kind, day.Activity.TargetId, day.TargetX, day.ReachSubunits).ShouldBe(
                expected: (CampActivityKind.Gathering, RightBerry, (long?)10_000, 3000L));
        day.Candidate.ShouldBeSameAs(expected: daylight.Candidate);
    }

    /// <summary>Sets plant stocks through a snapshot edit; plants not named keep their stock.</summary>
    internal static void Stocks(FoundationSession session, Dictionary<string, int> edits)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            foreach (JsonNode? row in CampSeamTests.Rows(root: root, section: "Resources", name: "Plants"))
            {
                JsonObject plant = row.ShouldNotBeNull().AsObject();
                if (edits.TryGetValue(key: plant["Id"].ShouldNotBeNull().GetValue<string>(), value: out int stock))
                {
                    plant["Stock"] = stock;
                }
            }
        });
    }

    /// <summary>
    /// Empties every plant of an authored camp that already grew its plants, so a gatherer finds no open plant until
    /// the next dawn. By day such a gatherer goes foraging, so a test that needs an NPC which stays where it is takes
    /// the job of <see cref="CampEquipmentTests.Local"/> instead.
    /// </summary>
    internal static void Barren(FoundationSession session)
    {
        CampSeamTests.Root(session: session).Camp.Resources.Plants.Length.ShouldBe(expected: 6);
        Stocks(session: session, edits: _opening.ToDictionary(keySelector: row => row.id, elementSelector: _ => 0,
                comparer: StringComparer.Ordinal));
    }

    /// <summary>
    /// Makes the survivor a gatherer at x through a snapshot edit, gives it a three-unit food reserve (by default the
    /// IT-10 that no plant yields), and removes the stash body gear so no 07-15 upgrade at the stash claims it.
    /// </summary>
    internal static void Gatherer(FoundationSession session, string survivorId, decimal x, string reserve = Reserve)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: survivorId, x: x);
            CampSafetyTests.Survivor(root: root, id: survivorId)["Role"] = "gatherer";
            CampReservesTests.DropWalk(root: root, survivorId: survivorId);
        });
        session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.PlaceNewCarried(
                inventory: inventory, definitions: definitions, population: population, survivorId: survivorId,
                definitionId: reserve, quantity: 3)).ShouldBeTrue();
        CampRolesTests.NoUpgrades(session: session);
    }

    /// <summary>Gives every plant stock 0 except the named one.</summary>
    internal static Dictionary<string, int> Only(string plantId, int stock)
    {
        return _opening.ToDictionary(keySelector: row => row.id, elementSelector: row => CampSafetyTests.Same(
                left: row.id, right: plantId) ? stock : 0, comparer: StringComparer.Ordinal);
    }

    private const string Worker = CampSafetyTests.Worker;
    private const string Third = "survivor-03";
    private const string Fourth = "survivor-04";
    private const string FoodPath = "content/config/food-wildlife.json";
    private const string Berry = "IT-08";
    private const string Fruit = "IT-09";
    private const string Reserve = "IT-10";
    private const string Gloves = "IT-16";
    private const string LeftBerry = "left.berry.1";
    private const string RightBerry = "right.berry.1";
    private const string RightFruit = "right.fruit.1";

    private static readonly (string id, string food, long x, int stock)[] _opening =
    [
        ("left.berry.1", Berry, -10_000, 8), ("left.berry.2", Berry, -50_000, 8), ("left.fruit.1", Fruit, -16_000, 6),
        ("right.berry.1", Berry, 10_000, 8), ("right.berry.2", Berry, 50_000, 8), ("right.fruit.1", Fruit, 16_000, 6),
    ];

    /// <summary>Starts an authored camp and runs its opening Step, which grows the six plants.</summary>
    private static FoundationSession Opened()
    {
        FoundationSession session = CampSafetyTests.Camp();
        session.Step(elapsedMilliseconds: 0);
        return session;
    }

    /// <summary>Restores the snapshot into a fresh authored camp.</summary>
    private static FoundationSession Restored(byte[] data)
    {
        FoundationSession session = CampSafetyTests.Camp();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return session;
    }

    /// <summary>
    /// Opens an authored camp whose food-wildlife.json sets secondsPerItem, with a gatherer working right.berry.1 from
    /// no progress.
    /// </summary>
    private static FoundationSession PerItem(string seconds)
    {
        RunDefinitions definitions = CampWildlifeTests.Configured(edits: [(FoodPath, "\"secondsPerItem\": 3,",
                "\"secondsPerItem\": " + seconds + ",")]);
        FoundationSession session = CampWildlifeTests.Authored(definitions: definitions);
        session.Step(elapsedMilliseconds: 0);
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 0);
        return session;
    }

    /// <summary>A valid harvest row restores and round-trips, so each forged row fails for its fault.</summary>
    private static void HarvestRowsAccept(FoundationSession session, byte[] baseline)
    {
        JsonObject root = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        HarvestRows(root: root).Add(item: HarvestRow(survivorId: Worker, plantId: RightBerry, work: 2999.5m));
        byte[] data = Encoding.UTF8.GetBytes(s: root.ToJsonString());
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        session.CaptureRunSnapshot().ShouldBe(expected: data);
    }

    /// <summary>E026: a plant at stock 1 yields one unit and then stays at 0, minting nothing more.</summary>
    private static void LastUnitLeavesTheStockAtZero()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        Stocks(session: session, edits: Only(plantId: RightBerry, stock: 1));
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 0);
        long next = session.Inventory.NextItemId;
        int stash = StashStock(session: session, food: Berry);
        session.Step(elapsedMilliseconds: 30_000);
        (Carried(session: session, food: Berry), Stock(session: session, plantId: RightBerry)).ShouldBe(
                expected: (1, 0));
        for (int step = 0; step < 4; step++)
        {
            session.Step(elapsedMilliseconds: 3000);
            Stock(session: session, plantId: RightBerry).ShouldBe(expected: 0);
            session.Inventory.NextItemId.ShouldBe(expected: next + 1);
            (StashStock(session: session, food: Berry) + Carried(session: session, food: Berry))
                    .ShouldBe(expected: stash + 1);
        }
    }

    /// <summary>E026: the day-2 dawn refills edited plants to exactly 8 and 6, never more.</summary>
    private static void DawnRefillsToTheLimit()
    {
        FoundationSession session = Opened();
        session.Step(elapsedMilliseconds: 899_000);
        Stocks(session: session, edits: new Dictionary<string, int>(comparer: StringComparer.Ordinal)
        {
            [LeftBerry] = 0,
            [RightBerry] = 7,
            ["left.fruit.1"] = 0,
            [RightFruit] = 5,
        });
        session.Step(elapsedMilliseconds: 1000);
        Plants(session: session).ShouldBe(expected: _opening);
        Resources(session: session).PlantDay.ShouldBe(expected: 2);
    }

    /// <summary>
    /// E026: the last carried room tops the 9-unit cargo stack up to 10; the next unit fails, stock kept. The stack is
    /// already cargo of the trip, because collection tops up only cargo stacks (07-29 1B-WR-01).
    /// </summary>
    private static void LastCarriedRoomFillsTheStack()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        long stack = session.Inventory.NextItemId;
        Place(session: session, food: Berry, quantity: 9).ShouldBeTrue();
        int fillers = 0;
        while (Place(session: session, food: Gloves, quantity: 1))
        {
            (++fillers).ShouldBeLessThan(expected: 64);
        }

        fillers.ShouldBeGreaterThan(expected: 0);
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 0, cargo: [stack]);
        long next = session.Inventory.NextItemId;
        session.Step(elapsedMilliseconds: 6000);
        session.Inventory.Find(itemId: stack).ShouldNotBeNull().Quantity.ShouldBe(expected: 10);
        session.Inventory.NextItemId.ShouldBe(expected: next);
        Stock(session: session, plantId: RightBerry).ShouldBe(expected: 7);
        Resources(session: session).Harvests.ShouldBeEmpty();
        ExpectActivity(session: session, kind: "Delivering", target: RunWorld.StashId, intent: -1);
        CampSafetyTests.Activity(session: session).Cargo.ToArray().ShouldBe(expected: [stack]);
    }

    /// <summary>
    /// E030: one Step from 599 000 to 601 000 credits an exterior gatherer only the 1 000 ms before nightfall and an
    /// interior twin the full 2 000 ms; the exterior one retreats at 600 000 with its fruit, and the interior one
    /// brings its berry to the stash before it goes to sleep.
    /// </summary>
    private static void NightfallSplitsExteriorWork()
    {
        FoundationSession session = Opened();
        session.Step(elapsedMilliseconds: 599_000);
        Gatherer(session: session, survivorId: Worker, x: 16_000);
        Gatherer(session: session, survivorId: Third, x: 10_000);
        CampSafetyTests.AtFire(session: session);
        Working(session: session, survivorId: Worker, plantId: RightFruit, workMilliseconds: 2500);
        Working(session: session, survivorId: Third, plantId: RightBerry, workMilliseconds: 2500);
        long next = session.Inventory.NextItemId;
        session.Step(elapsedMilliseconds: 2000);
        (Carried(session: session, food: Fruit), Carried(session: session, food: Berry, survivorId: Third))
                .ShouldBe(expected: (1, 1));
        Resources(session: session).Harvests.Select(selector: row => (row.SurvivorId, row.WorkMilliseconds))
                .ShouldBe(expected: [(Worker, 500m), (Third, 1500m)]);
        CampActivity exterior = CampSafetyTests.Activity(session: session);
        (exterior.Kind, exterior.Reason).ShouldBe(expected: (CampActivityKind.Retreating,
                (CampInterruption?)CampInterruption.Nightfall));
        exterior.Cargo.ToArray().ShouldBe(expected: [next]);
        session.Inventory.Find(itemId: next).ShouldNotBeNull().DefinitionId.ShouldBe(expected: Fruit);
        CampSafetyTests.ExpectInterruptions(session: session, kind: "InterruptedNightfall", at: 600_000,
                subjects: [Worker]);
        ExpectActivity(session: session, kind: "Hauling", target: RunWorld.StashId, intent: -1, survivorId: Third);
        session.Inventory.Items.ShouldAllBe(elementPredicate: item =>
                item.Quantity == decimal.Truncate(d: item.Quantity));
        Resources(session: session).Plants.Sum(selector: plant => plant.Stock)
                .ShouldBe(expected: 8 + 8 + 6 + 7 + 8 + 5);
    }

    /// <summary>E031: a mid-work capture restores byte-identically and collects as its twin.</summary>
    private static void RestoredTwinCollectsAlike()
    {
        FoundationSession twin = Opened();
        Gatherer(session: twin, survivorId: Worker, x: 10_000);
        Working(session: twin, survivorId: Worker, plantId: RightBerry, workMilliseconds: 1500);
        byte[] data = twin.CaptureRunSnapshot();
        FoundationSession restored = Restored(data: data);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        long next = twin.Inventory.NextItemId;
        foreach (long step in new[] { 1000L, 499L, 1L })
        {
            twin.Step(elapsedMilliseconds: step);
            restored.Step(elapsedMilliseconds: step);
            (Carried(session: restored, food: Berry), restored.Inventory.NextItemId).ShouldBe(
                    expected: (Carried(session: twin, food: Berry), twin.Inventory.NextItemId));
            restored.CaptureRunSnapshot().ShouldBe(expected: twin.CaptureRunSnapshot());
        }

        restored.Inventory.Find(itemId: next).ShouldNotBeNull().DefinitionId.ShouldBe(expected: Berry);
        CampSeamTests.Root(session: restored).ElapsedMilliseconds.ShouldBe(
                expected: CampSeamTests.Root(session: twin).ElapsedMilliseconds);
    }

    /// <summary>E031: a dropped refill ID is re-recorded without a refill unless PlantDay is behind.</summary>
    private static void OutstandingRefillIsNeverLost()
    {
        FoundationSession session = Opened();
        session.Step(elapsedMilliseconds: 900_000);
        Resources(session: session).PlantDay.ShouldBe(expected: 2);
        Stocks(session: session, edits: new Dictionary<string, int>(comparer: StringComparer.Ordinal)
        {
            [RightBerry] = 6,
        });
        byte[] baseline = session.CaptureRunSnapshot();
        string refill = RunCampClock.DawnEventId(day: 2, dawnEvent: "refill-plants");
        FoundationSession dropped = Restored(data: Edited(baseline: baseline, edit: root => Unprocess(root: root,
                id: refill)));
        Stock(session: dropped, plantId: RightBerry).ShouldBe(expected: 6);
        dropped.Step(elapsedMilliseconds: 1000);
        CampSeamTests.Root(session: dropped).Camp.Clock.Processed.ShouldContain(expected: refill,
                comparer: StringComparer.Ordinal);
        Stock(session: dropped, plantId: RightBerry).ShouldBe(expected: 6);
        FoundationSession behind = Restored(data: Edited(baseline: baseline, edit: root =>
        {
            Unprocess(root: root, id: refill);
            Section(root: root)["PlantDay"] = 1;
        }));
        Stock(session: behind, plantId: RightBerry).ShouldBe(expected: 6);
        behind.Step(elapsedMilliseconds: 1000);
        (Stock(session: behind, plantId: RightBerry), Resources(session: behind).PlantDay).ShouldBe(expected: (8, 2));
        CampSeamTests.Root(session: behind).Camp.Clock.Processed.ShouldContain(expected: refill,
                comparer: StringComparer.Ordinal);
        Stocks(session: behind, edits: new Dictionary<string, int>(comparer: StringComparer.Ordinal)
        {
            [RightBerry] = 6,
        });
        behind.Step(elapsedMilliseconds: 1000);
        Stock(session: behind, plantId: RightBerry).ShouldBe(expected: 6);
    }

    /// <summary>E031: a stand-in within 12 u of the spot discards progress; the gatherer flees with cargo.</summary>
    private static void DangerDiscardsProgress()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        long carried = session.Inventory.NextItemId;
        Place(session: session, food: Berry, quantity: 2).ShouldBeTrue();
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 2000, cargo: [carried]);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: 22_000);
        long next = session.Inventory.NextItemId;
        session.Step(elapsedMilliseconds: 1000);
        (Carried(session: session, food: Berry), Stock(session: session, plantId: RightBerry)).ShouldBe(
                expected: (2, 8));
        session.Inventory.NextItemId.ShouldBe(expected: next);
        Resources(session: session).Harvests.ShouldBeEmpty();
        CampActivity fled = CampSafetyTests.Activity(session: session);
        fled.Kind.ShouldBe(expected: CampActivityKind.Fleeing);
        fled.Cargo.ToArray().ShouldBe(expected: [carried]);
        session.Inventory.Find(itemId: carried).ShouldNotBeNull().Quantity.ShouldBe(expected: 2);
        for (int step = 0; step < 2; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
            Resources(session: session).Harvests.ShouldBeEmpty();
        }
    }

    /// <summary>E027: a Stage-1 gatherer exactly 3 000 subunits away works; one 3 001 away walks closer.</summary>
    private static void ReachIsInclusive()
    {
        foreach ((decimal x, bool works) in new[] { (7000m, true), (6999m, false) })
        {
            FoundationSession session = Opened();
            Gatherer(session: session, survivorId: Worker, x: x);
            Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 0);
            session.Step(elapsedMilliseconds: 1000);
            Resources(session: session).Harvests.Select(selector: row => row.WorkMilliseconds)
                    .ShouldBe(expected: works ? [1000m] : []);
            CampSafetyTests.Intent(session: session, id: Worker).ShouldBe(expected: works ? 0 : 1);
            session.Step(elapsedMilliseconds: 1000);
            CampSafetyTests.Position(session: session, id: Worker).ShouldBe(expected: works ? x : x + 3000);
        }
    }

    /// <summary>
    /// E028: with every plant at 0 an exhausted gatherer delivers its cargo, or ends Idle holding none; nothing is
    /// minted. The one without cargo goes foraging in the next Step.
    /// </summary>
    private static void EmptyPlantsEndTheTrip(bool cargo, string kind)
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        long carried = session.Inventory.NextItemId;
        if (cargo)
        {
            Place(session: session, food: Berry, quantity: 1).ShouldBeTrue();
        }

        Barren(session: session);
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 0,
                cargo: cargo ? [carried] : []);
        long next = session.Inventory.NextItemId;
        session.Step(elapsedMilliseconds: 9000);
        session.Inventory.NextItemId.ShouldBe(expected: next);
        ExpectActivity(session: session, kind: kind, target: cargo ? RunWorld.StashId : null,
                intent: cargo ? -1 : 0);
        Plants(session: session).ShouldAllBe(elementPredicate: row => row.stock == 0);
        if (!cargo)
        {
            session.Step(elapsedMilliseconds: 1000);
            ExpectActivity(session: session, kind: "Foraging", target: null, intent: 1);
        }
    }

    /// <summary>
    /// E028: a gatherer whose pack is full of spare gloves cannot take plant food. It brings the gloves to the stash
    /// and gathers then; the plants keep their stock until it is there.
    /// </summary>
    private static void NoRoomMakesRoomFirst()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        while (Place(session: session, food: Gloves, quantity: 1))
        {
            session.Inventory.CarriedBy(survivorId: Worker).Length.ShouldBeLessThan(expected: 64);
        }

        long[] gloves = [.. session.Inventory.CarriedBy(survivorId: Worker).Where(predicate: item =>
                CampSafetyTests.Same(left: item.DefinitionId, right: Gloves)).Select(selector: item => item.Id)
                .Order()];
        int stash = StashStock(session: session, food: Gloves);
        session.Step(elapsedMilliseconds: 1000);
        ExpectActivity(session: session, kind: "Hauling", target: RunWorld.StashId, intent: -1);
        CampSafetyTests.Activity(session: session).Cargo.ToArray().ShouldBe(expected: gloves);
        CampHuntTests.Until(session: session, done: () => CampSafetyTests.Activity(session: session).Kind
                == CampActivityKind.Gathering, limit: 10);
        StashStock(session: session, food: Gloves).ShouldBe(expected: stash + gloves.Length);
        Carried(session: session, food: Gloves).ShouldBe(expected: 0);
        Plants(session: session).ShouldBe(expected: _opening);
    }

    /// <summary>E028: a Delivering gatherer with empty cargo at the stash leaves the stash unchanged.</summary>
    private static void EmptyDeliveryKeepsTheStash()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 2000);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            JsonArray activities = CampSafetyTests.Activities(root: root);
            Drop(rows: activities, survivorId: Worker);
            activities.Add(item: CampSafetyTests.ActivityRow(id: Worker,
                    kind: CampActivityKind.Delivering, target: RunWorld.StashId, cargo: []));
        });
        InventoryItem[] stash = Stash(session: session);
        session.Step(elapsedMilliseconds: 1000);
        Stash(session: session).ShouldBe(expected: stash);
        CampSafetyTests.Activity(session: session).Kind.ShouldNotBe(expected: CampActivityKind.Delivering);
    }

    /// <summary>E028: a plain session never grows plants, and a gatherer there never moves or mints.</summary>
    private static void PlainSessionsGrowNothing()
    {
        FoundationSession plain = SurvivorsInventoryTests.Start();
        CampSafetyTests.Seed(session: plain, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: Worker, x: 10_000);
            CampSafetyTests.Survivor(root: root, id: Worker)["Role"] = "gatherer";
        });
        long next = plain.Inventory.NextItemId;
        foreach (long step in new[] { 0L, 900_000L, 900_001L })
        {
            plain.Step(elapsedMilliseconds: step);
            Plants(session: plain).ShouldBeEmpty();
            Resources(session: plain).PlantDay.ShouldBe(expected: 0);
            CampSafetyTests.Position(session: plain, id: Worker).ShouldBe(expected: 10_000);
            plain.Inventory.NextItemId.ShouldBe(expected: next);
        }

        CampSeamTests.Root(session: plain).Camp.Clock.Day.ShouldBe(expected: 3);
    }

    /// <summary>
    /// E029: an authored camp without wildlife stepped to 899 000 ms with an interior gatherer at right.berry.1 holding
    /// 2 500 ms of work against stock 3.
    /// </summary>
    private static FoundationSession Dawning()
    {
        FoundationSession session = CampWildlifeTests.Authored(definitions: CampWildlifeTests.Configured(
                edits: CampWildlifeTests.Cap(cap: 0)));
        session.Step(elapsedMilliseconds: 899_000);
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        Stocks(session: session, edits: new Dictionary<string, int>(comparer: StringComparer.Ordinal)
        {
            [RightBerry] = 3,
        });
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: 2500);
        return session;
    }

    /// <summary>E029: delivery deposits cargo in ascending item ID, whatever order the cargo lists.</summary>
    private static void DeliveryAscendsById()
    {
        FoundationSession session = Opened();
        Gatherer(session: session, survivorId: Worker, x: 2000);
        long first = session.Inventory.NextItemId;
        Place(session: session, food: Berry, quantity: 10).ShouldBeTrue();
        long second = session.Inventory.NextItemId;
        Place(session: session, food: Berry, quantity: 1).ShouldBeTrue();
        session.TryEditInventory(edit: (inventory, _, _) => inventory.Find(itemId: first) is { } item
                ? inventory.WithItems(items: inventory.Items.Replace(oldValue: item,
                        newValue: item with { Quantity = 1 }))
                : null).ShouldBeTrue();
        session.TryEditInventory(edit: (inventory, _, _) => RunStash.RemoveFromStash(inventory: inventory,
                definitionId: Berry, quantity: 1)).ShouldBeTrue();
        int stash = StashStock(session: session, food: Berry);
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            JsonArray activities = CampSafetyTests.Activities(root: root);
            Drop(rows: activities, survivorId: Worker);
            activities.Add(item: CampSafetyTests.ActivityRow(id: Worker,
                    kind: CampActivityKind.Delivering, target: RunWorld.StashId, cargo: [second, first]));
        });
        session.Step(elapsedMilliseconds: 1000);
        StashStock(session: session, food: Berry).ShouldBe(expected: stash + 2);
        session.Inventory.Find(itemId: first).ShouldBeNull();
        InventoryItem kept = session.Inventory.Find(itemId: second).ShouldNotBeNull();
        (kept.Quantity, kept.Location is StashCell).ShouldBe(expected: (1, true));
    }

    /// <summary>
    /// E032: a Respawn lease of a working gatherer either precedes the completing Step (no credit, row dropped, cargo
    /// kept) or follows it (the unit stays carried); plant stock plus gathered units is conserved.
    /// </summary>
    private static void LeaseRace(decimal work, int collected)
    {
        FoundationSession session = CampSafetyTests.Small(count: 2);
        session.Step(elapsedMilliseconds: 1000);
        Gatherer(session: session, survivorId: Worker, x: 10_000);
        long cargo = session.Inventory.NextItemId;
        Place(session: session, food: Berry, quantity: 2).ShouldBeTrue();
        Working(session: session, survivorId: Worker, plantId: RightBerry, workMilliseconds: work, cargo: [cargo]);
        Respawn(session: session);
        CampSeamTests.Root(session: session).Population.FindLease(bindingId: "local").ShouldNotBeNull()
                .SurvivorId.ShouldBe(expected: Worker);
        (Carried(session: session, food: Berry), Stock(session: session, plantId: RightBerry))
                .ShouldBe(expected: (2 + collected, 8 - collected));
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 3000);
        (Carried(session: session, food: Berry), Stock(session: session, plantId: RightBerry))
                .ShouldBe(expected: (2 + collected, 8 - collected));
        Resources(session: session).Harvests.ShouldBeEmpty();
        CampSafetyTests.Activity(session: session).Cargo.ShouldContain(expected: cargo);
    }

    /// <summary>Kills the local player's survivor and assigns its Respawn to survivor-02, the only candidate.</summary>
    private static void Respawn(FoundationSession session)
    {
        RunSurvivor owner = CampSafetyTests.Find(root: CampSeamTests.Root(session: session),
                id: CampSafetyTests.Owner);
        CampSafetyTests.Threat(session: session, id: "killer", x: owner.PositionSubunitsExact + 500);
        session.TryUpdateVitals(survivorId: CampSafetyTests.Owner, health: 1, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        SuccessionView view = session.ReadSuccession(bindingId: "local").ShouldNotBeNull();
        var request = new SuccessionRequest(sessionId: "safety", bindingId: "local",
                deathGeneration: view.DeathGeneration.GetValueOrDefault(), sequence: 1);
        session.RequestRespawns(requests: [request]).Single().Status.ShouldBe(expected: SuccessionStatus.Assigned);
    }

    /// <summary>Seeds an Idle record holding the cargo item for the worker.</summary>
    private static void Idle(FoundationSession session, long cargo)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            JsonArray activities = CampSafetyTests.Activities(root: root);
            Drop(rows: activities, survivorId: Worker);
            activities.Add(item: CampSafetyTests.ActivityRow(id: Worker, kind: CampActivityKind.Idle,
                    target: null, cargo: [cargo]));
        });
    }

    /// <summary>Is true while the worker sleeps inside the main building.</summary>
    private static bool Asleep(FoundationSession session)
    {
        CampActivity activity = CampSafetyTests.Activity(session: session);
        string? inside = CampSafetyTests.Find(root: CampSeamTests.Root(session: session), id: Worker).InsideId;
        return activity is { Kind: CampActivityKind.Sheltering, Stage: 1 }
                && CampSafetyTests.Same(left: activity.TargetId, right: RunCampSites.MainId)
                && CampSafetyTests.Same(left: inside, right: RunCampSites.MainId);
    }

    /// <summary>Asserts that no item outside the gatherers' carried storage changed.</summary>
    private static void Untouched(RunInventory before, RunInventory after, IEnumerable<string> gatherers)
    {
        string[] owners = [.. gatherers];
        InventoryItem[] kept = [.. before.Items.Where(predicate: item => Outside(inventory: before, item: item,
                owners: owners))];
        after.Items.Where(predicate: item => Outside(inventory: after, item: item, owners: owners)).ShouldBe(
                expected: kept);
    }

    private static bool Outside(RunInventory inventory, InventoryItem item, string[] owners)
    {
        return !owners.Any(predicate: owner => inventory.PathTo(itemId: item.Id)?.IsCarriedBy(survivorId: owner)
                == true);
    }

    private static InventoryItem[] Stash(FoundationSession session)
    {
        return [.. session.Inventory.Items.Where(predicate: item => item.Location is StashCell)];
    }

    private static CampPolicyContext Context(RunPublication root, bool night)
    {
        return new CampPolicyContext(candidate: RunCampPolicy.Of(root: root), interval: new CampInterval(
                previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds, definitions: root.Definitions),
                night: night, nightfallAt: null);
    }

    private static CampActivity Record(CampActivityKind kind)
    {
        return new CampActivity(survivorId: Worker, kind: kind, targetId: null, stage: 0, reason: null,
                cargo: [], decidedAt: null);
    }

    /// <summary>Creates carried units of the food for the worker; false when they do not fit.</summary>
    private static bool Place(FoundationSession session, string food, int quantity)
    {
        return session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.PlaceNewCarried(
                inventory: inventory, definitions: definitions, population: population, survivorId: Worker,
                definitionId: food, quantity: quantity));
    }

    private static byte[] Edited(byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: root);
        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    private static void Unprocess(JsonObject root, string id)
    {
        JsonArray processed = CampSeamTests.Section(root: root, name: "Clock")["Processed"].ShouldNotBeNull()
                .AsArray();
        JsonNode row = processed.Single(predicate: node => CampSafetyTests.Same(
                left: node.ShouldNotBeNull().GetValue<string>(), right: id)).ShouldNotBeNull();
        _ = processed.Remove(item: row);
    }

    private static JsonObject Section(JsonObject root)
    {
        return CampSeamTests.Section(root: root, name: "Resources");
    }

    private static JsonArray PlantRows(JsonObject root)
    {
        return CampSeamTests.Rows(root: root, section: "Resources", name: "Plants");
    }

    private static JsonObject PlantRow(JsonObject root, string id)
    {
        return PlantRows(root: root).Select(selector: row => row.ShouldNotBeNull().AsObject()).Single(
                predicate: row => CampSafetyTests.Same(left: row["Id"].ShouldNotBeNull().GetValue<string>(),
                        right: id));
    }

    private static JsonArray HarvestRows(JsonObject root)
    {
        return CampSeamTests.Rows(root: root, section: "Resources", name: "Harvests");
    }

    /// <summary>
    /// Seeds a Stage-1 Gathering record at the plant with the given cargo, plus its Harvest row when the work is above
    /// 0, through a snapshot edit; the survivor's earlier activity and harvest rows are replaced.
    /// </summary>
    private static void Working(FoundationSession session, string survivorId, string plantId,
            decimal workMilliseconds, IEnumerable<long>? cargo = null)
    {
        CampSafetyTests.Seed(session: session, edit: root =>
        {
            JsonArray activities = CampSafetyTests.Activities(root: root);
            Drop(rows: activities, survivorId: survivorId);
            JsonNode activity = CampSafetyTests.ActivityRow(id: survivorId,
                    kind: CampActivityKind.Gathering, target: plantId, cargo: cargo ?? []);
            activity["Stage"] = 1;
            activities.Add(item: activity);
            JsonArray harvests = CampSeamTests.Rows(root: root, section: "Resources", name: "Harvests");
            Drop(rows: harvests, survivorId: survivorId);
            if (workMilliseconds > 0)
            {
                harvests.Add(item: HarvestRow(survivorId: survivorId, plantId: plantId, work: workMilliseconds));
            }

            JsonNode[] ordered = [.. harvests.Select(selector: row => row.ShouldNotBeNull().DeepClone())
                    .OrderBy(keySelector: row => row["SurvivorId"].ShouldNotBeNull().GetValue<string>(),
                            comparer: StringComparer.Ordinal)];
            harvests.Clear();
            foreach (JsonNode row in ordered)
            {
                harvests.Add(item: row);
            }
        });
    }

    private static JsonObject HarvestRow(string survivorId, string plantId, decimal work)
    {
        return new JsonObject { ["SurvivorId"] = survivorId, ["PlantId"] = plantId, ["WorkMilliseconds"] = work };
    }

    private static void Drop(JsonArray rows, string survivorId)
    {
        JsonNode? previous = rows.FirstOrDefault(predicate: row => CampSafetyTests.Same(
                left: row.ShouldNotBeNull()["SurvivorId"].ShouldNotBeNull().GetValue<string>(), right: survivorId));
        if (previous is not null)
        {
            _ = rows.Remove(item: previous);
        }
    }

    /// <summary>Reads the public Plants rows.</summary>
    private static (string id, string food, long x, int stock)[] Plants(FoundationSession session)
    {
        (_, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        return [.. world.GetProperty(propertyName: "Plants").EnumerateArray().Select(selector: row => (
                row.GetProperty(propertyName: "Id").GetString() ?? string.Empty,
                row.GetProperty(propertyName: "Food").GetString() ?? string.Empty,
                row.GetProperty(propertyName: "X").GetInt64(), row.GetProperty(propertyName: "Stock").GetInt32()))];
    }

    /// <summary>Reads one public plant's stock.</summary>
    private static int Stock(FoundationSession session, string plantId)
    {
        return Plants(session: session).Single(predicate: row => CampSafetyTests.Same(left: row.id,
                right: plantId)).stock;
    }

    /// <summary>Counts the direct stash units of the food.</summary>
    private static int StashStock(FoundationSession session, string food)
    {
        return RunStash.StashQuantity(inventory: session.Inventory, definitionId: food);
    }

    /// <summary>Counts the units of the food the survivor carries.</summary>
    private static int Carried(FoundationSession session, string food, string survivorId = Worker)
    {
        return session.Inventory.CarriedBy(survivorId: survivorId).Where(predicate: item =>
                CampSafetyTests.Same(left: item.DefinitionId, right: food))
                .Sum(selector: item => decimal.ToInt32(d: item.Quantity));
    }

    private static CampResourcesState Resources(FoundationSession session)
    {
        return CampSeamTests.Root(session: session).Camp.Resources;
    }

    /// <summary>
    /// Steps once, checks that the revision rose by exactly one and that every Gathering People row targets the Id
    /// of a public Plants row (the 07-18 activity-target convention).
    /// </summary>
    private static void Stepped(FoundationSession session, long elapsed)
    {
        long revision = session.Snapshot.Revision;
        session.Step(elapsedMilliseconds: elapsed);
        session.Snapshot.Revision.ShouldBe(expected: revision + 1);
        (_, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        string[] plants = [.. Plants(session: session).Select(selector: row => row.id)];
        foreach (JsonElement row in world.GetProperty(propertyName: "People").EnumerateArray().Where(
                predicate: row => CampSafetyTests.Same(left: row.GetProperty(propertyName: "Activity").GetString(),
                        right: "Gathering")))
        {
            string target = row.GetProperty(propertyName: "TargetId").GetString() ?? string.Empty;
            plants.Count(predicate: id => CampSafetyTests.Same(left: id, right: target)).ShouldBe(expected: 1);
        }
    }

    /// <summary>Asserts the survivor's public People activity and target and its camp intent.</summary>
    private static void ExpectActivity(FoundationSession session, string kind, string? target, int intent,
            string survivorId = Worker)
    {
        JsonElement row = CampSafetyTests.Person(session: session, id: survivorId);
        row.GetProperty(propertyName: "Activity").GetString().ShouldBe(expected: kind);
        row.GetProperty(propertyName: "TargetId").GetString().ShouldBe(expected: target);
        CampSafetyTests.Intent(session: session, id: survivorId).ShouldBe(expected: intent);
    }
}
