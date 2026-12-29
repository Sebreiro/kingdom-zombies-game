using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Builds the large campaign world (up to 100 survivors, 300 zombies and 500 corpses) and proves that the host step
/// stays cheap without a change of behavior. The ordinary run uses small worlds. With <c>KZ_CAMPAIGN_COST</c> set to
/// an absolute file path, the class runs the full worlds and appends digests and step costs to that file. The class
/// runs in <see cref="CampSerialGroup"/>, so its times do not measure the load of other classes. The ordinary time
/// checks compare the processor time of this process, because other programs also change the time on the clock.
/// </summary>
[Trait("Tier", "1")]
[Collection(name: nameof(CampSerialGroup))]
public sealed class CampaignCostTests
{
    /// <summary>
    /// Each fixed scene steps through its plan. Every sampled capture restores in a fresh session and gives the same
    /// bytes again; the measurement writes one digest line for each of the five samples. People haul
    /// in the morning scene. Its short form runs for 2 s: there only warriors haul, a warrior hauls only from its guard
    /// post, and the first one fetches its gear from the stash and stands at the post after 1.1 s.
    /// </summary>
    [Theory]
    [InlineData("night")]
    [InlineData("night-corpses")]
    [InlineData("morning-small")]
    [InlineData("dusk-small")]
    public void CampaignCost_Scenes_StepWithoutError(string name)
    {
        Scene scene = Digested(name: name);
        if (CostFile is null)
        {
            int corpses = Math.Min(val1: scene.Corpses, val2: 6);
            int steps = scene.Walking ? 10 : 20;
            scene = scene with { Survivors = 12, Zombies = 6, Corpses = corpses, Steps = steps };
        }

        FoundationSession session = Build(scene: scene);
        int[] samples = [1, scene.Steps / 4, scene.Steps / 2, scene.Steps * 3 / 4, scene.Steps];
        for (int step = 1; step <= scene.Steps; step++)
        {
            Walk(session: session, walking: scene.Walking);
            session.Step(elapsedMilliseconds: scene.Milliseconds);
            if (!samples.Contains(value: step))
            {
                continue;
            }

            Walk(session: session, walking: false);
            byte[] capture = session.CaptureRunSnapshot();
            FoundationSession restored = Opened();
            restored.TryRestoreRunSnapshot(data: capture, error: out string? error).ShouldBeTrue(customMessage: error);
            restored.CaptureRunSnapshot().ShouldBe(expected: capture);
            Report(line: FormattableString.Invariant(formattable: $"COST digest scene={scene.Name} step={step} ")
                    + "sha=" + Convert.ToHexStringLower(inArray: SHA256.HashData(source: capture)));
        }

        RunPublication root = Root(session: session);
        int hauling = root.Camp.People.Activities.Count(predicate: row => row.Kind == CampActivityKind.Hauling);
        long cargo = root.Camp.People.Activities.Sum(selector: row => row.Cargo.Length);
        Report(line: FormattableString.Invariant(formattable: $"COST world scene={scene.Name} rows=")
                + FormattableString.Invariant(formattable: $"{root.Population.Survivors.Length} items=")
                + FormattableString.Invariant(formattable: $"{root.Inventory.Items.Length} hauling={hauling} ")
                + FormattableString.Invariant(formattable: $"cargo={cargo} arrows={root.Combat.LastArrowId}"));
        (scene.Walking || hauling > 0).ShouldBeTrue(customMessage: "nobody hauls in the morning");
    }

    /// <summary>
    /// Every lookup of the inventory gives exactly what a plain scan over its items gives, in the same order, for a
    /// built world and for a list with an item whose container is missing, a cycle of two containers, a bag inside a
    /// backpack and an item in the trousers of a corpse, also when IDs repeat.
    /// </summary>
    [Fact]
    public void CampaignCost_Index_AnswersLikeAPlainScan()
    {
        FoundationSession session = Build(scene: Digested(name: "morning-small") with { Survivors = 12, Corpses = 9 });
        SameLookups(inventory: session.Inventory);
        ImmutableArray<InventoryItem> items = Nested(definitions: session.Definitions);
        SameLookups(inventory: Listed(items: items));
        SameLookups(inventory: Listed(items: [.. items, .. Repeated(definitions: session.Definitions)]));
    }

    /// <summary>
    /// The items of a loot source and its unclaimed items equal the plain rule for a corpse with a filled backpack, a
    /// pile and an unknown ID: without a reservation, with a reserved item in a pouch in the backpack, and with the
    /// backpack itself reserved. A reservation claims the item, everything around it and everything inside it.
    /// </summary>
    [Fact]
    public void CampaignCost_LootSource_ListsTheSameItems()
    {
        RunPublication root = Root(session: Opened());
        RunDefinitions definitions = root.Definitions;
        InventoryItem[] backpack =
        [
            Item(definitions: definitions, id: 33, definitionId: "IT-02", quantity: 4,
                    location: Cell(container: 30, x: 2)),
            Item(definitions: definitions, id: 32, definitionId: "IT-01", quantity: 9,
                    location: Cell(container: 31, x: 0)),
            Item(definitions: definitions, id: 31, definitionId: "IT-22", quantity: 1,
                    location: Cell(container: 30, x: 0)),
            Item(definitions: definitions, id: 30, definitionId: "IT-23", quantity: 1,
                    location: new CorpseEquipment(corpseId: "run.corpse.1", slot: "backpack")),
        ];
        RunInventory inventory = Listed(items: [.. Nested(definitions: definitions), .. backpack]);
        SameLookups(inventory: inventory);
        CampPeopleState free = root.Camp.People;
        foreach ((long[] reserved, long[] left) in new (long[], long[])[]
        {
            ([], [12, 32, 33, 30, 31, 4, 5]), ([32], [12, 33, 4, 5]), ([30], [12, 4, 5]),
        })
        {
            CampPeopleState people = reserved.Aggregate(seed: free, func: (state, id) => state.Reserve(itemId: id,
                    survivorId: "survivor-02", quantity: 1));
            Unclaimed(inventory: inventory, definitions: definitions, people: people, source: "run.corpse.1")
                    .ShouldBe(expected: left);
            foreach (string source in new[] { "run.corpse.1", "run.pile.2", "nothing" })
            {
                Unclaimed(inventory: inventory, definitions: definitions, people: people, source: source).ShouldBe(
                        expected: Plain(inventory: inventory, definitions: definitions, reserved: reserved,
                                source: source));
            }
        }
    }

    /// <summary>
    /// A zombie that walks through the camp has no rest start and keeps its health. A survivor that walks beside it
    /// recovers up to the exact instant at which it comes within 12 u of a hostile contact, and then its rest ends.
    /// </summary>
    [Fact]
    public void CampaignCost_HostileWalker_NeverRests()
    {
        RunPublication root = Root(session: Opened());
        RunDefinitions definitions = root.Definitions;
        RunWorld world = root.World.WithHostiles(hostiles: [new WorldHostile(id: "zombie-000001",
                contact: new WorldPoint(x: 15_000, y: 0))]);
        decimal rested = 100_000 - definitions.Vitals.RestDelay;
        var idle = new RunSurvivor(id: "survivor-99", positionSubunits: 0, facing: 1, health: 50, stamina: 100,
                role: "unassigned");
        RunSurvivor survivor = idle with { RestStartedAt = rested };
        RunSurvivor zombie = survivor with { Id = "zombie-000001", Hostile = true };
        foreach ((long duration, decimal recovered, decimal? started) in new (long, decimal, decimal?)[]
        {
            (900, 900, rested), (999, 999, rested), (1000, 1000, null), (2000, 1000, null),
        })
        {
            RunSurvivor walked = Walked(root: root, world: world, row: survivor, duration: duration);
            walked.PositionSubunitsExact.ShouldBe(expected: definitions.Locomotion.WalkSpeed * duration);
            walked.Health.ShouldBe(expected: 50 + (recovered * definitions.Vitals.HealthPerSecond / 1000));
            walked.RestStartedAt.ShouldBe(expected: started);
            RunSurvivor passed = Walked(root: root, world: world, row: zombie, duration: duration);
            passed.PositionSubunitsExact.ShouldBe(expected: walked.PositionSubunitsExact);
            passed.Health.ShouldBe(expected: 50);
            passed.RestStartedAt.ShouldBeNull();
        }
    }

    /// <summary>
    /// People who share one haul board decide like people who each look at all sources alone. In the first pass six
    /// idle people choose among 8 corpses and 2 piles. In the second pass every other person stands at its source and
    /// picks up, which changes the inventory between the choices of the others, who are idle again. No two people ever
    /// reserve one item.
    /// </summary>
    [Fact]
    public void CampaignCost_HaulBoard_ChoosesLikeEachHaulerAlone()
    {
        RunPublication root = Root(session: Build(scene: Digested(name: "morning-small") with
        { Survivors = 8, Zombies = 0, Corpses = 8 }));
        var interval = new CampInterval(previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds + 16,
                definitions: root.Definitions);
        CampBundle idle = Littered(root: root);
        CampBundle started = SamePass(bundle: idle, interval: interval);
        CampActivity[] trips = [.. _haulers.Select(selector: id =>
                started.Camp.People.ActivityOf(survivorId: id).ShouldNotBeNull())];
        trips.ShouldAllBe(elementPredicate: row => row.Kind == CampActivityKind.Hauling);
        trips.Select(selector: row => row.TargetId).Distinct(comparer: StringComparer.Ordinal).Count()
                .ShouldBeGreaterThan(expected: 1);

        CampPeopleState people = started.Camp.People;
        RunPopulation population = started.Population;
        foreach ((CampActivity trip, int index) in trips.Select(selector: (row, index) => (row, index)))
        {
            RunSurvivor row = population.Survivors.Single(predicate: known => Same(left: known.Id,
                    right: trip.SurvivorId));
            long source = started.World.Anchors.Single(predicate: anchor => Same(left: anchor.Id,
                    right: trip.TargetId)).Contact.X;
            population = population.Replace(previous: row, current: index % 2 == 0
                    ? row with { PositionSubunitsExact = source } : row);
            people = index % 2 == 0 ? people : people.Release(survivorId: row.Id).WithActivity(activity:
                    Idle(survivorId: row.Id));
        }

        var arrived = new CampBundle(camp: started.Camp.WithPeople(people: people), population: population,
                inventory: started.Inventory, world: started.World, combat: started.Combat);
        CampBundle picked = SamePass(bundle: arrived, interval: interval);
        picked.Inventory.ShouldNotBeSameAs(expected: arrived.Inventory);
        picked.Camp.People.ActivityOf(survivorId: _haulers[0]).ShouldNotBeNull().Cargo.ShouldNotBeEmpty();
        picked.Camp.People.ReservedBy(survivorId: _haulers[1]).ShouldNotBeEmpty();
    }

    /// <summary>
    /// One haul board answers like a new board after each change of the bundle: an item that a person took, a stack
    /// that got smaller, an item that is gone, a new reservation, its release and a source that is gone. Each change
    /// alters the offered items.
    /// </summary>
    [Fact]
    public void CampaignCost_HaulBoard_FollowsEachChangeOfTheBundle()
    {
        RunPublication root = Root(session: Build(scene: Digested(name: "morning-small") with
        { Survivors = 8, Zombies = 0, Corpses = 8 }));
        RunDefinitions definitions = root.Definitions;
        CampBundle full = Littered(root: root);
        InventoryItem[] pile = [.. RunCampLoot.At(inventory: full.Inventory, sourceId: "run.pile.901")];
        InventoryItem stack = pile.First(predicate: item => item.Quantity > 1);
        RunInventory taken = full.Inventory.WithItems(items: full.Inventory.Items.Replace(oldValue: pile[0],
                newValue: Changed(item: pile[0], quantity: pile[0].Quantity, location: new Equipment(
                        survivorId: _haulers[0], slot: "right-hand"))));
        RunInventory smaller = full.Inventory.WithItems(items: full.Inventory.Items.Replace(oldValue: stack,
                newValue: Changed(item: stack, quantity: stack.Quantity - 1, location: stack.Location)));
        RunInventory left = full.Inventory.WithItems(items: full.Inventory.Items.Remove(item: pile[0]));
        CampPeopleState reserved = full.Camp.People.Reserve(itemId: pile[1].Id, survivorId: _haulers[0], quantity: 1);
        RunWorld cleared = full.World.WithAnchors(anchors: [.. full.World.Anchors
                .Where(predicate: anchor => !Same(left: anchor.Id, right: "run.pile.901"))]);
        var board = new HaulBoard();
        string before = string.Empty;
        foreach ((RunInventory inventory, CampPeopleState people, RunWorld world) in new[]
        {
            (full.Inventory, full.Camp.People, full.World), (taken, full.Camp.People, full.World),
            (smaller, full.Camp.People, full.World), (left, full.Camp.People, full.World),
            (left, reserved, full.World), (left, full.Camp.People, full.World),
            (left, full.Camp.People, cleared),
        })
        {
            var bundle = new CampBundle(camp: full.Camp.WithPeople(people: people), population: full.Population,
                    inventory: inventory, world: world, combat: full.Combat);
            string offered = Offered(board: board, definitions: definitions, bundle: bundle);
            offered.ShouldBe(expected: Offered(board: new HaulBoard(), definitions: definitions, bundle: bundle));
            Same(left: offered, right: before).ShouldBeFalse();
            before = offered;
        }
    }

    /// <summary>
    /// A hauler whose storage has no room for the best item of a source still goes there for the other item: a bow
    /// does not fit into a shirt, the berries beside it do.
    /// </summary>
    [Fact]
    public void CampaignCost_HaulerWithLittleStorage_TakesWhatFits()
    {
        RunPublication root = Root(session: Build(scene: Digested(name: "morning-small") with
        { Survivors = 8, Zombies = 0, Corpses = 8 }));
        CampBundle full = Littered(root: root);
        var pile = new Ground(pileId: "run.pile.901");
        RunInventory inventory = full.Inventory.WithItems(items:
        [
            Item(definitions: root.Definitions, id: 1, definitionId: "IT-11", quantity: 1,
                    location: new Equipment(survivorId: _haulers[0], slot: "torso-clothing")),
            Item(definitions: root.Definitions, id: 2, definitionId: "IT-07", quantity: 1, location: pile),
            Item(definitions: root.Definitions, id: 3, definitionId: "IT-08", quantity: 3, location: pile),
        ]);
        var bundle = new CampBundle(camp: full.Camp, population: full.Population, inventory: inventory,
                world: full.World, combat: full.Combat);
        var interval = new CampInterval(previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds + 16,
                definitions: root.Definitions);
        CampBundle started = Pass(bundle: bundle, interval: interval, board: new HaulBoard());
        started.Camp.People.ActivityOf(survivorId: _haulers[0]).ShouldNotBeNull().TargetId
                .ShouldBe(expected: "run.pile.901");
        started.Camp.People.Reservations.Select(selector: row => row.ItemId).ShouldBe(expected: [3L]);
    }

    /// <summary>
    /// The stash items are the items in a stash cell, in the order of all items: for a built world, and for a list with
    /// a repeated ID and with money inside a pouch that lies in the stash.
    /// </summary>
    [Fact]
    public void CampaignCost_StashItems_EqualAPlainScan()
    {
        FoundationSession session = Build(scene: Digested(name: "morning-small"));
        RunDefinitions definitions = session.Definitions;
        InventoryItem[] stored =
        [
            Item(definitions: definitions, id: 41, definitionId: "IT-22", quantity: 1, location: Stash(x: 4)),
            Item(definitions: definitions, id: 42, definitionId: "IT-01", quantity: 3,
                    location: Cell(container: 41, x: 0)),
            Item(definitions: definitions, id: 40, definitionId: "IT-08", quantity: 2, location: Stash(x: 0)),
            Item(definitions: definitions, id: 40, definitionId: "IT-08", quantity: 5, location: Stash(x: 1)),
            Item(definitions: definitions, id: 9, definitionId: "IT-01", quantity: 5, location: Stash(x: 2)),
        ];
        RunInventory made = Listed(items: [.. Nested(definitions: definitions), .. stored]);
        made.InStash.Select(selector: item => (item.Id, item.Quantity)).ShouldBe(expected:
                [(41L, 1), (40L, 2), (40L, 5), (9L, 5)]);
        session.Inventory.InStash.ShouldNotBeEmpty();
        foreach (RunInventory inventory in new[] { session.Inventory, made })
        {
            inventory.InStash.ShouldBe(expected: inventory.Items.Where(predicate: item => item.Location is StashCell));
        }
    }

    /// <summary>
    /// The items of a container are the items in its cells, in the order of all items: for each container of a built
    /// world, and for a list with repeated IDs, a missing container, a cycle of two bags and a pouch in a backpack.
    /// </summary>
    [Fact]
    public void CampaignCost_ContainerItems_EqualAPlainScan()
    {
        FoundationSession session = Build(scene: Digested(name: "morning-small"));
        RunDefinitions definitions = session.Definitions;
        RunInventory made = Listed(items:
        [
            .. Nested(definitions: definitions), .. Repeated(definitions: definitions),
            Item(definitions: definitions, id: 9, definitionId: "IT-01", quantity: 2,
                    location: Cell(container: 3, x: 1)),
        ]);
        foreach ((long container, long[] inside) in new (long, long[])[]
        {
            (1, [3]), (3, [9, 1, 9]), (5, [12, 9]), (6, [7]), (22, [21, 23]), (21, [22]), (99, [20]), (98, []), (9, []),
        })
        {
            made.InContainer(containerId: container).Select(selector: item => item.Id).ShouldBe(expected: inside);
        }

        int filled = 0;
        foreach (RunInventory inventory in new[] { session.Inventory, made })
        {
            foreach (long id in inventory.Items.Select(selector: item => item.Id).Concat(second: [98, 99]))
            {
                InventoryItem[] inside = [.. inventory.Items.Where(predicate: item =>
                        item.Location is ContainerCell cell && cell.ContainerId == id)];
                inventory.InContainer(containerId: id).ShouldBe(expected: inside);
                inventory.IsFilled(containerId: id).ShouldBe(expected: inside.Length > 0);
                filled += inside.Length > 0 ? 1 : 0;
            }
        }

        filled.ShouldBeGreaterThan(expected: 70);
    }

    /// <summary>
    /// The first free cell of a container equals a plain search over all items: row before column, and the turned item
    /// before the next column. The cases are an empty pouch in the stash, trousers of a corpse with some and with all
    /// cells taken, a worn backpack, an item that already lies in the container, a container inside itself and an item
    /// that is no container. A built world gives the same cells for each container and each kind of item.
    /// </summary>
    [Fact]
    public void CampaignCost_FreeCell_EqualsAPlainSearch()
    {
        FoundationSession session = Build(scene: Digested(name: "morning-small"));
        RunDefinitions definitions = session.Definitions;
        foreach ((long container, long item, (int x, int y, bool rotated)? expected) in
                new (long, long, (int, int, bool)?)[]
        {
            (1, 50, (0, 0, false)), (2, 50, (0, 0, true)), (3, 50, null), (3, 31, (1, 0, false)),
            (4, 50, (1, 0, true)), (4, 51, (1, 0, false)), (4, 52, (2, 0, false)), (1, 52, null), (1, 1, null),
            (50, 51, null),
        })
        {
            RunInventory packed = Containers(definitions: definitions);
            ContainerCell? cell = SameCell(inventory: packed, definitions: definitions,
                    container: packed.Find(itemId: container).ShouldNotBeNull(),
                    item: packed.Find(itemId: item).ShouldNotBeNull());
            (cell is null ? null : ((int x, int y, bool rotated)?)(cell.X, cell.Y, cell.Rotated)).ShouldBe(
                    expected: expected, customMessage: $"container {container} item {item}");
        }

        RunInventory inventory = session.Inventory;
        InventoryItem[] kinds = [.. definitions.Items.Keys.Select(selector: id => Item(definitions: definitions,
                id: inventory.NextItemId, definitionId: id, quantity: 1, location: new Ground(pileId: "run.pile.1")))];
        var answers = new HashSet<(int x, int y, bool rotated)?>();
        foreach (InventoryItem container in inventory.Items.Where(predicate: item => item.StorageGrid.HasValue))
        {
            foreach (InventoryItem item in kinds.Concat(second: inventory.InContainer(containerId: container.Id)))
            {
                ContainerCell? cell = SameCell(inventory: inventory, definitions: definitions, container: container,
                        item: item);
                _ = answers.Add(item: cell is null ? null : (cell.X, cell.Y, cell.Rotated));
            }
        }

        answers.Count.ShouldBeGreaterThan(expected: 4);
    }

    /// <summary>
    /// The question whether one new unit fits gives the same answer as a real placement of it. Each case is a valid
    /// inventory of a survivor with a small shirt, a nested pouch or no container.
    /// </summary>
    [Theory]
    [InlineData("free cells", true)]
    [InlineData("full containers", false)]
    [InlineData("free container beside a full one", true)]
    [InlineData("cargo stack with room", true)]
    [InlineData("personal stack with room", false)]
    [InlineData("any stack with room", true)]
    [InlineData("no container", false)]
    [InlineData("dead survivor", false)]
    [InlineData("unknown item", false)]
    [InlineData("exhausted counter", false)]
    [InlineData("exhausted counter with a cargo stack", true)]
    [InlineData("turned item", true)]
    [InlineData("large item", false)]
    [InlineData("food in the deepest container", true)]
    [InlineData("container in the deepest container", false)]
    [InlineData("container above a higher saved limit", true)]
    [InlineData("container at a lower saved limit", true)]
    [InlineData("saved stack at its old limit", true)]
    public void CampaignCost_NewUnit_FitsLikeARealPlacement(string name, bool expected)
    {
        RunPublication root = Root(session: Opened());
        RunDefinitions definitions = root.Definitions;
        RunPopulation population = root.Population;
        if (Same(left: name, right: "dead survivor"))
        {
            RunSurvivor row = population.Survivors.Single(predicate: known => Same(left: known.Id, right: Carrier));
            population = population.Replace(previous: row, current: row with { Health = 0 });
        }

        RunInventory inventory = Packed(definitions: definitions, name: name);
        RunInventoryRules.IsValid(inventory: inventory, definitions: definitions, population: population)
                .ShouldBeTrue();
        string asked = name switch
        {
            "unknown item" => "IT-99",
            "turned item" => "IT-10",
            "large item" => "IT-07",
            _ when name.StartsWith(value: "container", comparisonType: StringComparison.Ordinal) => "IT-22",
            _ => "IT-08",
        };
        ImmutableArray<long>? cargo = name switch
        {
            "any stack with room" => null,
            "personal stack with room" => [2],
            _ => [3],
        };
        RunStash.FitsNewCarried(inventory: inventory, definitions: definitions, population: population,
                survivorId: Carrier, definitionId: asked, topUp: cargo).ShouldBe(expected: expected);
        (RunStash.PlaceNewCarried(inventory: inventory, definitions: definitions, population: population,
                survivorId: Carrier, definitionId: asked, quantity: 1, topUp: cargo) is not null)
                .ShouldBe(expected: expected);
    }

    /// <summary>
    /// In a built world the question gives the same answer as a real placement for each person and each kind of item,
    /// and both answers occur.
    /// </summary>
    [Fact]
    public void CampaignCost_NewUnit_FitsLikeARealPlacementInTheCamp()
    {
        RunPublication root = Root(session: Build(scene: Digested(name: "morning-small") with
        { Survivors = 12, Zombies = 2, Corpses = 2 }));
        var answers = new HashSet<bool>();
        foreach (RunSurvivor survivor in root.Population.Survivors)
        {
            foreach (string id in root.Definitions.Items.Keys)
            {
                bool fits = RunStash.FitsNewCarried(inventory: root.Inventory, definitions: root.Definitions,
                        population: root.Population, survivorId: survivor.Id, definitionId: id);
                fits.ShouldBe(expected: RunStash.PlaceNewCarried(inventory: root.Inventory,
                        definitions: root.Definitions, population: root.Population, survivorId: survivor.Id,
                        definitionId: id, quantity: 1) is not null, customMessage: $"{survivor.Id} {id}");
                _ = answers.Add(item: fits);
            }
        }

        answers.Count.ShouldBe(expected: 2);
    }

    /// <summary>
    /// A gatherer starts a trip with a valid inventory and stays idle while the inventory breaks a rule, as before: the
    /// answer of the inventory follows the people who are asked for.
    /// </summary>
    [Fact]
    public void CampaignCost_GathererWithABrokenInventory_StaysIdle()
    {
        RunPublication root = Root(session: Build(scene: Digested(name: "morning-small") with
        { Survivors = 8, Zombies = 0, Corpses = 0 }));
        RunSurvivor gatherer = root.Population.Survivors.Single(predicate: row => Same(left: row.Role,
                right: "gatherer"));
        RunInventory whole = Dressed(root: root);
        RunInventory broken = whole.WithItems(items: whole.Items.Add(item: Item(definitions: root.Definitions,
                id: whole.NextItemId, definitionId: "IT-08", quantity: 0,
                location: new Ground(pileId: "run.pile.901"))), nextItemId: whole.NextItemId + 1);
        foreach ((RunInventory inventory, CampActivityKind? kind) in new (RunInventory, CampActivityKind?)[]
        {
            (whole, CampActivityKind.Gathering), (broken, null),
        })
        {
            var bundle = new CampBundle(camp: root.Camp, population: root.Population, inventory: inventory,
                    world: root.World, combat: root.Combat);
            var context = new CampPolicyContext(candidate: bundle, interval: new CampInterval(
                    previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds + 16,
                    definitions: root.Definitions), night: false, nightfallAt: null);
            (GatherDuty.Decide(context: context, survivor: gatherer, activity: Idle(survivorId: gatherer.Id))
                    ?.Activity.Kind).ShouldBe(expected: kind);
        }

        RunPopulation fallen = root.Population.Replace(previous: gatherer, current: gatherer with { Health = 0 });
        foreach (RunPopulation population in new[] { root.Population, fallen, root.Population })
        {
            whole.IsValidFor(definitions: root.Definitions, population: population).ShouldBe(expected:
                    RunInventoryRules.IsValid(inventory: whole, definitions: root.Definitions,
                            population: population));
        }

        whole.IsValidFor(definitions: root.Definitions, population: fallen).ShouldBeFalse();
    }

    /// <summary>
    /// A night step with 100 survivors, 300 walking zombies and 500 corpses takes at most ten times the cost target of
    /// 16 ms as processor time, so the old cost of about 490 ms cannot come back unseen, and other programs do not fail
    /// the check. The real target is measured on the clock in a Release build.
    /// </summary>
    [Fact]
    public void CampaignCost_NightWithCorpses_StaysFarBelowTheOldCost()
    {
        Cheap(name: "night-corpses");
    }

    /// <summary>
    /// A morning step with 100 survivors, 300 standing zombies, 500 corpses and idle haulers takes at most ten
    /// times the cost target of 16 ms as processor time, so a scan of all items that each idle person repeats for each
    /// corpse cannot come back unseen.
    /// </summary>
    [Fact]
    public void CampaignCost_MorningWithCorpses_StaysFarBelowTheOldCost()
    {
        Cheap(name: "morning");
    }

    /// <summary>
    /// A night step with 300 real zombies that strike and shoot, 30 warriors that fight, the archers of four towers and
    /// 500 dead zombies with their items has the same limit.
    /// </summary>
    [Fact]
    public void CampaignCost_SiegeNight_StaysFarBelowTheOldCost()
    {
        Cheap(name: SiegeNight);
    }

    /// <summary>
    /// The same siege by day has the same limit. Here everybody without a side also looks for loot, and each warrior
    /// asks whether its side is attacked.
    /// </summary>
    [Fact]
    public void CampaignCost_SiegeDay_StaysFarBelowTheOldCost()
    {
        Cheap(name: SiegeDay);
    }

    /// <summary>
    /// The morning after this night has the same limit: all zombies walk home, the first ones leave, people haul and a
    /// defense wave comes out.
    /// </summary>
    [Fact]
    public void CampaignCost_RetreatMorning_StaysFarBelowTheOldCost()
    {
        Cheap(name: RetreatMorning);
    }

    /// <summary>
    /// A step of the alarm with 40 people and 300 known zombies has the same limit. Everybody without a player looks
    /// for the nearest zombie in every step.
    /// </summary>
    [Fact]
    public void CampaignCost_BellInAFullWave_StaysFarBelowTheOldCost()
    {
        Cheap(name: Bell);
    }

    /// <summary>
    /// The shared list of the known zombies gives each person of the alarm the zombie that a search of its own finds:
    /// the nearest living one on explored ground, with ties by ID. First the camp knows the whole ground, then only the
    /// ground to 100 u on the left, and then no ground with a zombie.
    /// </summary>
    [Fact]
    public void CampaignCost_KnownHostiles_ChoosesLikeEachPersonAlone()
    {
        FoundationSession session = Build(scene: Timed(name: Bell));
        session.Step(elapsedMilliseconds: 16);
        RunPublication root = Root(session: session);
        root.Camp.Works.Alarm.ShouldNotBeNull();
        root.Camp.People.Activities.Count(predicate: row => row.Kind == CampActivityKind.Mustering).ShouldBe(
                expected: 39);
        CampBundle bundle = RunCampPolicy.Of(root: root);
        RunSurvivor[] people = [.. root.Population.Ordinary()];
        people.Length.ShouldBe(expected: 40);
        foreach ((long from, long to, int sides) in new[]
        {
            (-300_000L, 300_000L, 2), (-100_000L, 0L, 1), (-1L, 1L, 0),
        })
        {
            RunCampaign campaign = root.Campaign.WithExplored(explored: [new ExploredSpan { From = from, To = to }]);
            var context = new CampPolicyContext(candidate: bundle, interval: new CampInterval(
                    previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds + 16,
                    definitions: root.Definitions, campaign: campaign), night: false, nightfallAt: null,
                    board: new HaulBoard());
            var known = new CampBundle(camp: bundle.Camp, population: new RunPopulation(survivors:
                    [.. root.Population.Survivors.Where(predicate: row => !row.Hostile || ExploredGround.Contains(
                            campaign: campaign, x: RunCampSafety.ContactX(world: root.World, survivor: row)))],
                    leases: root.Population.Leases, issuedBindings: root.Population.IssuedBindings,
                    lastControlGeneration: root.Population.LastControlGeneration), inventory: bundle.Inventory,
                    world: bundle.World, combat: bundle.Combat);
            decimal?[] chosen = [.. people.Select(selector: person => context.Board.NearestKnown(context: context,
                    survivor: person))];
            decimal?[] alone = [.. people.Select(selector: person => RunCampPolicy.NearestHostile(bundle: known,
                    survivor: person) is { } nearest ? RunCampSafety.ContactX(world: root.World, survivor: nearest)
                    : (decimal?)null)];
            chosen.ShouldBe(expected: alone);
            chosen.Where(predicate: x => x is not null).Select(selector: x => Math.Sign(value: x ?? 0)).Distinct()
                    .Count().ShouldBe(expected: sides);
        }
    }

    /// <summary>
    /// One loot source by its ID equals the first match in the sorted list of all sources: for each anchor of the large
    /// world, for an unknown ID, for an ID in capital letters and for the stash, which is no loot source.
    /// </summary>
    [Fact]
    public void CampaignCost_LootSource_IsFoundById()
    {
        RunWorld world = Littered(root: Root(session: Build(scene: Timed(name: "morning")))).World;
        ImmutableArray<WorldAnchor> sources = RunCampLoot.Sources(world: world);
        int found = 0;
        foreach (string id in world.Anchors.Select(selector: anchor => anchor.Id).Concat(second:
                ["run.pile.none", "RUN.PILE.901", string.Empty]))
        {
            WorldAnchor? source = RunCampLoot.SourceAt(world: world, sourceId: id);
            source.ShouldBe(expected: sources.Where(predicate: anchor => Same(left: anchor.Id, right: id))
                    .Cast<WorldAnchor?>().FirstOrDefault(), customMessage: id);
            found += source is null ? 0 : 1;
        }

        found.ShouldBe(expected: sources.Length);
        found.ShouldBeGreaterThan(expected: 500);
        world.Anchors.Length.ShouldBeGreaterThan(expected: found);
        RunCampLoot.SourceAt(world: world, sourceId: RunWorld.StashId).ShouldBeNull();
        RunCampLoot.SourceAt(world: world, sourceId: "run.pile.901").ShouldNotBeNull().Kind
                .ShouldBe(expected: WorldAccess.Pile);
        RunCampLoot.SourceAt(world: world, sourceId: "RUN.PILE.901").ShouldBeNull();
    }

    /// <summary>
    /// The people decide with little memory while 4 000 empty piles lie far outside, although at least 40 people are on
    /// the way to a source. One sorted list of all sources for each of them needs four times the limit. Memory does
    /// not depend on the speed of the machine.
    /// </summary>
    [Fact]
    public void CampaignCost_FarSources_StayCheap()
    {
        Scene scene = Timed(name: RetreatMorning);
        FoundationSession session = Build(scene: scene);
        for (int step = 0; step < 60; step++)
        {
            session.Step(elapsedMilliseconds: scene.Milliseconds);
        }

        RunPublication root = Root(session: session);
        root.Camp.People.Activities.Count(predicate: row => row.Kind == CampActivityKind.Hauling && row.Stage == 0)
                .ShouldBeGreaterThanOrEqualTo(expected: 40);
        IEnumerable<WorldAnchor> piles = Enumerable.Range(start: 0, count: 4000).Select(selector: index =>
                new WorldAnchor(id: $"run.pile.far.{index}", contact: new WorldPoint(x: 400_000 + index, y: 0),
                        kind: WorldAccess.Pile));
        CampBundle near = RunCampPolicy.Of(root: root);
        var bundle = new CampBundle(camp: near.Camp, population: near.Population, inventory: near.Inventory,
                world: near.World.WithAnchors(anchors: [.. near.World.Anchors, .. piles]), combat: near.Combat);
        var interval = new CampInterval(previous: root.ElapsedMilliseconds,
                now: root.ElapsedMilliseconds + scene.Milliseconds, definitions: root.Definitions);
        long before = 0;
        for (int call = 0; call < 12; call++)
        {
            before = call == 2 ? GC.GetAllocatedBytesForCurrentThread() : before;
            _ = RunCampPolicy.Decide(candidate: bundle, interval: interval);
        }

        double megabytes = (GC.GetAllocatedBytesForCurrentThread() - before) / (1024d * 1024d * 10);
        TestContext.Current.TestOutputHelper?.WriteLine(message: FormattableString.Invariant(formattable:
                $"scene={scene.Name} decide_mb={megabytes:F2}"));
        megabytes.ShouldBeLessThanOrEqualTo(expected: 4d);
    }

    /// <summary>
    /// The measurement times 60 steps of 16 ms after 8 warm-up steps and writes the median and the worst step on
    /// the clock, the processor time and the allocated memory of one step, and the cost of its parts. The scenes with
    /// real zombies also write one digest after the last step. Without <c>KZ_CAMPAIGN_COST</c> it does nothing.
    /// </summary>
    [Theory]
    [InlineData("night")]
    [InlineData("night-corpses")]
    [InlineData("morning")]
    [InlineData(Bell)]
    [InlineData(SiegeNight)]
    [InlineData(SiegeDay)]
    [InlineData(RetreatMorning)]
    [InlineData(SquadMorning)]
    public void CampaignCost_Steps_AreMeasured(string name)
    {
        if (CostFile is null)
        {
            return;
        }

        Scene scene = Timed(name: name);
        FoundationSession session = Build(scene: scene);
        RunPublication start = Root(session: session);
        (double median, double worst, double processor, double megabytes) = Time(session: session, scene: scene,
                warm: 8, count: 60);
        Report(line: FormattableString.Invariant(formattable:
                $"COST step scene={name} median_ms={median:F2} worst_ms={worst:F2} cpu_ms={processor:F2} ")
                + FormattableString.Invariant(formattable: $"allocated_mb={megabytes:F2}"));
        if (Real(name: name))
        {
            byte[] capture = Fought(session: session, start: start, name: name);
            Report(line: $"COST digest scene={name} step=68 sha="
                    + Convert.ToHexStringLower(inArray: SHA256.HashData(source: capture)));
        }

        Split(scene: scene, root: Root(session: session));
    }

    /// <summary>Makes the largest world: 100 survivors, 300 zombies and 500 corpses.</summary>
    internal static FoundationSession Largest()
    {
        return Build(scene: Digested(name: "night-corpses"));
    }

    /// <summary>The morning with 40 people and no corpses. The alarm is on and all ground is explored.</summary>
    private const string Bell = "bell";
    private const string SiegeNight = "siege-night";

    /// <summary>The same siege on the next day. Loot lies around, and warriors stay at their attacked side.</summary>
    private const string SiegeDay = "siege-day";
    private const string RetreatMorning = "retreat-morning";

    /// <summary>The morning of the retreat with one squad of eight on its way at each side.</summary>
    private const string SquadMorning = "squad-morning";

    /// <summary>The dawn after the first night.</summary>
    private const long Dawn = 900_000;

    private const long Night = 600_000;
    private const long Morning = 1000;
    private const string Carrier = "survivor-01";

    private static readonly string[] _haulers =
            ["survivor-03", "survivor-04", "survivor-05", "survivor-06", "survivor-07", "survivor-08"];

    private static string? CostFile => Environment.GetEnvironmentVariable(variable: "KZ_CAMPAIGN_COST");

    private static void Report(string line)
    {
        TestContext.Current.TestOutputHelper?.WriteLine(message: line);
        if (CostFile is { } path)
        {
            File.AppendAllText(path: path, contents: line + "\n");
        }
    }

    /// <summary>Gets one of the four fixed digest scenes. Their sizes and steps never change.</summary>
    private static Scene Digested(string name)
    {
        var night = new Scene(name: name, from: Night, survivors: 100, zombies: 300, corpses: 0, walking: true);
        var small = new Scene(name: name, from: Morning, survivors: 30, zombies: 36, corpses: 40, walking: false);
        return name switch
        {
            "night" => night with { Steps = 60, Milliseconds = 100 },
            "night-corpses" => night with { Corpses = 500, Steps = 20, Milliseconds = 250 },
            "morning-small" => small with { Steps = 200, Milliseconds = 100 },
            "dusk-small" => small with { From = Night - 10_000, Walking = true, Steps = 200, Milliseconds = 100 },
            _ => throw new ArgumentOutOfRangeException(paramName: nameof(name)),
        };
    }

    /// <summary>Gets a scene of the cost target: the largest world with steps of 16 ms.</summary>
    private static Scene Timed(string name)
    {
        if (name is Bell)
        {
            return Timed(name: "morning") with { Name = name, Survivors = 40, Corpses = 0 };
        }

        bool real = Real(name: name);
        Scene scene = Digested(name: name is "morning" || real ? "night-corpses" : name) with { Milliseconds = 16 };
        return name is "morning" || real ? scene with
        {
            Name = name,
            From = name switch
            {
                SiegeNight => Night + 60_000,
                SiegeDay => Dawn + 120_000,
                _ => real ? Dawn - 100 : Morning,
            },
            Walking = false,
        } : scene;
    }

    /// <summary>
    /// Compares the processor time of one step with the limit and writes the times on the clock too. The runtime
    /// compiles much used methods again in the background, and the processor time holds that work too. Most of it
    /// ends within 75 steps, so the check does not count them.
    /// </summary>
    private static void Cheap(string name)
    {
        Scene scene = Timed(name: name);
        FoundationSession session = Build(scene: scene);
        RunPublication start = Root(session: session);
        (double median, double worst, double processor, _) = Time(session: session, scene: scene, warm: 75,
                count: 15);
        if (Real(name: name))
        {
            _ = Fought(session: session, start: start, name: name);
        }

        TestContext.Current.TestOutputHelper?.WriteLine(message: FormattableString.Invariant(formattable:
                $"scene={name} cpu_ms={processor:F2} median_ms={median:F2} worst_ms={worst:F2}"));
        processor.ShouldBeLessThanOrEqualTo(expected: 160d);
    }

    /// <summary>
    /// Writes the median cost of each part of the next step, by a call of the same method on the same root. The
    /// inventory of a step without a pickup keeps its lookup tables; the part "index" is what a new inventory adds.
    /// </summary>
    private static void Split(Scene scene, RunPublication root)
    {
        long now = root.ElapsedMilliseconds + scene.Milliseconds;
        var interval = new CampInterval(previous: root.ElapsedMilliseconds, now: now, definitions: root.Definitions);
        RunInventory changed = root.Inventory.WithItems(items: root.Inventory.Items);
        var frame = new CampaignFrame(moment: new CampaignMoment(previous: root, interval: new CampInterval(
                previous: root.ElapsedMilliseconds, now: now, definitions: root.Definitions, campaign: root.Campaign),
                campaign: root.Campaign, candidate: RunCampPolicy.Of(root: root), loot: root.Loot));
        RunPublication acting = At(root: root, now: now);
        (string part, Action call)[] parts =
        [
            ("movement", () => Move(root: root, now: now)),
            ("camp-tick", () => RunCamp.Advance(candidate: RunCampPolicy.Of(root: root), interval: interval)),
            ("action-phase", () => CampActionPhase.Act(root: root, interval: interval)),
            ("loot-reconcile", () => RunDeathAndLoot.Reconcile(world: root.World, inventory: root.Inventory,
                    loot: root.Loot, now: now, delay: root.Definitions.LootEmptyDelay)),
            ("inventory-check", () => SessionRevisions.ValidInventory(current: root, candidate: changed,
                    population: root.Population)),
            ("population-settle", () =>
            {
                _ = RunSuccession.Settle(population: root.Population, participants: root.Snapshot.Participants,
                        loot: root.Loot, state: root.Succession);
                _ = RunCamp.Reconcile(camp: root.Camp, population: root.Population, inventory: root.Inventory,
                        world: root.World);
            }),
            ("index", () =>
            {
                RunInventory fresh = root.Inventory.WithItems(items: root.Inventory.Items);
                _ = fresh.CarriedBy(survivorId: "survivor-01");
                _ = fresh.HasLoot(id: "run.corpse.1");
            }),
            ("exit-and-rows", () => ZombieExit.Apply(frame: frame)),
            ("queue", () => ReleaseQueue.Release(frame: frame, until: now, inclusive: true)),
            ("choice", () => ZombieTargets.Choose(frame: frame)),
            ("contacts", () => ContactSlots.Grant(root: root)),
            ("strikes-and-shots", () => ZombieStrikes.Act(root: acting, interval: frame.Moment.Interval)),
            ("settle", () => RunCampaign.Settle(moment: frame.Moment)),
        ];
        Report(line: $"COST split scene={scene.Name} " + string.Join(separator: " ", values: parts.Select(selector:
                part => FormattableString.Invariant(formattable: $"{part.part}={Median(call: part.call):F2}"))));
    }

    private static double Median(Action call)
    {
        double[] costs = [.. Enumerable.Range(start: 0, count: 41).Select(selector: _ =>
        {
            long started = Stopwatch.GetTimestamp();
            call();
            return Stopwatch.GetElapsedTime(startingTimestamp: started).TotalMilliseconds;
        }).Skip(count: 10).Order()];
        return costs[costs.Length / 2];
    }

    private static void Move(RunPublication root, long now)
    {
        foreach (RunSurvivor row in root.Population.Survivors.Where(predicate: row => row.Health > 0))
        {
            (FoundationHeldIntent? intent, long generation, decimal? stopX) = ZombieMovement.Control(current: root,
                    survivor: row);
            _ = RunLocomotion.Advance(survivor: row, definitions: root.Definitions, inventory: root.Inventory,
                    world: root.World, intent: intent, generation: generation, previous: root.ElapsedMilliseconds,
                    current: now, stopX: stopX);
        }
    }

    /// <summary>
    /// Times the steps after the warm-up. The processor time is that of all threads of this process during the timed
    /// steps, divided by their number. The preparation of a step does not count.
    /// </summary>
    private static (double median, double worst, double processor, double megabytes) Time(FoundationSession session,
            Scene scene, int warm, int count)
    {
        var costs = new List<double>();
        TimeSpan processor = TimeSpan.Zero;
        long allocated = 0;
        for (int step = 0; step < warm + count; step++)
        {
            Walk(session: session, walking: scene.Walking);
            long before = GC.GetAllocatedBytesForCurrentThread();
            TimeSpan used = Environment.CpuUsage.TotalTime;
            long started = Stopwatch.GetTimestamp();
            session.Step(elapsedMilliseconds: scene.Milliseconds);
            double cost = Stopwatch.GetElapsedTime(startingTimestamp: started).TotalMilliseconds;
            if (step >= warm)
            {
                processor += Environment.CpuUsage.TotalTime - used;
                costs.Add(item: cost);
                allocated += GC.GetAllocatedBytesForCurrentThread() - before;
            }
        }

        costs.Sort();
        return (costs[costs.Count / 2], costs[^1], processor.TotalMilliseconds / count,
                allocated / (1024d * 1024d * count));
    }

    private static FoundationSession Opened()
    {
        return new FoundationSession(sessionId: "cost", playerId: "host", actorId: "actor", secret: "cost",
                world: RunWorld.Foundation, authoredCamp: true);
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    /// <summary>
    /// Opens an authored camp at the scene's start time and publishes its survivors, zombies and corpses.
    /// </summary>
    private static FoundationSession Build(Scene scene)
    {
        if (Real(name: scene.Name))
        {
            return Siege(scene: scene);
        }

        FoundationSession session = Opened();
        session.Step(elapsedMilliseconds: scene.From);
        RunPublication root = Root(session: session);
        RunDefinitions definitions = root.Definitions;
        ImmutableArray<RunSurvivor> zombies = [.. Enumerable.Range(start: 0, count: scene.Zombies)
                .Select(selector: index => Zombie(definitions: definitions, id: $"zombie-{index + 1:D6}", health: 65,
                        x: Spread(index: index, count: scene.Zombies, near: 60, far: 260)))];
        ImmutableArray<RunSurvivor> corpses = [.. Enumerable.Range(start: 0, count: scene.Corpses)
                .Select(selector: index => Zombie(definitions: definitions, id: $"corpse-{index + 1:D6}", health: 0,
                        x: Spread(index: index, count: scene.Corpses, near: 20, far: 140)))];
        RunPopulation current = root.Population;
        var population = new RunPopulation(survivors: [.. People(root: root, count: scene.Survivors)
                .Concat(second: zombies).Concat(second: corpses).OrderBy(keySelector: row => row.Id,
                        comparer: StringComparer.Ordinal)], leases: current.Leases,
                issuedBindings: current.IssuedBindings, lastControlGeneration: current.LastControlGeneration);
        RunInventory inventory = Outfitted(inventory: root.Inventory, definitions: definitions,
                owners: zombies.Concat(second: corpses));
        RunWorld world = root.World.WithHostiles(hostiles: [.. zombies.Select(selector: row =>
                new WorldHostile(id: row.Id, contact: root.World.ActorContact(survivor: row)))]);
        ImmutableArray<DamageHit> hits = [.. corpses.Select(selector: row => new DamageHit(sourceId: "survivor-02",
                targetId: row.Id, raw: 65, damage: 65, healthBefore: 65, healthAfter: 0,
                at: root.ElapsedMilliseconds))];
        LootFrame frame = RunDeathAndLoot.ApplyDeaths(world: world, population: population, inventory: inventory,
                state: root.Loot, hits: hits);
        CampPeopleState people = root.Camp.People;
        people = new CampPeopleState(nextRecruitOrdinal: Math.Max(val1: people.NextRecruitOrdinal,
                val2: scene.Survivors + 1), activities: people.Activities, intents: people.Intents,
                reservations: people.Reservations, jobChanges: people.JobChanges);
        RunInventoryRules.IsValid(inventory: frame.Inventory, definitions: definitions, population: frame.Population)
                .ShouldBeTrue();
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, world: frame.World,
                population: frame.Population, inventory: frame.Inventory, combat: root.Combat.WithHits(hits: hits),
                loot: frame.Loot, camp: root.Camp.WithPeople(people: people)).ShouldBeTrue();
        if (scene.Name is Bell)
        {
            Ring(session: session);
        }

        return session;
    }

    /// <summary>
    /// Starts the alarm in the built world, takes the guard jobs away, so that everybody answers the bell, and makes
    /// the ground of all zombies known.
    /// </summary>
    private static void Ring(FoundationSession session)
    {
        RunPublication root = Root(session: session);
        RunPopulation current = root.Population;
        long now = root.ElapsedMilliseconds;
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, population: new RunPopulation(
                survivors: [.. current.Survivors.Select(selector: row => row.Hostile ? row
                        : row with { Role = root.Definitions.InitialRole })], leases: current.Leases,
                issuedBindings: current.IssuedBindings, lastControlGeneration: current.LastControlGeneration),
                camp: root.Camp.WithWorks(works: root.Camp.Works.WithAlarm(alarm: new CampAlarm(rungAt: now,
                        quietSince: now))),
                campaign: root.Campaign.WithExplored(explored:
                        [new ExploredSpan { From = -300_000, To = 300_000 }])).ShouldBeTrue();
    }

    /// <summary>Is true for the scenes whose zombies come from the spawner and follow the campaign.</summary>
    private static bool Real(string name)
    {
        return Besieged(name: name) || name is RetreatMorning or SquadMorning;
    }

    /// <summary>Is true for the scenes in which every zombie attacks and the regular waves still run.</summary>
    private static bool Besieged(string name)
    {
        return name is SiegeNight or SiegeDay;
    }

    /// <summary>
    /// Opens a camp with both inner walls and towers of each side and the siege around it: 500 dead and 294 living
    /// zombies of the spawner in the mix and quality of the last stage. The six portals let the last six of 300 out in
    /// the first step. The morning scenes go on over the dawn until 1 s after it. There a defense wave starts just
    /// before the timed steps, and its portal has counted it.
    /// </summary>
    private static FoundationSession Siege(Scene scene)
    {
        FoundationSession session = Opened();
        session.Step(elapsedMilliseconds: scene.From);
        RunPublication root = Root(session: session);
        StageSettings stage = root.Definitions.Campaign.Progression.Stages[^1];
        CampaignWave[] waves = [.. root.Campaign.Portals.Select(selector: (portal, index) => Wave(stage: stage,
                source: portal.Id, trigger: index + 1, from: scene.From))];
        DueSpawn[] due = [.. Enumerable.Range(start: 0, count: scene.Corpses + scene.Zombies - waves.Length).Select(
                selector: index => new DueSpawn(wave: waves[index % waves.Length], index: index / waves.Length,
                        at: scene.From))];
        CampaignFrame spawned = ZombieSpawner.Spawn(frame: new CampaignFrame(moment: CampaignRootTests.Moment(
                root: root, duration: 0)), due: due);
        RunSurvivor[] zombies = [.. Placed(zombies: [.. spawned.Candidate.Population.Survivors.Where(predicate: row =>
                row.Hostile)], corpses: scene.Corpses)];
        RunSurvivor[] people = [.. Defenders(root: root, count: scene.Survivors)];
        RunPopulation current = root.Population;
        var population = new RunPopulation(survivors: [.. people.Concat(second: zombies).OrderBy(
                keySelector: row => row.Id, comparer: StringComparer.Ordinal)], leases: current.Leases,
                issuedBindings: current.IssuedBindings, lastControlGeneration: current.LastControlGeneration);
        RunWorld world = root.World.WithHostiles(hostiles: [.. zombies.Where(predicate: row => row.Health > 0)
                .Select(selector: row => new WorldHostile(id: row.Id, contact: root.World.ActorContact(
                        survivor: row)))]).WithDefenses(defenses: [.. root.World.Defenses, .. Works(
                                definitions: root.Definitions)]);
        RunInventory inventory = Armed(inventory: spawned.Candidate.Inventory, definitions: root.Definitions,
                people: people);
        ImmutableArray<DamageHit> hits = [.. zombies.Where(predicate: row => row.Health == 0).Select(
                selector: row => new DamageHit(sourceId: "survivor-02", targetId: row.Id, raw: 65, damage: 65,
                        healthBefore: 65, healthAfter: 0, at: root.ElapsedMilliseconds))];
        LootFrame frame = RunDeathAndLoot.ApplyDeaths(world: world, population: population, inventory: inventory,
                state: root.Loot, hits: hits);
        RunInventoryRules.IsValid(inventory: frame.Inventory, definitions: root.Definitions,
                population: frame.Population).ShouldBeTrue();
        CampaignWave defense = Defense(stage: stage);
        RunCampaign counted = Besieged(name: scene.Name) ? spawned.Campaign : spawned.Campaign.WithPortals(portals:
                [.. spawned.Campaign.Portals.Select(selector: portal => Same(left: portal.Id, right: defense.SourceId)
                        ? portal with { Defenses = 1 } : portal)]);
        RunCampaign campaign = counted.WithWaves(waves: Besieged(name: scene.Name) ? [.. waves]
                : [defense]).WithIssued(nextTrigger: waves.Length + 2,
                        lastZombie: spawned.Campaign.LastZombie, lastOrder: 2);
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, world: frame.World,
                population: frame.Population, inventory: frame.Inventory, combat: root.Combat.WithHits(hits: hits),
                loot: frame.Loot, camp: Fortified(camp: root.Camp, survivors: scene.Survivors), campaign: scene.Name
                        is SquadMorning ? Marching(campaign: campaign) : campaign).ShouldBeTrue();
        if (!Besieged(name: scene.Name))
        {
            session.Step(elapsedMilliseconds: 100);
            session.Step(elapsedMilliseconds: Morning);
        }

        return session;
    }

    /// <summary>Makes the regular wave of a portal that let 49 of 50 zombies out and has one left.</summary>
    private static CampaignWave Wave(StageSettings stage, string source, int trigger, long from)
    {
        return new CampaignWave
        {
            Id = "wave.regular.1." + source,
            Kind = WaveKind.Regular,
            SourceId = source,
            Trigger = trigger,
            TriggeredAt = from - 49_000,
            ReadyAt = from - 49_000,
            Inputs = Inputs(stage: stage, count: 50, window: 50_000),
            StartedAt = from - 49_000,
            Released = 49,
        };
    }

    /// <summary>Makes a defense wave that starts 900 ms after the dawn and lets one zombie out every 250 ms.</summary>
    private static CampaignWave Defense(StageSettings stage)
    {
        return new CampaignWave
        {
            Id = "wave.defense.right.portal.1.1",
            Kind = WaveKind.Defense,
            SourceId = "right.portal.1",
            Trigger = 7,
            TriggeredAt = Dawn - 100,
            ReadyAt = Dawn + 900,
            Inputs = Inputs(stage: stage, count: 20, window: 5000),
            StartedAt = null,
            Released = 0,
        };
    }

    private static WaveInputs Inputs(StageSettings stage, int count, long window)
    {
        return new WaveInputs
        {
            Stage = stage.Index,
            Count = count,
            WindowMs = window,
            Weights = stage.Weights.Weights,
            Quality = stage.Quality,
        };
    }

    /// <summary>Gives both squads eight archers and sends them to the first portal of their side.</summary>
    private static RunCampaign Marching(RunCampaign campaign)
    {
        AssaultOrder Order(SiteSide side, string name, int number, int first)
        {
            return new AssaultOrder
            {
                Id = $"assault.{name}.{number}",
                Side = side,
                PortalId = name + ".portal.1",
                Phase = AssaultPhase.Outbound,
                Members = [.. Enumerable.Range(start: 0, count: 8).Select(selector: index =>
                        RunPopulation.SurvivorId(ordinal: first + (2 * index)))],
                Payer = Carrier,
                StartedAt = Dawn - 100,
            };
        }

        return campaign.WithOrders(orders:
        [
            Order(side: SiteSide.Left, name: "left", number: 1, first: 16),
            Order(side: SiteSide.Right, name: "right", number: 2, first: 17),
        ]);
    }

    /// <summary>
    /// Puts the dead between 2 and 140 u. Of the living, archers and spitters stand 10 u before a wall and the first
    /// 150 others in the reach of a wall or a tower, all by turns on both sides. The rest is on its way from the
    /// portals.
    /// </summary>
    private static IEnumerable<RunSurvivor> Placed(RunSurvivor[] zombies, int corpses)
    {
        long[] contacts = [28_050, 78_050, 68_950];
        int near = 0;
        int far = 0;
        for (int index = 0; index < zombies.Length; index++)
        {
            RunSurvivor row = zombies[index];
            if (index < corpses)
            {
                yield return row with
                {
                    PositionSubunitsExact = Spread(index: index, count: corpses, near: 2, far: 140),
                    Health = 0,
                };
                continue;
            }

            long x = row.Role switch
            {
                "archer" or "spitter" => (index / 2 % 2 == 0 ? 37_000 : 87_000) + (index % 50 * 20),
                _ when near < 150 => contacts[near++ / 2 % contacts.Length],
                _ => Spread(index: 2 * far++, count: 300, near: 90, far: 260),
            };
            yield return row with
            {
                PositionSubunitsExact = index % 2 == 0 ? x : -x,
                Facing = index % 2 == 0 ? -1 : 1,
            };
        }
    }

    /// <summary>
    /// Lists the people: 14 melee warriors outside the first walls between the zombies, 16 archers behind these walls,
    /// ten gatherers and hunters, and 60 without a role in the camp. The player stands at the main building.
    /// </summary>
    private static IEnumerable<RunSurvivor> Defenders(RunPublication root, int count)
    {
        foreach (RunSurvivor row in People(root: root, count: count))
        {
            int ordinal = int.Parse(s: row.Id.AsSpan(start: "survivor-".Length),
                    provider: System.Globalization.CultureInfo.InvariantCulture);
            int side = ordinal % 2 == 0 ? -1 : 1;
            yield return ordinal switch
            {
                1 => row with { Role = "unassigned" },
                <= 15 => row with { Role = "melee-warrior", PositionSubunitsExact = side * (28_000 + ordinal * 100) },
                <= 31 => row with { Role = "warrior-archer", PositionSubunitsExact = side * (20_000 + ordinal * 50) },
                <= 41 => row with { Role = ordinal % 3 == 0 ? "hunter" : "gatherer" },
                _ => row with { Role = "unassigned" },
            };
        }
    }

    /// <summary>Gives everybody without clothes the outfit of <see cref="Outfitted"/>, and archers a bow.</summary>
    private static RunInventory Armed(RunInventory inventory, RunDefinitions definitions, RunSurvivor[] people)
    {
        string[] dressed = [.. inventory.Items.Select(selector: item => item.Location).OfType<Equipment>().Select(
                selector: place => place.SurvivorId).Distinct(comparer: StringComparer.Ordinal)];
        RunInventory outfitted = Outfitted(inventory: inventory, definitions: definitions, owners: people.Where(
                predicate: row => !dressed.Contains(value: row.Id, comparer: StringComparer.Ordinal)));
        long next = outfitted.NextItemId;
        var items = outfitted.Items.ToBuilder();
        foreach (RunSurvivor archer in people.Where(predicate: row => row.Role is "warrior-archer"))
        {
            items.RemoveAll(match: item => item.Location is Equipment place && Same(left: place.SurvivorId,
                    right: archer.Id) && place.Slot is "right-hand" or "left-hand");
            items.Add(item: Item(definitions: definitions, id: next++, definitionId: "IT-07", quantity: 1,
                    location: new Equipment(survivorId: archer.Id, slot: "right-hand")));
            items.Add(item: Item(definitions: definitions, id: next++, definitionId: "IT-02", quantity: 30,
                    location: new Equipment(survivorId: archer.Id, slot: "left-hand")));
        }

        return outfitted.WithItems(items: items.ToImmutable(), nextItemId: next);
    }

    /// <summary>Lists the first two walls and towers of each side as completed buildings.</summary>
    private static IEnumerable<WorldDefense> Works(RunDefinitions definitions)
    {
        return definitions.Camp.Sites.Walls.Concat(second: definitions.Camp.Sites.Towers).Where(predicate: site =>
                site.Ordinal <= 2).Select(selector: site => new WorldDefense(id: site.Id, contact: new WorldPoint(
                        x: site.XSubunits, y: 0), completed: true, living: true, isWall: site.BlocksZombies,
                        health: 2000, maximum: 2000));
    }

    /// <summary>Gives the sites of <see cref="Works"/> their third tier, with three archers on each tower.</summary>
    private static RunCamp Fortified(RunCamp camp, int survivors)
    {
        CampPeopleState people = camp.People;
        CampStructure[] structures = [.. camp.Sites.Structures.Select(selector: row =>
        {
            bool built = row.Kind is SiteKind.Wall or SiteKind.Tower && row.Id[^1] is '1' or '2';
            return built ? new CampStructure(id: row.Id, kind: row.Kind, side: row.Side, x: row.X, completedTier: 3,
                    lastCompletedTier: 3, order: null) : row;
        })];
        return camp.WithSites(sites: new CampSitesState(structures: [.. structures])).WithPeople(
                people: new CampPeopleState(nextRecruitOrdinal: Math.Max(val1: people.NextRecruitOrdinal,
                        val2: survivors + 1), activities: people.Activities, intents: people.Intents,
                        reservations: people.Reservations, jobChanges: people.JobChanges));
    }

    /// <summary>
    /// Checks that a scene with real zombies did what its name says, and that its last publication restores. Gives the
    /// bytes of that publication.
    /// </summary>
    private static byte[] Fought(FoundationSession session, RunPublication start, string name)
    {
        RunPublication root = Root(session: session);
        byte[] capture = session.CaptureRunSnapshot();
        FoundationSession restored = Opened();
        restored.TryRestoreRunSnapshot(data: capture, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: capture);
        root.Campaign.Portals.ShouldAllBe(elementPredicate: portal => portal.DestroyedAt == null);
        int living = root.Population.Survivors.Count(predicate: row => row.Hostile && row.Health > 0);
        int left = start.Campaign.Zombies.Length + (int)(root.Campaign.LastZombie - start.Campaign.LastZombie)
                - root.Campaign.Zombies.Length;
        int hurt = root.Population.Survivors.Count(predicate: row => !row.Hostile
                && row.Health < root.Definitions.MaximumHealth);
        int hauling = root.Camp.People.Activities.Count(predicate: row => row.Kind == CampActivityKind.Hauling);
        int shots = root.Combat.Arrows.Count(predicate: row => row.Hostile);
        decimal broken = start.World.Defenses.Sum(selector: row => row.Health) - root.World.Defenses.Sum(
                selector: row => row.Health);
        Report(line: FormattableString.Invariant(formattable: $"COST fight scene={name} living={living} left={left} ")
                + FormattableString.Invariant(formattable: $"dead={root.Loot.Deaths.Count} hurt={hurt} shots={shots} ")
                + FormattableString.Invariant(formattable: $"broken={broken} hauling={hauling} ")
                + FormattableString.Invariant(formattable: $"attackers={root.Camp.Guards.Attackers.Length} ")
                + FormattableString.Invariant(formattable: $"arrows={root.Combat.LastArrowId} ")
                + FormattableString.Invariant(formattable: $"items={root.Inventory.Items.Length}"));
        living.ShouldBeGreaterThan(expected: 270);
        if (Besieged(name: name))
        {
            SideAttacks.Of(campaign: root.Campaign, candidate: RunCampPolicy.Of(root: root)).ShouldBe(
                    expected: (true, true));
            (hauling > 0).ShouldBe(expected: name is SiegeDay);
            root.Camp.Guards.Attackers.ShouldNotBeEmpty(customMessage: "nobody struck a tower");
            (shots, hurt).ShouldSatisfyAllConditions(conditions:
            [
                pair => pair.shots.ShouldBeGreaterThan(expected: 0), pair => pair.hurt.ShouldBeGreaterThan(expected: 0),
            ]);
            root.Loot.Deaths.Count.ShouldBeGreaterThan(expected: start.Loot.Deaths.Count);
            left.ShouldBe(expected: 0);
        }
        else
        {
            left.ShouldBeGreaterThan(expected: 0);
            hauling.ShouldBeGreaterThan(expected: 0);
            root.Campaign.Waves.ShouldHaveSingleItem().Released.ShouldBeGreaterThan(expected: 0);
            root.Campaign.Orders.Length.ShouldBe(expected: name is SquadMorning ? 2 : 0);
        }

        return capture;
    }

    /// <summary>Gives the same root at a later instant, for the parts that act at the end of a step.</summary>
    private static RunPublication At(RunPublication root, long now)
    {
        return new RunPublication(snapshot: root.Snapshot, world: root.World, elapsedMilliseconds: now,
                definitions: root.Definitions, population: root.Population, inventory: root.Inventory,
                combat: root.Combat, loot: root.Loot, succession: root.Succession, camp: root.Camp,
                campaign: root.Campaign);
    }

    /// <summary>Spreads rows evenly between two distances from the main building, by turns on both sides.</summary>
    private static long Spread(int index, int count, int near, int far)
    {
        long distance = (near * RunWorld.SubunitsPerUnit)
                + ((far - near) * RunWorld.SubunitsPerUnit * index / count);
        return index % 2 == 0 ? distance : -distance;
    }

    private static RunSurvivor Zombie(RunDefinitions definitions, string id, long x, decimal health)
    {
        return new RunSurvivor(id: id, positionSubunits: x, facing: x < 0 ? 1 : -1, health: health,
                stamina: definitions.MaximumStamina, role: "zombie") with
        { Hostile = true };
    }

    /// <summary>
    /// Lists the camp's people between -9 and 9 u: of ten, four melee warriors, three archers, a gatherer, a hunter
    /// and one without a role. The starting survivors keep their outfit; the others carry nothing.
    /// </summary>
    private static IEnumerable<RunSurvivor> People(RunPublication root, int count)
    {
        return Enumerable.Range(start: 1, count: count).Select(selector: ordinal =>
        {
            string id = RunPopulation.SurvivorId(ordinal: ordinal);
            string role = (ordinal % 10) switch
            {
                0 or 1 or 2 or 3 => "melee-warrior",
                4 or 5 or 6 => "warrior-archer",
                7 => "gatherer",
                8 => "hunter",
                _ => "unassigned",
            };
            long x = -9000 + (18_000L * (ordinal - 1) / count);
            RunSurvivor? known = root.Population.Survivors.FirstOrDefault(predicate: row => Same(left: row.Id,
                    right: id));
            var added = new RunSurvivor(id: id, positionSubunits: x, facing: 1, health: root.Definitions.MaximumHealth,
                    stamina: root.Definitions.MaximumStamina, role: role);
            return (known ?? added) with { PositionSubunitsExact = x, Role = role };
        });
    }

    /// <summary>Gives each owner a shirt, trousers with 3 money inside, boots and a wooden club.</summary>
    private static RunInventory Outfitted(RunInventory inventory, RunDefinitions definitions,
            IEnumerable<RunSurvivor> owners)
    {
        var items = inventory.Items.ToBuilder();
        long next = inventory.NextItemId;
        (string id, string slot)[] outfit =
                [("IT-11", "torso-clothing"), ("IT-12", "legs"), ("IT-17", "boots"), ("IT-04", "right-hand")];
        foreach (RunSurvivor owner in owners)
        {
            foreach ((string id, string slot) in outfit)
            {
                items.Add(item: Item(definitions: definitions, id: next++, definitionId: id, quantity: 1,
                        location: new Equipment(survivorId: owner.Id, slot: slot)));
                if (Same(left: id, right: "IT-12"))
                {
                    items.Add(item: Item(definitions: definitions, id: next, definitionId: "IT-01", quantity: 3,
                            location: Cell(container: next - 1, x: 0)));
                    next++;
                }
            }
        }

        return inventory.WithItems(items: items.ToImmutable(), nextItemId: next);
    }

    private static InventoryItem Item(RunDefinitions definitions, long id, string definitionId, int quantity,
            InventoryLocation location)
    {
        ItemDefinition rule = definitions.Items[definitionId];
        return new InventoryItem(id: id, definitionId: definitionId, quantity: quantity,
                condition: rule.MaximumCondition, location: location, storageGrid: rule.Storage);
    }

    private static ContainerCell Cell(long container, int x, int y = 0)
    {
        return new ContainerCell(containerId: container, x: x, y: y, rotated: false,
                footprint: new GridSize(width: 1, height: 1));
    }

    /// <summary>
    /// Publishes one intent toward the camp for every living zombie, or none. It publishes nothing when the intents
    /// already stand, so it adds the same revisions in every version of the code.
    /// </summary>
    private static void Walk(FoundationSession session, bool walking)
    {
        RunPublication root = Root(session: session);
        CampPeopleState people = root.Camp.People;
        CampIntent[] standing = [.. people.Intents.Where(predicate: row => IsZombie(id: row.SurvivorId))];
        CampIntent[] wanted = [.. root.Population.Survivors.Where(predicate: row => walking && row.Hostile
                && row.Health > 0).Select(selector: row => new CampIntent(survivorId: row.Id,
                        direction: row.PositionSubunitsExact > 0 ? -1 : 1))];
        if (standing.SequenceEqual(second: wanted))
        {
            return;
        }

        ImmutableArray<CampIntent> intents = [.. people.Intents.Where(predicate: row =>
                !IsZombie(id: row.SurvivorId)).Concat(second: wanted).OrderBy(keySelector: row => row.SurvivorId,
                        comparer: StringComparer.Ordinal)];
        session.Revisions.TryPublish(participants: root.Snapshot.Participants,
                camp: root.Camp.WithPeople(people: people.WithIntents(intents: intents))).ShouldBeTrue();
    }

    private static bool IsZombie(string id)
    {
        return id.StartsWith(value: "zombie-", comparisonType: StringComparison.Ordinal);
    }

    private static StashCell Stash(int x)
    {
        return new StashCell(page: 0, x: x, y: 0, rotated: false, footprint: new GridSize(width: 1, height: 1));
    }

    /// <summary>
    /// Lists an empty pouch in the stash (1), trousers of a corpse with one free row (2) and with no free cell (3), a
    /// worn backpack with money in its first cell and below the second (4), and three items on the ground:
    /// arrows (50), money (51) and a bow (52).
    /// </summary>
    private static RunInventory Containers(RunDefinitions definitions)
    {
        InventoryItem Row(long id, string definitionId, InventoryLocation location)
        {
            return Item(definitions: definitions, id: id, definitionId: definitionId, quantity: 1, location: location);
        }

        var ground = new Ground(pileId: "run.pile.1");
        return Listed(items:
        [
            Row(id: 31, definitionId: "IT-02", location: new ContainerCell(containerId: 3, x: 1, y: 0, rotated: false,
                    footprint: new GridSize(width: 1, height: 2))),
            Row(id: 50, definitionId: "IT-02", location: ground), Row(id: 51, definitionId: "IT-01", location: ground),
            Row(id: 52, definitionId: "IT-07", location: ground),
            Row(id: 1, definitionId: "IT-22", location: new StashCell(page: 0, x: 0, y: 0, rotated: false,
                    footprint: new GridSize(width: 1, height: 2))),
            Row(id: 2, definitionId: "IT-12", location: new CorpseEquipment(corpseId: "run.corpse.1", slot: "legs")),
            Row(id: 3, definitionId: "IT-12", location: new CorpseEquipment(corpseId: "run.corpse.2", slot: "legs")),
            Row(id: 4, definitionId: "IT-23", location: new Equipment(survivorId: Carrier, slot: "backpack")),
            Row(id: 21, definitionId: "IT-01", location: Cell(container: 2, x: 0, y: 1)),
            Row(id: 32, definitionId: "IT-01", location: Cell(container: 3, x: 0)),
            Row(id: 33, definitionId: "IT-01", location: Cell(container: 3, x: 0, y: 1)),
            Row(id: 41, definitionId: "IT-01", location: Cell(container: 4, x: 0)),
            Row(id: 42, definitionId: "IT-01", location: Cell(container: 4, x: 1, y: 1)),
        ]);
    }

    /// <summary>Gets the first free cell and compares it with the plain search.</summary>
    private static ContainerCell? SameCell(RunInventory inventory, RunDefinitions definitions, InventoryItem container,
            InventoryItem item)
    {
        ContainerCell? cell = RunCombatRefill.CellIn(inventory: inventory, definitions: definitions,
                container: container, item: item);
        cell.ShouldBe(expected: PlainCell(inventory: inventory, rule: definitions.Items[item.DefinitionId],
                container: container, item: item), customMessage: $"container {container.Id} item {item.DefinitionId}");
        return cell;
    }

    /// <summary>Searches the first free cell of the container by the squares that other items take.</summary>
    private static ContainerCell? PlainCell(RunInventory inventory, ItemDefinition rule, InventoryItem container,
            InventoryItem item)
    {
        if (container.StorageGrid is not { } bounds || container.Id == item.Id)
        {
            return null;
        }

        var taken = new HashSet<(int x, int y)>();
        foreach (InventoryItem other in inventory.Items)
        {
            if (other.Id != item.Id && other.Location is ContainerCell place && place.ContainerId == container.Id)
            {
                taken.UnionWith(other: Squares(cell: place));
            }
        }

        GridSize size = rule.Footprint;
        bool turns = rule.Rotatable && size.Width != size.Height;
        for (int place = 0; place < bounds.Width * bounds.Height * 2; place++)
        {
            bool rotated = place % 2 == 1;
            var cell = new ContainerCell(containerId: container.Id, x: place / 2 % bounds.Width,
                    y: place / 2 / bounds.Width, rotated: rotated,
                    footprint: rotated ? new GridSize(width: size.Height, height: size.Width) : size);
            if ((turns || !rotated) && Squares(cell: cell).All(predicate: square => square.x < bounds.Width
                    && square.y < bounds.Height && !taken.Contains(item: square)))
            {
                return cell;
            }
        }

        return null;
    }

    private static IEnumerable<(int x, int y)> Squares(ContainerCell cell)
    {
        return Enumerable.Range(start: 0, count: cell.Footprint.Width * cell.Footprint.Height).Select(selector: index =>
                (cell.X + (index % cell.Footprint.Width), cell.Y + (index / cell.Footprint.Width)));
    }

    /// <summary>Gets the level limit that a placement case saved, or null for a case without a saved layout.</summary>
    private static int? SavedLevels(RunDefinitions definitions, string name)
    {
        return name switch
        {
            "saved stack at its old limit" => definitions.MaximumContainerLevels,
            "container above a higher saved limit" => definitions.MaximumContainerLevels + 1,
            "container at a lower saved limit" => 1,
            _ => null,
        };
    }

    /// <summary>
    /// Makes the inventory of one placement case. A shirt has two cells, and a stack of berries holds ten. The nested
    /// pouch is the third container level, which is the deepest that the rules allow, and it has the lowest ID.
    /// </summary>
    private static RunInventory Packed(RunDefinitions definitions, string name)
    {
        InventoryItem Worn(long id, string definitionId, string slot)
        {
            return Item(definitions: definitions, id: id, definitionId: definitionId, quantity: 1,
                    location: new Equipment(survivorId: Carrier, slot: slot));
        }

        InventoryItem Berries(long id, int quantity)
        {
            return Item(definitions: definitions, id: id, definitionId: "IT-08", quantity: quantity,
                    location: Cell(container: 1, x: (int)id - 2));
        }

        InventoryItem shirt = Worn(id: 1, definitionId: "IT-11", slot: "torso-clothing");
        InventoryItem Pouch(long id, long container)
        {
            return Item(definitions: definitions, id: id, definitionId: "IT-22", quantity: 1,
                    location: new ContainerCell(containerId: container, x: 0, y: 0, rotated: false,
                            footprint: definitions.Items["IT-22"].Footprint));
        }

        ImmutableArray<InventoryItem> items = name switch
        {
            "full containers" => [shirt, Berries(id: 2, quantity: 10), Berries(id: 3, quantity: 10)],
            "cargo stack with room" or "personal stack with room" or "any stack with room"
                    or "exhausted counter with a cargo stack" or "saved stack at its old limit" =>
                    [Berries(id: 3, quantity: 9), shirt, Berries(id: 2, quantity: 10)],
            "free container beside a full one" =>
            [
                Worn(id: 1, definitionId: "IT-21", slot: "belt"), Worn(id: 20, definitionId: "IT-12", slot: "legs"),
                .. Enumerable.Range(start: 0, count: 8).Select(selector: index => Item(definitions: definitions,
                        id: 2 + index, definitionId: "IT-08", quantity: 10, location: Cell(container: 1, x: index % 4,
                                y: index / 4))),
            ],
            "no container" => [Worn(id: 1, definitionId: "IT-17", slot: "boots")],
            "dead survivor" => [],
            "container at a lower saved limit" => [Worn(id: 30, definitionId: "IT-23", slot: "backpack")],
            "food in the deepest container" or "container in the deepest container"
                    or "container above a higher saved limit" =>
            [
                Worn(id: 30, definitionId: "IT-23", slot: "backpack"), Pouch(id: 20, container: 30),
                Pouch(id: 10, container: 20),
            ],
            _ => [shirt],
        };
        ItemDefinition berries = definitions.Items["IT-08"];
        var saved = new ItemDefinition(id: berries.Id, footprint: berries.Footprint, maxStack: 9,
                weightKilograms: berries.WeightKilograms, rotatable: berries.Rotatable, slot: berries.Slot,
                storage: berries.Storage, maximumCondition: berries.MaximumCondition, appearance: berries.Appearance);
        return new RunInventory(items: items, stashGrid: definitions.StashGrid, stashPageCount: 1,
                nextItemId: name.StartsWith(value: "exhausted", comparisonType: StringComparison.Ordinal)
                        ? long.MaxValue : 100,
                savedLayout: SavedLevels(definitions: definitions, name: name) is { } limit ? new RunSavedLayout(
                        maximumContainerLevels: limit, legacyStash: false,
                        definitions: definitions, items: ImmutableDictionary<long, (ItemDefinition definition,
                                bool legacy)>.Empty.Add(key: 3, value: (saved, true))) : null);
    }

    /// <summary>
    /// Lists items with every hard case of a parent walk: a pouch with money in a backpack, money in a corpse's
    /// trousers, a pouch in a pile, a missing container and a cycle of two bags. Two items stand before their parents.
    /// </summary>
    private static ImmutableArray<InventoryItem> Nested(RunDefinitions definitions)
    {
        return
        [
            Item(definitions: definitions, id: 9, definitionId: "IT-01", quantity: 5,
                    location: Cell(container: 3, x: 0)),
            Item(definitions: definitions, id: 1, definitionId: "IT-23", quantity: 1,
                    location: new Equipment(survivorId: "survivor-01", slot: "backpack")),
            Item(definitions: definitions, id: 3, definitionId: "IT-22", quantity: 1,
                    location: Cell(container: 1, x: 0)),
            Item(definitions: definitions, id: 12, definitionId: "IT-01", quantity: 7,
                    location: Cell(container: 5, x: 0)),
            Item(definitions: definitions, id: 5, definitionId: "IT-12", quantity: 1,
                    location: new CorpseEquipment(corpseId: "run.corpse.1", slot: "legs")),
            Item(definitions: definitions, id: 4, definitionId: "IT-17", quantity: 1,
                    location: new CorpseEquipment(corpseId: "run.corpse.1", slot: "boots")),
            Item(definitions: definitions, id: 6, definitionId: "IT-22", quantity: 1,
                    location: new Ground(pileId: "run.pile.2")),
            Item(definitions: definitions, id: 7, definitionId: "IT-08", quantity: 2,
                    location: Cell(container: 6, x: 0)),
            Item(definitions: definitions, id: 20, definitionId: "IT-01", quantity: 1,
                    location: Cell(container: 99, x: 0)),
            Item(definitions: definitions, id: 21, definitionId: "IT-22", quantity: 1,
                    location: Cell(container: 22, x: 0)),
            Item(definitions: definitions, id: 22, definitionId: "IT-22", quantity: 1,
                    location: Cell(container: 21, x: 0)),
            Item(definitions: definitions, id: 23, definitionId: "IT-01", quantity: 1,
                    location: Cell(container: 22, x: 0)),
            Item(definitions: definitions, id: 2, definitionId: "IT-03", quantity: 1,
                    location: new Equipment(survivorId: "survivor-01", slot: "left-hand")),
            Item(definitions: definitions, id: 8, definitionId: "IT-03", quantity: 1,
                    location: new Equipment(survivorId: "survivor-02", slot: "left-hand")),
        ];
    }

    /// <summary>
    /// Lists rows that repeat an ID of <see cref="Nested"/>: worn by another survivor, in a slot that is already taken,
    /// inside a container that its own ID holds, and in another loot source.
    /// </summary>
    private static ImmutableArray<InventoryItem> Repeated(RunDefinitions definitions)
    {
        return
        [
            Item(definitions: definitions, id: 1, definitionId: "IT-23", quantity: 1,
                    location: new Equipment(survivorId: "survivor-02", slot: "backpack")),
            Item(definitions: definitions, id: 2, definitionId: "IT-03", quantity: 1,
                    location: new Equipment(survivorId: "survivor-02", slot: "left-hand")),
            Item(definitions: definitions, id: 1, definitionId: "IT-23", quantity: 1,
                    location: Cell(container: 3, x: 1)),
            Item(definitions: definitions, id: 9, definitionId: "IT-01", quantity: 5,
                    location: Cell(container: 5, x: 1)),
            Item(definitions: definitions, id: 7, definitionId: "IT-08", quantity: 2,
                    location: new Ground(pileId: "run.pile.3")),
        ];
    }

    private static RunInventory Listed(ImmutableArray<InventoryItem> items)
    {
        return new RunInventory(items: items, stashGrid: new GridSize(width: 10, height: 10), stashPageCount: 1,
                nextItemId: 100);
    }

    /// <summary>Compares every lookup of the inventory with a plain scan over its items.</summary>
    private static void SameLookups(RunInventory inventory)
    {
        foreach (long id in inventory.Items.Select(selector: item => item.Id).Append(element: 98))
        {
            inventory.Find(itemId: id).ShouldBeSameAs(expected: Scan(inventory: inventory, id: id));
            InventoryItem[]? path = Scan(inventory: inventory, id: id) is { } item
                    ? Trace(inventory: inventory, item: item) : null;
            inventory.PathTo(itemId: id)?.Items.ToArray().ShouldBe(expected: path);
            (inventory.PathTo(itemId: id) is null).ShouldBe(expected: path is null);
        }

        string[] owners = [.. inventory.Items.Select(selector: item => item.Location).OfType<Equipment>()
                .Select(selector: place => place.SurvivorId).Append(element: "nobody")
                .Distinct(comparer: StringComparer.Ordinal)];
        foreach (string owner in owners)
        {
            inventory.CarriedBy(survivorId: owner).ShouldBe(expected: inventory.Items.Where(predicate: item =>
                    Trace(inventory: inventory, item: item)?[^1].Location is Equipment place
                            && Same(left: place.SurvivorId, right: owner)));
            foreach (string slot in RunDefinitions.EquipmentSlots)
            {
                inventory.Equipped(survivorId: owner, slot: slot).ShouldBeSameAs(expected: inventory.Items
                        .FirstOrDefault(predicate: item => item.Location is Equipment place
                                && Same(left: place.SurvivorId, right: owner) && Same(left: place.Slot, right: slot)));
            }
        }

        string[] sources = [.. inventory.Items.Select(selector: item => Source(location: item.Location))
                .OfType<string>().Append(element: "nothing").Distinct(comparer: StringComparer.Ordinal)];
        foreach (string source in sources)
        {
            inventory.HasLoot(id: source).ShouldBe(expected: inventory.Items.Any(predicate: item =>
                    Same(left: Source(location: item.Location), right: source)));
            RunCampLoot.At(inventory: inventory, sourceId: source).ShouldBe(expected: inventory.Items
                    .Where(predicate: item => Scan(inventory: inventory, id: item.Id) is { } first
                            && Trace(inventory: inventory, item: first) is { } path
                            && Same(left: Source(location: path[^1].Location), right: source))
                    .OrderBy(keySelector: item => item.Id));
        }
    }

    /// <summary>
    /// Puts the idle haulers at six places in the camp and adds two piles, one of them nearer than any
    /// corpse. The corpses lie at 20 u and farther.
    /// </summary>
    private static CampBundle Littered(RunPublication root)
    {
        RunDefinitions definitions = root.Definitions;
        RunInventory dressed = Dressed(root: root);
        long next = dressed.NextItemId;
        InventoryItem[] litter =
        [
            Item(definitions: definitions, id: next, definitionId: "IT-01", quantity: 40,
                    location: new Ground(pileId: "run.pile.901")),
            Item(definitions: definitions, id: next + 1, definitionId: "IT-02", quantity: 5,
                    location: new Ground(pileId: "run.pile.901")),
            Item(definitions: definitions, id: next + 2, definitionId: "IT-08", quantity: 3,
                    location: new Ground(pileId: "run.pile.902")),
        ];
        WorldAnchor[] piles =
        [
            new WorldAnchor(id: "run.pile.901", contact: new WorldPoint(x: -14_000, y: 0), kind: WorldAccess.Pile),
            new WorldAnchor(id: "run.pile.902", contact: new WorldPoint(x: 90_000, y: 0), kind: WorldAccess.Pile),
        ];
        RunWorld world = root.World.WithAnchors(anchors: [.. root.World.Anchors, .. piles]);
        RunPopulation population = root.Population;
        CampPeopleState people = root.Camp.People;
        foreach ((string id, int index) in _haulers.Select(selector: (id, index) => (id, index)))
        {
            RunSurvivor row = population.Survivors.Single(predicate: known => Same(left: known.Id, right: id));
            long x = -7500 + (3000 * index);
            population = population.Replace(previous: row, current: row with { PositionSubunitsExact = x });
            people = people.WithActivity(activity: Idle(survivorId: id));
        }

        RunInventory inventory = dressed.WithItems(items: [.. dressed.Items, .. litter], nextItemId: next + 3);
        return new CampBundle(camp: root.Camp.WithPeople(people: people), population: population, inventory: inventory,
                world: world, combat: root.Combat);
    }

    /// <summary>
    /// Gives an outfit to everybody who has none. A run starts with six people, and the ones that a scene adds wear
    /// nothing, so they could carry nothing.
    /// </summary>
    private static RunInventory Dressed(RunPublication root)
    {
        return Outfitted(inventory: root.Inventory, definitions: root.Definitions, owners: root.Population.Survivors
                .Where(predicate: row => row.Health > 0 && root.Inventory.Equipped(survivorId: row.Id,
                        slot: "torso-clothing") is null));
    }

    /// <summary>
    /// Runs one haul pass with a shared board and one in which each person gets a new board, and compares the people
    /// and the items. No item has two reservations.
    /// </summary>
    private static CampBundle SamePass(CampBundle bundle, CampInterval interval)
    {
        CampBundle shared = Pass(bundle: bundle, interval: interval, board: new HaulBoard());
        CampBundle alone = Pass(bundle: bundle, interval: interval, board: null);
        JsonSerializer.Serialize(value: RunCampPeople.Capture(state: shared.Camp.People)).ShouldBe(expected:
                JsonSerializer.Serialize(value: RunCampPeople.Capture(state: alone.Camp.People)));
        shared.Inventory.Items.ShouldBe(expected: alone.Inventory.Items);
        shared.Camp.People.Reservations.Select(selector: row => row.ItemId).ShouldBeUnique();
        return shared;
    }

    private static InventoryItem Changed(InventoryItem item, int quantity, InventoryLocation location)
    {
        return new InventoryItem(id: item.Id, definitionId: item.DefinitionId, quantity: quantity,
                condition: item.Condition, location: location, storageGrid: item.StorageGrid);
    }

    private static string Place(InventoryItem item)
    {
        return item.Location switch
        {
            Ground pile => pile.PileId,
            CorpseEquipment worn => $"{worn.CorpseId}/{worn.Slot}",
            GridCell cell => FormattableString.Invariant(formattable: $"{cell.Grid.id}/{cell.X}/{cell.Y}"),
            _ => throw new InvalidOperationException(message: "Nobody offers what a person carries."),
        };
    }

    /// <summary>Writes each offered source with its rank and the ID, quantity and place of each item.</summary>
    private static string Offered(HaulBoard board, RunDefinitions definitions, CampBundle bundle)
    {
        return string.Join(separator: ' ', values: board.Choices(bundle: bundle, definitions: definitions, x: 0,
                permits: _ => true).Select(selector: row =>
                        $"{row.anchor.Id}:{row.rank}:{string.Join(separator: ',', values:
                                row.available.Select(selector: item => $"{item.Id}x{item.Quantity}@{Place(item: item)}"
                                ))}"));
    }

    private static CampBundle Pass(CampBundle bundle, CampInterval interval, HaulBoard? board)
    {
        foreach (string id in _haulers)
        {
            RunSurvivor survivor = bundle.Population.Survivors.Single(predicate: row => Same(left: row.Id, right: id));
            var context = new CampPolicyContext(candidate: bundle, interval: interval, night: false, nightfallAt: null,
                    board: board);
            CampPolicyOutcome? outcome = HaulDuty.Decide(context: context, survivor: survivor, activity:
                    bundle.Camp.People.ActivityOf(survivorId: id) ?? Idle(survivorId: id));
            bundle = outcome is null ? bundle : RunCampPolicy.Apply(context: context, survivor: survivor,
                    outcome: outcome);
        }

        return bundle;
    }

    private static CampActivity Idle(string survivorId)
    {
        return new CampActivity(survivorId: survivorId, kind: CampActivityKind.Idle, targetId: null, stage: 0,
                reason: null, cargo: [], decidedAt: null);
    }

    private static RunSurvivor Walked(RunPublication root, RunWorld world, RunSurvivor row, long duration)
    {
        return RunLocomotion.Advance(survivor: row, definitions: root.Definitions, inventory: root.Inventory,
                world: world, intent: new FoundationHeldIntent(sequence: 0, direction: 1), generation: 0,
                previous: 100_000, current: 100_000 + duration);
    }

    private static long[] Unclaimed(RunInventory inventory, RunDefinitions definitions, CampPeopleState people,
            string source)
    {
        return [.. RunCampLoot.Available(inventory: inventory, definitions: definitions, people: people,
                sourceId: source).Select(selector: item => item.Id)];
    }

    /// <summary>
    /// Lists the source's items that no reservation claims, in (rank, ID) order, by a walk for each pair of items.
    /// </summary>
    private static long[] Plain(RunInventory inventory, RunDefinitions definitions, long[] reserved, string source)
    {
        long[] Around(long id)
        {
            return Scan(inventory: inventory, id: id) is { } item && Trace(inventory: inventory, item: item) is { } path
                    && Same(left: Source(location: path[^1].Location), right: source)
                    ? [.. path.Select(selector: step => step.Id)] : [];
        }

        return [.. inventory.Items.Where(predicate: item => Around(id: item.Id).Length > 0
                && !reserved.Any(predicate: id => Around(id: item.Id).Contains(value: id)
                        || Around(id: id).Contains(value: item.Id)))
                .OrderBy(keySelector: item => RunCampLoot.Rank(definitions: definitions, item: item))
                .ThenBy(keySelector: item => item.Id).Select(selector: item => item.Id)];
    }

    private static string? Source(InventoryLocation location)
    {
        return location switch
        {
            Ground pile => pile.PileId,
            CorpseEquipment corpse => corpse.CorpseId,
            _ => null,
        };
    }

    private static InventoryItem? Scan(RunInventory inventory, long id)
    {
        foreach (InventoryItem item in inventory.Items)
        {
            if (item.Id == id)
            {
                return item;
            }
        }

        return null;
    }

    /// <summary>Walks from the item to its outermost container; null for a missing parent or a cycle.</summary>
    private static InventoryItem[]? Trace(RunInventory inventory, InventoryItem item)
    {
        var path = new List<InventoryItem>();
        for (InventoryItem? step = item; step is not null && path.All(predicate: seen => seen.Id != step.Id);)
        {
            path.Add(item: step);
            if (step.Location is not ContainerCell cell)
            {
                return [.. path];
            }

            step = Scan(inventory: inventory, id: cell.ContainerId);
        }

        return null;
    }

    private static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    /// <summary>One world of the measurement: its start time, sizes and steps.</summary>
    private sealed record Scene
    {
        internal Scene(string name, long from, int survivors, int zombies, int corpses, bool walking)
        {
            Name = name;
            From = from;
            Survivors = survivors;
            Zombies = zombies;
            Corpses = corpses;
            Walking = walking;
        }

        internal string Name { get; init; }
        internal long From { get; init; }
        internal int Survivors { get; init; }
        internal int Zombies { get; init; }
        internal int Corpses { get; init; }
        internal bool Walking { get; init; }
        internal int Steps { get; init; }
        internal long Milliseconds { get; init; }
    }
}
