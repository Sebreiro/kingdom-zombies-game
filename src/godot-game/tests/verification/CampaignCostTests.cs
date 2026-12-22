using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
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
/// runs in <see cref="CampSerialGroup"/>, so its times do not measure the load of other classes.
/// </summary>
[Trait("Tier", "1")]
[Collection(name: nameof(CampSerialGroup))]
public sealed class CampaignCostTests
{
    /// <summary>
    /// Each fixed scene steps through its plan. Every sampled capture restores in a fresh session and gives the same
    /// bytes again; the measurement writes one digest line for each of the five samples. People haul
    /// in the morning scene.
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
            scene = scene with { Survivors = 12, Zombies = 6, Corpses = corpses, Steps = 10 };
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
    /// The measurement times 60 steps of 16 ms after 8 warm-up steps and writes the median, the worst step and the
    /// allocated memory of one step. Without <c>KZ_CAMPAIGN_COST</c> it does nothing.
    /// </summary>
    [Theory]
    [InlineData("night")]
    [InlineData("night-corpses")]
    public void CampaignCost_Steps_AreMeasured(string name)
    {
        if (CostFile is null)
        {
            return;
        }

        Scene scene = Timed(name: name);
        FoundationSession session = Build(scene: scene);
        (double median, double worst, double megabytes) = Time(session: session, scene: scene, warm: 8, count: 60);
        Report(line: FormattableString.Invariant(formattable:
                $"COST step scene={name} median_ms={median:F2} worst_ms={worst:F2} allocated_mb={megabytes:F2}"));
    }

    private const long Night = 600_000;
    private const long Morning = 1000;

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
        return Digested(name: name) with { Milliseconds = 16 };
    }

    private static (double median, double worst, double megabytes) Time(FoundationSession session, Scene scene,
            int warm, int count)
    {
        var costs = new List<double>();
        long allocated = 0;
        for (int step = 0; step < warm + count; step++)
        {
            Walk(session: session, walking: scene.Walking);
            long before = GC.GetAllocatedBytesForCurrentThread();
            long started = Stopwatch.GetTimestamp();
            session.Step(elapsedMilliseconds: scene.Milliseconds);
            double cost = Stopwatch.GetElapsedTime(startingTimestamp: started).TotalMilliseconds;
            if (step >= warm)
            {
                costs.Add(item: cost);
                allocated += GC.GetAllocatedBytesForCurrentThread() - before;
            }
        }

        costs.Sort();
        return (costs[costs.Count / 2], costs[^1], allocated / (1024d * 1024d * count));
    }

    private static FoundationSession Opened()
    {
        return new FoundationSession(sessionId: "cost", playerId: "host", actorId: "actor",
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
        return session;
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

    private static ContainerCell Cell(long container, int x)
    {
        return new ContainerCell(containerId: container, x: x, y: 0, rotated: false,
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

        internal string Name { get; }
        internal long From { get; init; }
        internal int Survivors { get; init; }
        internal int Zombies { get; init; }
        internal int Corpses { get; init; }
        internal bool Walking { get; init; }
        internal int Steps { get; init; }
        internal long Milliseconds { get; init; }
    }
}
