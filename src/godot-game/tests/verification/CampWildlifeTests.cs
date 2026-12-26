using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Resources;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves persistent daily wildlife: animal-owned meat, dawn admission within the living cap, friendly-arrow hits,
/// carcass piles and flight from camp characters, with the seven R07 edges E040 to E046.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampWildlifeTests
{
    /// <summary>Real animal meat publishes, stays out of every view, round-trips and becomes ground loot.</summary>
    [Fact]
    public void WildlifeTracer_AnimalMeat_StaysHiddenUntilLooted()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        RunWorld world = CampSeamTests.Root(session: session).World;
        WorldPoint ground = Ground(session: session);
        session.TryReplaceRunWorld(candidate: world.WithAnchors(anchors: [.. world.Anchors.Select(selector: anchor =>
                anchor.Kind == WorldAccess.Stash ? new WorldAnchor(id: anchor.Id, contact: ground,
                        kind: anchor.Kind) : anchor)])).ShouldBeTrue();
        SeedRabbit(session: session);
        string before = PublicWorld(session: session);
        long money = Hud(session: session).Money;
        long meat = Mint(session: session);
        InventoryItem item = session.Inventory.Find(itemId: meat).ShouldNotBeNull();
        (item.DefinitionId, item.Quantity, item.Condition).ShouldBe(expected: ("IT-10", 2, (decimal?)null));
        item.Location.ShouldBe(expected: new AnimalBody(animalId: Rabbit));
        session.Population.Survivors.SelectMany(selector: survivor => session.Inventory.CarriedBy(
                survivorId: survivor.Id)).Select(selector: carried => carried.Id).ShouldNotContain(expected: meat);
        PublicWorld(session: session).ShouldBe(expected: before);
        Hud(session: session).Money.ShouldBe(expected: money);
        Dispatch(session: session, sequence: 1,
                command: InventoryRequests.SelectTarget(target: ("Stash", RunWorld.StashId)))
                .ShouldBe(expected: "Ready");
        Views(session: session).Select(selector: view => view.scope).Intersect(second: ["own", "nearby", "external"],
                comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 3);
        long[] visible = ViewIds(session: session);
        visible.ShouldContain(expected: session.Inventory.Equipped(survivorId: SurvivorsMeleeTests.Owner,
                slot: "torso-clothing").ShouldNotBeNull().Id);
        visible.ShouldNotContain(expected: meat);
        byte[] data = session.CaptureRunSnapshot();
        FoundationSession restored = SurvivorsInventoryTests.Start();
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        restored.Inventory.Find(itemId: meat).ShouldNotBeNull().Location.ShouldBe(expected: item.Location);
        world = CampSeamTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithAnchors(anchors: world.Anchors.Add(item: new WorldAnchor(
                id: Remains, contact: ground, kind: WorldAccess.Pile)))).ShouldBeTrue();
        session.TryEditInventory(edit: (inventory, _, _) => inventory.MoveAnimalRemains(animalId: Rabbit,
                pileId: Remains)).ShouldBeTrue();
        InventoryItem moved = session.Inventory.Find(itemId: meat).ShouldNotBeNull();
        (moved.Quantity, moved.Location).ShouldBe(expected: (2, (InventoryLocation)new Ground(
                pileId: Remains)));
        InventoryReadback.Nearby(rows: Scope(session: session, scope: "nearby").rows)
                .ShouldContain(expected: ("Pile", Remains));
        Dispatch(session: session, sequence: 2, command: InventoryRequests.SelectTarget(target: ("Pile", Remains)))
                .ShouldBe(expected: "Ready");
        Scope(session: session, scope: "external").rows.Select(selector: row => row.GetProperty(propertyName: "Id")
                .GetInt64()).ShouldContain(expected: meat);
        byte[] looted = session.CaptureRunSnapshot();
        CampSeamTests.Load(data: looted).CaptureRunSnapshot().ShouldBe(expected: looted);
    }

    /// <summary>Minting splits by the maximum stack, numbers consecutively and refuses bad input untouched.</summary>
    [Fact]
    public void AnimalMeat_MintStacks_SplitByMaximumStack()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        RunInventory inventory = session.Inventory;
        ItemDefinition meat = session.Definitions.Items["IT-10"];
        meat.MaxStack.ShouldBe(expected: 5);
        var body = new AnimalBody(animalId: Rabbit);
        RunInventory minted = inventory.MintStacks(definition: meat, quantity: 12, location: body);
        long first = inventory.NextItemId;
        (long, int, InventoryLocation)[] expected =
        [
            (first, 5, body), (first + 1, 5, body), (first + 2, 2, body),
        ];
        minted.Items.Skip(count: inventory.Items.Length).Select(selector: item => (item.Id, item.Quantity,
                item.Location)).ShouldBe(expected: expected);
        minted.NextItemId.ShouldBe(expected: first + 3);
        minted.Items.Take(count: inventory.Items.Length).ShouldBe(expected: inventory.Items);
        Should.Throw<ArgumentOutOfRangeException>(actual: () => inventory.MintStacks(definition: meat, quantity: 0,
                location: body));
        Should.Throw<ArgumentException>(actual: () => inventory.MintStacks(definition: meat, quantity: 1,
                location: RunItemTransfer.Stash(definition: meat, page: 0, x: 0, y: 0)));
        Should.Throw<ArgumentException>(actual: () => inventory.MintStacks(definition: meat, quantity: 1,
                location: RunItemTransfer.Container(definition: meat, containerId: 1, x: 0, y: 0)));
        RunInventory high = inventory.WithItems(items: inventory.Items, nextItemId: long.MaxValue - 2);
        Should.Throw<OverflowException>(actual: () => high.MintStacks(definition: meat, quantity: 12, location: body));
        (high.NextItemId, high.Items.Length).ShouldBe(expected: (long.MaxValue - 2, inventory.Items.Length));
        inventory.NextItemId.ShouldBe(expected: first);
    }

    /// <summary>Malformed or orphaned animal meat in a snapshot rejects and keeps the previous publication.</summary>
    [Fact]
    public void AnimalMeat_MalformedLocations_RejectAtomically()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        SeedRabbit(session: session);
        long meat = Mint(session: session);
        byte[] baseline = session.CaptureRunSnapshot();
        JsonObject berries = Items(root: JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject())
                .Select(selector: node => node.ShouldNotBeNull().AsObject())
                .First(predicate: node => node["DefinitionId"]?.GetValue<string>() is "IT-08");
        Action<JsonObject>[] edits =
        [
            root => Location(root: root, id: meat)["Slot"] = "left-hand",
            root => Location(root: root, id: meat)["GridId"] = 0,
            root => Location(root: root, id: meat)["X"] = 0,
            root => Location(root: root, id: meat)["Y"] = 0,
            root => Location(root: root, id: meat)["Rotated"] = false,
            root => Location(root: root, id: meat)["Footprint"] = JsonNode.Parse(json: """{"Width":1,"Height":1}"""),
            root =>
            {
                JsonObject item = Item(root: root, id: meat);
                item["DefinitionId"] = "IT-08";
                item["Condition"] = berries["Condition"]?.DeepClone();
                item["Storage"] = berries["Storage"]?.DeepClone();
                item["Layout"] = berries["Layout"].ShouldNotBeNull().DeepClone();
                item["Quantity"] = 1;
            },
            root => Location(root: root, id: meat)["TargetId"] = "",
            root => Location(root: root, id: meat)["TargetId"] = " ",
            root => Location(root: root, id: meat)["TargetId"] = "rabbit\u0001",
        ];
        foreach (Action<JsonObject> edit in edits)
        {
            Reject(session: session, baseline: baseline, edit: edit);
        }

        Reject(session: session, baseline: baseline, edit: root => Location(root: root, id: meat)["TargetId"] =
                "ghost").ShouldContain(expected: "RUN_SNAPSHOT_ANIMAL_OWNERSHIP");
    }

    /// <summary>The opening dawn of an authored camp admits every zone batch, each animal owning its meat.</summary>
    [Fact]
    public void WildlifeDawn_AuthoredCamp_AdmitsBatchWithOwnMeat()
    {
        FoundationSession session = Authored();
        RunPublication start = CampSeamTests.Root(session: session);
        start.Camp.Resources.Animals.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 0);
        RunPublication root = CampSeamTests.Root(session: session);
        CampResourcesState resources = root.Camp.Resources;
        (resources.Animals.Length, resources.WildlifeDay, resources.WildlifeDraw).ShouldBe(expected: (18, 1, 18L));
        Dawned(session: session, day: 1);
        foreach (CampAnimal animal in resources.Animals)
        {
            InventoryItem meat = Meat(session: session, animalId: animal.Id).ShouldHaveSingleItem();
            (meat.DefinitionId, meat.Quantity).ShouldBe(expected: ("IT-10", animal.Species is "rabbit" ? 2 : 5));
            animal.Facing.ShouldBe(expected: animal.Zone.StartsWith(value: "left.", comparisonType:
                    StringComparison.Ordinal) ? 1 : -1);
        }

        session.Inventory.NextItemId.ShouldBe(expected: start.Inventory.NextItemId + 18);
        WildlifeRows(session: session).ShouldBe(expected: [.. resources.Animals.OrderBy(keySelector: animal =>
                animal.Id, comparer: StringComparer.Ordinal).Select(selector: animal => (animal.Id, animal.Species,
                        animal.X, animal.Facing))]);
        root.World.ShouldBeSameAs(expected: start.World);
        root.Combat.ShouldBeSameAs(expected: start.Combat);
        (root.Succession.Seed, root.Succession.DrawPosition).ShouldBe(expected: (start.Succession.Seed,
                start.Succession.DrawPosition));
        FoundationSession empty = Authored(definitions: Configured(edits: Cap(cap: 0)));
        empty.Step(elapsedMilliseconds: 0);
        RunPublication other = CampSeamTests.Root(session: empty);
        root.Population.Survivors.ShouldBe(expected: other.Population.Survivors);
        root.Population.Leases.ShouldBe(expected: other.Population.Leases);
    }

    /// <summary>E040: the living cap skips additions at the day-2 dawn and never deletes earlier animals.</summary>
    [Fact]
    public void Phase07_E040_LivingCapSkipsAdditionsAndKeepsAnimals()
    {
        FoundationSession session = Authored();
        session.Step(elapsedMilliseconds: 0);
        Dawned(session: session, day: 1);
        string[] opening = [.. Animals(session: session).Select(selector: animal => animal.Id)];
        opening.Length.ShouldBe(expected: 18);
        session.Step(elapsedMilliseconds: 900_000);
        Dawned(session: session, day: 2);
        string[] added = [.. Animals(session: session).Select(selector: animal => animal.Id).Except(second: opening,
                comparer: StringComparer.Ordinal)];
        string[] expected = [.. Batch(zone: "left.wildlife.1", day: 2), .. Batch(zone: "left.wildlife.2", day: 2)];
        added.ShouldBe(expected: expected);
        Animals(session: session).Length.ShouldBe(expected: 24);
        (string, decimal, int, decimal, string)[] kept = Snapshot(session: session);
        session.Step(elapsedMilliseconds: 900_000);
        Dawned(session: session, day: 3);
        Snapshot(session: session).ShouldBe(expected: kept);
    }

    /// <summary>E041: caps of 4, 5 and 6 fill the first zone and then part of the second in species order.</summary>
    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void Phase07_E041_PartialBatchesFollowRemainingPlaces(int cap)
    {
        FoundationSession session = Authored(definitions: Configured(edits: Cap(cap: cap)));
        session.Step(elapsedMilliseconds: 0);
        Dawned(session: session, day: 1);
        string[] expected = [.. Batch(zone: "left.wildlife.1", day: 1), .. Batch(zone: "left.wildlife.2", day: 1)
                .Take(count: cap - 3)];
        Animals(session: session).Select(selector: animal => animal.Id).ShouldBe(expected: expected);
        (string, decimal, int, decimal, string)[] admitted = Snapshot(session: session);
        long next = session.Inventory.NextItemId;
        long draw = CampSeamTests.Root(session: session).Camp.Resources.WildlifeDraw;
        session.Step(elapsedMilliseconds: 1000);
        Snapshot(session: session).ShouldBe(expected: admitted);
        session.Inventory.NextItemId.ShouldBe(expected: next);
        CampSeamTests.Root(session: session).Camp.Resources.WildlifeDraw.ShouldBe(expected: draw);
    }

    /// <summary>E042: a dawn with nothing to admit changes nothing but counts; plain sessions never admit.</summary>
    [Fact]
    public void Phase07_E042_EmptyBatchCreatesNothingButCounts()
    {
        (string path, string oldValue, string newValue)[] zero =
        [
            (FoodPath, "\"rabbit\": 2,", "\"rabbit\": 0,"), (FoodPath, "\"deer\": 1", "\"deer\": 0"),
            (SitesPath, "\"rabbit\": 2,", "\"rabbit\": 0,"), (SitesPath, "\"deer\": 1", "\"deer\": 0"),
        ];
        foreach (RunDefinitions definitions in new[] { Configured(edits: Cap(cap: 0)), Configured(edits: zero) })
        {
            FoundationSession session = Authored(definitions: definitions);
            RunInventory items = session.Inventory;
            session.Step(elapsedMilliseconds: 0);
            Dawned(session: session, day: 1);
            CampResourcesState resources = CampSeamTests.Root(session: session).Camp.Resources;
            (resources.Animals.Length, resources.WildlifeDraw).ShouldBe(expected: (0, 0L));
            session.Inventory.NextItemId.ShouldBe(expected: items.NextItemId);
            session.Inventory.Items.ShouldBe(expected: items.Items);
            WildlifeRows(session: session).ShouldBeEmpty();
        }

        FoundationSession plain = SurvivorsMeleeTests.Start();
        CampResourcesState initial = CampSeamTests.Root(session: plain).Camp.Resources;
        foreach (long step in new long[] { 900_000, 900_000, 1 })
        {
            plain.Step(elapsedMilliseconds: step);
        }

        RunPublication root = CampSeamTests.Root(session: plain);
        root.Camp.Clock.Day.ShouldBe(expected: 3);
        root.Camp.Resources.ShouldBeSameAs(expected: initial);
        (initial.WildlifeDay, initial.WildlifeDraw, initial.Animals.Length).ShouldBe(expected: (0, 0L, 0));
    }

    /// <summary>E043: zones and species admit in stable order with placements from the wildlife stream.</summary>
    [Fact]
    public void Phase07_E043_ZonesAndSpeciesAdmitInStableOrder()
    {
        FoundationSession session = Authored();
        SuccessionState succession = CampSeamTests.Root(session: session).Succession;
        session.Step(elapsedMilliseconds: 0);
        RunPublication root = CampSeamTests.Root(session: session);
        WildlifeZone[] zones = [.. root.Definitions.Camp.Sites.WildlifeZones.OrderBy(keySelector: zone =>
                zone.Id, comparer: StringComparer.Ordinal)];
        string[] ids = [.. zones.SelectMany(selector: zone => Batch(zone: zone.Id, day: 1))];
        ids.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 18);
        CampAnimal[] animals = [.. root.Camp.Resources.Animals];
        animals.Select(selector: animal => animal.Id).ShouldBe(expected: ids);
        var random = new ReplayRandom(seed: root.Camp.Resources.WildlifeSeed,
                runtimeContract: ReplayRandom.PinnedRuntimeContract, drawPosition: 0);
        for (int index = 0; index < animals.Length; index++)
        {
            WildlifeZone zone = zones[index / 3];
            decimal low = zone.CenterSubunits - (zone.WidthSubunits / 2);
            animals[index].X.ShouldBe(expected: low + (random.Draw() % (zone.WidthSubunits + 1)));
            animals[index].X.ShouldBeInRange(from: low, to: zone.CenterSubunits + (zone.WidthSubunits / 2));
            decimal.Truncate(d: animals[index].X).ShouldBe(expected: animals[index].X);
        }

        WildlifeRows(session: session).Select(selector: row => row.id).ShouldBe(expected: [.. ids.Order(
                comparer: StringComparer.Ordinal)]);
        (root.Succession.Seed, root.Succession.DrawPosition).ShouldBe(expected: (succession.Seed,
                succession.DrawPosition));
        (string path, string oldValue, string newValue)[] swap =
        [
            .. Cap(cap: 4), (FoodPath, "\"rabbit\": 2,", "\"@R@\""), (FoodPath, "\"deer\": 1", "\"rabbit\": 2"),
            (FoodPath, "\"@R@\"", "\"deer\": 1,"), (SitesPath, "\"rabbit\": 2,", "\"@R@\""),
            (SitesPath, "\"deer\": 1", "\"rabbit\": 2"), (SitesPath, "\"@R@\"", "\"deer\": 1,"),
        ];
        FoundationSession deerFirst = Authored(definitions: Configured(edits: swap));
        deerFirst.Step(elapsedMilliseconds: 0);
        string[] expected =
        [
            "left.wildlife.1.d1.deer.1", "left.wildlife.1.d1.rabbit.1", "left.wildlife.1.d1.rabbit.2",
            "left.wildlife.2.d1.deer.1",
        ];
        Animals(session: deerFirst).Select(selector: animal => animal.Id).ShouldBe(expected: expected);
    }

    /// <summary>E045: loading is not dawn, and each dawn's batch is applied exactly once across restores.</summary>
    [Fact]
    public void Phase07_E045_RestoredDawnAdmitsOnce()
    {
        FoundationSession original = Authored();
        original.Step(elapsedMilliseconds: 0);
        original.Step(elapsedMilliseconds: 899_999);
        byte[] before = original.CaptureRunSnapshot();
        FoundationSession restored = Restored(data: before);
        restored.CaptureRunSnapshot().ShouldBe(expected: before);
        original.Step(elapsedMilliseconds: 1);
        restored.Step(elapsedMilliseconds: 1);
        Dawned(session: restored, day: 2);
        Animals(session: restored).Length.ShouldBe(expected: 24);
        Snapshot(session: restored).ShouldBe(expected: Snapshot(session: original));
        byte[] after = restored.CaptureRunSnapshot();
        FoundationSession again = Restored(data: after);
        again.CaptureRunSnapshot().ShouldBe(expected: after);
        long next = again.Inventory.NextItemId;
        long draw = CampSeamTests.Root(session: again).Camp.Resources.WildlifeDraw;
        again.Step(elapsedMilliseconds: 1);
        Animals(session: again).Length.ShouldBe(expected: 24);
        again.Inventory.NextItemId.ShouldBe(expected: next);
        CampSeamTests.Root(session: again).Camp.Resources.WildlifeDraw.ShouldBe(expected: draw);
        const string Removed = "left.wildlife.1.d2.rabbit.1";
        JsonObject edited = JsonNode.Parse(utf8Json: after).ShouldNotBeNull().AsObject();
        JsonArray processed = CampSeamTests.Section(root: edited, name: "Clock")["Processed"].ShouldNotBeNull()
                .AsArray();
        processed.Remove(item: processed.Single(predicate: node => node?.GetValue<string>() is
                "dawn.2.introduce-wildlife"));
        JsonArray animals = CampSeamTests.Rows(root: edited, section: "Resources", name: "Animals");
        animals.Remove(item: animals.Single(predicate: node => node?["Id"]?.GetValue<string>() is Removed));
        long meat = Meat(session: restored, animalId: Removed).Single().Id;
        Items(root: edited).Remove(item: Item(root: edited, id: meat));
        FoundationSession partial = Restored(data: Encoding.UTF8.GetBytes(s: edited.ToJsonString()));
        next = partial.Inventory.NextItemId;
        partial.Step(elapsedMilliseconds: 1);
        Dawned(session: partial, day: 2);
        Animals(session: partial).Any(predicate: animal => StringComparer.Ordinal.Equals(x: animal.Id, y: Removed))
                .ShouldBeFalse();
        Animals(session: partial).Length.ShouldBe(expected: 23);
        partial.Inventory.NextItemId.ShouldBe(expected: next);
    }

    /// <summary>Admitted animals never join the population, People rows, ordinals, targets or succession.</summary>
    [Fact]
    public void WildlifeExclusion_AdmittedAnimals_StayOutOfSurvivorSystems()
    {
        FoundationSession session = Authored();
        FoundationSession empty = Authored(definitions: Configured(edits: Cap(cap: 0)));
        RunWorld world = CampSeamTests.Root(session: session).World;
        session.Step(elapsedMilliseconds: 0);
        empty.Step(elapsedMilliseconds: 0);
        RunPublication root = CampSeamTests.Root(session: session);
        RunPublication other = CampSeamTests.Root(session: empty);
        root.Camp.Resources.Animals.Length.ShouldBe(expected: 18);
        root.Population.Survivors.ShouldBe(expected: other.Population.Survivors);
        root.Population.Leases.ShouldBe(expected: other.Population.Leases);
        RunCampPeople.Rows(root: root).ShouldBe(expected: RunCampPeople.Rows(root: other));
        RunCampPeople.Capacity(root: root).ShouldBe(expected: RunCampPeople.Capacity(root: other));
        root.World.ShouldBeSameAs(expected: world);
        root.World.Hostiles.ShouldBe(expected: other.World.Hostiles);
        (root.Succession.Seed, root.Succession.DrawPosition).ShouldBe(expected: (other.Succession.Seed,
                other.Succession.DrawPosition));
        (_, JsonElement published) = session.ReadRunPublic().ShouldNotBeNull();
        string[] actors = [.. published.GetProperty(propertyName: "Actors").EnumerateArray().Select(selector: actor =>
                actor.GetProperty(propertyName: "Id").GetString() ?? "")];
        string[] nearby = [.. InventoryReadback.Nearby(rows: Scope(session: session, scope: "nearby").rows)
                .Select(selector: target => target.id)];
        foreach (CampAnimal animal in root.Camp.Resources.Animals)
        {
            actors.Contains(value: animal.Id, comparer: StringComparer.Ordinal).ShouldBeFalse();
            nearby.Contains(value: animal.Id, comparer: StringComparer.Ordinal).ShouldBeFalse();
            Should.Throw<System.IO.InvalidDataException>(actual: () => CampProjections.SurvivorOrdinal(
                    survivorId: animal.Id)).Message.ShouldBe(expected: "RUN_CAMP_ORDINAL");
        }
    }

    /// <summary>Forged animals and wildlife days reject at restore and keep the previous publication.</summary>
    [Fact]
    public void WildlifeSnapshot_ForgedAnimals_RejectAtomically()
    {
        FoundationSession session = Authored();
        session.Step(elapsedMilliseconds: 0);
        byte[] baseline = session.CaptureRunSnapshot();
        const string Target = "left.wildlife.1.d1.rabbit.1";
        long meat = Meat(session: session, animalId: Target).Single().Id;
        string longId = string.Empty.PadRight(totalWidth: 121, paddingChar: 'w');
        (Action<JsonObject> edit, string problem)[] cases =
        [
            (root => Animal(root: root, id: Target)["Species"] = "wolf", "WILDLIFE_SPECIES"),
            (root => Animal(root: root, id: Target)["Health"] = 15.001m, "WILDLIFE_HEALTH"),
            (root => Animal(root: root, id: Target)["X"] = 320_001, "WILDLIFE_POSITION"),
            (root => CampSeamTests.Section(root: root, name: "Resources")["WildlifeDay"] = -1, "WILDLIFE_DAY"),
            (root => CampSeamTests.Section(root: root, name: "Resources")["WildlifeDay"] = 2, "WILDLIFE_DAY"),
            (root => root["World"].ShouldNotBeNull()["Blockers"].ShouldNotBeNull().AsArray().Add(item: JsonNode.Parse(
                    json: """
                    {"Id":"carcass.left.wildlife.1.d1.rabbit.1","Minimum":{"X":200000,"Y":0},
                    "Maximum":{"X":200100,"Y":100}}
                    """)), "WILDLIFE_CARCASS"),
            (root =>
            {
                Animal(root: root, id: Target)["Id"] = longId;
                Location(root: root, id: meat)["TargetId"] = longId;
            }, "WILDLIFE_CARCASS"),
        ];
        foreach ((Action<JsonObject> edit, string problem) in cases)
        {
            Reject(session: session, baseline: baseline, edit: edit).ShouldContain(
                    expected: "RUN_SNAPSHOT_CAMP_" + problem);
        }
    }

    /// <summary>A friendly arrow kills a rabbit, whose own meat becomes a lootable carcass pile.</summary>
    [Fact]
    public void WildlifeHits_FriendlyArrows_KillAndLeaveCarcass()
    {
        FoundationSession session = Hunting();
        Place(session: session, animalId: FirstRabbit, x: -11_000);
        InventoryItem meat = Meat(session: session, animalId: FirstRabbit).ShouldHaveSingleItem();
        Shoot(session: session, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 500);
        RunPublication root = CampSeamTests.Root(session: session);
        ProjectileImpact impact = root.Combat.Impacts.ShouldHaveSingleItem();
        (impact.Kind, impact.TargetId, impact.Damage).ShouldBe(expected: (ProjectileKind.Wildlife, FirstRabbit,
                15m));
        Animals(session: session).Any(predicate: animal => StringComparer.Ordinal.Equals(x: animal.Id,
                y: FirstRabbit)).ShouldBeFalse();
        WildlifeRows(session: session).Any(predicate: row => StringComparer.Ordinal.Equals(x: row.id,
                y: FirstRabbit)).ShouldBeFalse();
        string carcass = CampWildlifeResources.CarcassId(animalId: FirstRabbit);
        InventoryItem moved = session.Inventory.Find(itemId: meat.Id).ShouldNotBeNull();
        (moved.Quantity, moved.Location).ShouldBe(expected: (2, (InventoryLocation)new Ground(
                pileId: carcass)));
        RunWorld world = root.World;
        WorldAnchor anchor = world.Anchors.Single(predicate: item => StringComparer.Ordinal.Equals(x: item.Id,
                y: carcass));
        (anchor.Kind, anchor.Contact).ShouldBe(expected: (WorldAccess.Pile, new WorldPoint(
                x: world.Origin.X - 11_000, y: world.Origin.Y + world.GroundContactSubunits)));
        (_, JsonElement published) = session.ReadRunPublic().ShouldNotBeNull();
        published.GetProperty(propertyName: "Loot").EnumerateArray().Count(predicate: row => StringComparer.Ordinal
                .Equals(x: row.GetProperty(propertyName: "Id").GetString(), y: carcass) && StringComparer.Ordinal
                        .Equals(x: row.GetProperty(propertyName: "Kind").GetString(), y: "Pile")).ShouldBe(expected: 1);
        InventoryReadback.Nearby(rows: Scope(session: session, scope: "nearby").rows).Count(predicate: target =>
                target == ("Pile", carcass)).ShouldBe(expected: 1);
    }

    /// <summary>Stale impacts, restores and empty intervals never apply a wildlife hit twice.</summary>
    [Fact]
    public void WildlifeHits_EmptyOrRepeatedSteps_ApplyOnce()
    {
        FoundationSession session = Hunting();
        CampHuntTests.Park(session: session);
        Place(session: session, animalId: FirstRabbit, x: -11_000);
        Shoot(session: session, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 500);
        RunPublication hit = CampSeamTests.Root(session: session);
        session.Step(elapsedMilliseconds: 0);
        RunPublication after = CampSeamTests.Root(session: session);
        after.Combat.Impacts.Count(predicate: item => item.Kind == ProjectileKind.Wildlife).ShouldBe(expected: 1);
        after.Camp.Resources.ShouldBeSameAs(expected: hit.Camp.Resources);
        after.Inventory.Items.ShouldBe(expected: hit.Inventory.Items);
        after.World.Anchors.ShouldBe(expected: hit.World.Anchors);
        FoundationSession restored = Restored(data: session.CaptureRunSnapshot());
        (string, decimal, int, decimal, string)[] animals = Snapshot(session: restored);
        restored.Step(elapsedMilliseconds: 1);
        Snapshot(session: restored).ShouldBe(expected: animals);
        CampSeamTests.Root(session: restored).Inventory.Items.ShouldBe(expected: hit.Inventory.Items);
        FoundationSession deer = Hunting();
        Place(session: deer, animalId: FirstDeer, x: -11_000);
        Shoot(session: deer, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        deer.Step(elapsedMilliseconds: 500);
        RunPublication root = CampSeamTests.Root(session: deer);
        root.Combat.Impacts.ShouldHaveSingleItem().Damage.ShouldBe(expected: 22);
        Animals(session: deer).Single(predicate: animal => StringComparer.Ordinal.Equals(x: animal.Id, y: FirstDeer))
                .Health.ShouldBe(expected: 18);
        var lethal = new ProjectileImpact(arrowId: 1, targetId: FirstDeer, kind: ProjectileKind.Wildlife,
                at: root.ElapsedMilliseconds, damage: 18, hit: null, sourceId: SurvivorsMeleeTests.Owner,
                sourceKind: DamageSourceKind.Survivor);
        var candidate = new CampBundle(camp: root.Camp, population: root.Population, inventory: root.Inventory,
                world: root.World, combat: root.Combat.WithFlight(arrows: [], impacts: [lethal]));
        RunCampResources.Advance(candidate: candidate, interval: new CampInterval(
                previous: root.ElapsedMilliseconds, now: root.ElapsedMilliseconds, definitions: root.Definitions))
                .ShouldBeSameAs(expected: candidate);
    }

    /// <summary>An animal admitted at a dawn inside the step flees only for the part after that dawn.</summary>
    [Fact]
    public void WildlifeFlee_AnimalsAdmittedMidStep_FleeOnlyAfterDawn()
    {
        FoundationSession session = Authored();
        session.Step(elapsedMilliseconds: 0);
        RunPublication root = CampSeamTests.Root(session: session);
        var clock = new CampClockState(day: 2, night: false, phaseStartedAt: 900_000, phaseEndsAt: 1_500_000,
                processed: []);
        CampAnimal fresh = Prey(id: "left.wildlife.1.d2.rabbit.1", species: "rabbit", day: 2,
                x: -10_000);
        CampAnimal older = Prey(id: "right.wildlife.1.d1.rabbit.1", species: "rabbit", day: 1,
                x: -6_000);
        CampBundle candidate = Flight(root: root, animals: [fresh, older], characterX: -8_000);
        candidate = candidate.WithCamp(camp: candidate.Camp.WithClock(clock: clock));
        CampBundle result = RunCampResources.Advance(candidate: candidate, interval: new CampInterval(
                previous: 899_750, now: 900_250, definitions: root.Definitions));
        result.Camp.Resources.Animals.Select(selector: animal => (animal.Id, animal.X, animal.Facing))
                .ShouldBe(expected: [(fresh.Id, -11_000m, -1), (older.Id, -4_000m, 1)]);
        result.Population.ShouldBeSameAs(expected: candidate.Population);
        result.Combat.ShouldBeSameAs(expected: candidate.Combat);
        result.World.ShouldBeSameAs(expected: candidate.World);
    }

    /// <summary>E044: placement, health, meat, flight distances and hit damage keep exact values.</summary>
    [Fact]
    public void Phase07_E044_ValuesKeepExactPrecision()
    {
        FoundationSession session = Authored();
        session.Step(elapsedMilliseconds: 0);
        RunPublication root = CampSeamTests.Root(session: session);
        foreach (CampAnimal animal in root.Camp.Resources.Animals)
        {
            WildlifeZone zone = root.Definitions.Camp.Sites.WildlifeZones.Single(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.Id, y: animal.Zone));
            animal.X.ShouldBeInRange(from: zone.CenterSubunits - 7_500m, to: zone.CenterSubunits + 7_500m);
            decimal.Truncate(d: animal.X).ShouldBe(expected: animal.X);
            animal.Health.ShouldBe(expected: animal.Species is "rabbit" ? 15m : 40m);
            InventoryItem meat = Meat(session: session, animalId: animal.Id).ShouldHaveSingleItem();
            (meat.DefinitionId, meat.Quantity).ShouldBe(expected: ("IT-10", animal.Species is "rabbit" ? 2 : 5));
        }

        Fled(root: root, species: "rabbit", gap: 2_000, milliseconds: [250]).ShouldBe(expected: 3_000);
        Fled(root: root, species: "deer", gap: 2_000, milliseconds: [250]).ShouldBe(expected: 3_125);
        Fled(root: root, species: "rabbit", gap: 8_000, milliseconds: [250]).ShouldBe(expected: 8_001);
        Fled(root: root, species: "rabbit", gap: 8_001, milliseconds: [250]).ShouldBe(expected: 8_001);
        Fled(root: root, species: "rabbit", gap: 2_000, milliseconds: [2_000]).ShouldBe(expected: 8_001);
        Fled(root: root, species: "rabbit", gap: 2_000, milliseconds: [.. Enumerable.Repeat(element: 250L, count: 8)])
                .ShouldBe(expected: 8_001);
        FoundationSession rabbit = Hunting();
        Place(session: rabbit, animalId: FirstRabbit, x: -11_000);
        Shoot(session: rabbit, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        rabbit.Step(elapsedMilliseconds: 500);
        CampSeamTests.Root(session: rabbit).Combat.Impacts.ShouldHaveSingleItem().Damage.ShouldBe(expected: 15);
        FoundationSession deer = Hunting();
        Place(session: deer, animalId: FirstDeer, x: -11_000);
        decimal[] damage = [.. Enumerable.Range(start: 1, count: 2).Select(selector: sequence =>
        {
            Shoot(session: deer, sequence: sequence, drawn: sequence > 1).Status
                    .ShouldBe(expected: CombatStatus.Accepted);
            deer.Step(elapsedMilliseconds: 500);
            decimal recorded = CampSeamTests.Root(session: deer).Combat.Impacts.ShouldHaveSingleItem().Damage;
            deer.Step(elapsedMilliseconds: 2_000);
            return recorded;
        })];
        damage.ShouldBe(expected: [22m, 18m]);
        Animals(session: deer).Any(predicate: animal => StringComparer.Ordinal.Equals(x: animal.Id, y: FirstDeer))
                .ShouldBeFalse();
    }

    /// <summary>E046: simultaneous arrows apply one contact, hostile arrows pass, and a same-step dawn waits.</summary>
    [Fact]
    public void Phase07_E046_ConcurrentHitsAndDawnResolveOnce()
    {
        CheckSharedRabbit();
        CheckHostileArrow();
        CheckKillAtDawn();
    }

    /// <summary>A guest receives exactly the host's wildlife rows at the same revision.</summary>
    [Fact]
    public void WildlifeProjection_HostAndGuest_MatchAtSameRevision()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampClockTests.Read(edits:
        [
            (CampClockTests.TimePath, "\"daylightSeconds\": 600", "\"daylightSeconds\": 2"),
            (CampClockTests.TimePath, "\"nightSeconds\": 300", "\"nightSeconds\": 1"),
            (CampClockTests.TimePath, "\"eveningLeadSeconds\": 45", "\"eveningLeadSeconds\": 1"),
        ]));
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationSession host = SurvivorsPublicationTests.Session(coordinator: room.Host);
        Dictionary<long, string> published = [];
        List<int> counts = [];
        Publish(published: published, session: host);
        for (int step = 0; step < 7; step++)
        {
            room.Exchange(sender: 2, guest: guest, elapsed: 500);
            Publish(published: published, session: host);
            FoundationRunReadback readback = guest.ReadRunRender().ShouldNotBeNull();
            JsonElement rows = readback.World.ShouldNotBeNull().GetProperty(propertyName: "Wildlife");
            published.TryGetValue(key: readback.Roster.Revision, value: out string? expected).ShouldBeTrue();
            rows.GetRawText().ShouldBe(expected: expected);
            counts.Add(item: rows.GetArrayLength());
        }

        CampSeamTests.Root(session: host).ElapsedMilliseconds.ShouldBe(expected: 3_500);
        counts.ShouldContain(expected: 18);
        counts[^1].ShouldBe(expected: 24);
    }

    internal static WorldPoint Ground(FoundationSession session)
    {
        RunPublication root = CampSeamTests.Root(session: session);
        RunWorld world = root.World;
        return new WorldPoint(x: world.ActorContact(survivor: SurvivorsMeleeTests.Survivor(session: session)).X,
                y: world.Origin.Y + world.GroundContactSubunits);
    }

    internal static string Reject(FoundationSession session, byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject changes = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: changes);
        RunPublication before = CampSeamTests.Root(session: session);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: changes.ToJsonString()),
                error: out string? error).ShouldBeFalse(customMessage: changes.ToJsonString());
        CampSeamTests.Root(session: session).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
        return error.ShouldNotBeNull();
    }

    internal static JsonArray Items(JsonObject root)
    {
        return root["Inventory"].ShouldNotBeNull()["Items"].ShouldNotBeNull().AsArray();
    }

    internal static JsonObject Item(JsonObject root, long id)
    {
        return Items(root: root).Select(selector: node => node.ShouldNotBeNull().AsObject())
                .Single(predicate: node => node["Id"].ShouldNotBeNull().GetValue<long>() == id);
    }

    internal static FoundationSession Authored(RunDefinitions? definitions = null)
    {
        return new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor", secret: "combat",
                world: RunWorld.Foundation, definitions: definitions, authoredCamp: true);
    }

    internal static RunDefinitions Configured(params (string path, string oldValue, string newValue)[] edits)
    {
        return RunDefinitions.Load(read: CampClockTests.Read(edits: edits));
    }

    internal static (string path, string oldValue, string newValue)[] Cap(int cap)
    {
        string text = cap.ToString(provider: CultureInfo.InvariantCulture);
        return
        [
            (RunPath, "\"livingWildlifeCap\": 24,", "\"livingWildlifeCap\": " + text + ","),
            (FoodPath, "\"livingCap\": 24,", "\"livingCap\": " + text + ","),
        ];
    }

    internal static ImmutableArray<CampAnimal> Animals(FoundationSession session)
    {
        return CampSeamTests.Root(session: session).Camp.Resources.Animals;
    }

    internal static InventoryItem[] Meat(FoundationSession session, string animalId)
    {
        var body = new AnimalBody(animalId: animalId);
        return [.. session.Inventory.Items.Where(predicate: item => item.Location == body)];
    }

    internal static (string id, string species, decimal x, int facing)[] WildlifeRows(FoundationSession session)
    {
        (_, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        return [.. world.GetProperty(propertyName: "Wildlife").EnumerateArray().Select(selector: row => (
                row.GetProperty(propertyName: "Id").GetString() ?? "",
                row.GetProperty(propertyName: "Species").GetString() ?? "",
                row.GetProperty(propertyName: "X").GetDecimal(), row.GetProperty(propertyName: "Facing").GetInt32()))];
    }

    internal static FoundationSession Hunting(RunDefinitions? definitions = null)
    {
        FoundationSession session = Authored(definitions: definitions);
        session.Step(elapsedMilliseconds: 0);
        ArmBow(session: session, owner: SurvivorsMeleeTests.Owner, count: 2);
        return session;
    }

    internal static void Place(FoundationSession session, string animalId, decimal x)
    {
        JsonObject root = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        Animal(root: root, id: animalId)["X"] = x;
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out string? error)
                .ShouldBeTrue(customMessage: error);
    }

    /// <summary>
    /// Releases the bow without a draw, so the animals have no time to flee before the arrow leaves; at 3 u it needs
    /// about 0.4 s of flight. A drawn shot reaches the animals that already fled.
    /// </summary>
    internal static CombatOutcome Shoot(FoundationSession session, long sequence, bool drawn = false)
    {
        return drawn ? BowShots.Loose(session: session, sequence: sequence, aim: AnimalAim(session: session, share: 1))
                : session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                        aim: AnimalAim(session: session));
    }

    private const string Rabbit = "right.wildlife.1.d1.rabbit.1";
    private const string Remains = "tracer.remains";
    private const string FirstRabbit = "left.wildlife.1.d1.rabbit.1";
    private const string FirstDeer = "left.wildlife.1.d1.deer.1";
    private const string RunPath = "content/config/run.json";
    private const string FoodPath = "content/config/food-wildlife.json";
    private const string SitesPath = "content/config/map-sites.json";

    private static void CheckSharedRabbit()
    {
        FoundationSession session = Hunting();
        session.AddParticipant(bindingId: "binding-2", playerId: "player-2", actorId: "wire-2", label: "Guest 2")
                .ShouldBeTrue();
        session.MarkReady(bindingId: "binding-2").ShouldBeTrue();
        ControlLease lease = session.Population.FindLease(bindingId: "binding-2").ShouldNotBeNull();
        ArmBow(session: session, owner: lease.SurvivorId, count: 1);
        Place(session: session, animalId: FirstRabbit, x: -11_000);
        InventoryItem meat = Meat(session: session, animalId: FirstRabbit).ShouldHaveSingleItem();
        Shoot(session: session, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        var second = new ItemActionController(sessionId: "combat", bindingId: "binding-2",
                generation: lease.Generation);
        session.Attack(controller: second, sequence: 1, aim: AnimalAim(session: session, owner: lease.SurvivorId))
                .Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 400);
        CombatState combat = CampSeamTests.Root(session: session).Combat;
        ProjectileImpact impact = combat.Impacts.ShouldHaveSingleItem();
        (impact.Kind, impact.TargetId, impact.Damage).ShouldBe(expected: (ProjectileKind.Wildlife, FirstRabbit,
                15m));
        combat.Arrows.ShouldHaveSingleItem().Id.ShouldBeGreaterThan(expected: impact.ArrowId);
        InventoryLocation pile = new Ground(
                pileId: CampWildlifeResources.CarcassId(animalId: FirstRabbit));
        InventoryItem moved = session.Inventory.Items.Single(predicate: item => item.Location == pile);
        (moved.Id, moved.Quantity).ShouldBe(expected: (meat.Id, 2));
    }

    private static void CheckHostileArrow()
    {
        FoundationSession session = Hunting();
        Place(session: session, animalId: FirstRabbit, x: -9_500);
        SurvivorsMeleeTests.Enemy(session: session, id: "archer", x: -20_000);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: "archer");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: "archer");
        WorldPoint feet = Ground(session: session);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: new CombatAim(x: feet.X, y: feet.Y))
                .Status.ShouldBe(expected: CombatStatus.Accepted);
        ProjectileArrow arrow = CampSeamTests.Root(session: session).Combat.Arrows.ShouldHaveSingleItem();
        (decimal x, decimal y) over = arrow.At(now: arrow.LaunchedAt + (-9_500m - arrow.Position.x)
                / arrow.Velocity.x);
        (over.y - feet.Y).ShouldBeInRange(from: 0, to: CampWildlifeResources.BoxSize(species: "rabbit").Height);
        session.Step(elapsedMilliseconds: 600);
        ProjectileImpact impact = CampSeamTests.Root(session: session).Combat.Impacts
                .ShouldHaveSingleItem();
        impact.Kind.ShouldBe(expected: ProjectileKind.Survivor);
        impact.At.ShouldBeGreaterThan(expected: (20_000m - 9_700m) / 25m);
        Animals(session: session).Single(predicate: animal => StringComparer.Ordinal.Equals(x: animal.Id,
                y: FirstRabbit)).Health.ShouldBe(expected: 15);
    }

    private static void CheckKillAtDawn()
    {
        FoundationSession session = Hunting(definitions: Configured(edits: Cap(cap: 18)));
        Animals(session: session).Length.ShouldBe(expected: 18);
        session.Step(elapsedMilliseconds: 899_900);
        Place(session: session, animalId: FirstRabbit, x: -11_000);
        Shoot(session: session, sequence: 1).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 500);
        Dawned(session: session, day: 2);
        CampSeamTests.Root(session: session).Combat.Impacts.ShouldHaveSingleItem().TargetId
                .ShouldBe(expected: FirstRabbit);
        string[] living = [.. Animals(session: session).Select(selector: animal => animal.Id)];
        living.Length.ShouldBe(expected: 17);
        living.Any(predicate: id => id.Contains(value: ".d2.", comparisonType: StringComparison.Ordinal))
                .ShouldBeFalse();
        session.Step(elapsedMilliseconds: 900_000);
        Dawned(session: session, day: 3);
        string[] added = [.. Animals(session: session).Select(selector: animal => animal.Id).Except(second: living,
                comparer: StringComparer.Ordinal)];
        added.ShouldBe(expected: ["left.wildlife.1.d3.rabbit.1"]);
        Animals(session: session).Length.ShouldBe(expected: 18);
    }

    private static void ArmBow(FoundationSession session, string owner, int count)
    {
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: owner);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: owner, quantity: count);
    }

    /// <summary>
    /// Aims at the middle of the contact box of the living animal nearest to the owner, as a hunter does. A shot
    /// leaves from 1.6 u above the feet and every animal box, sized from the drawn species, is lower (specification
    /// 17.3), so a level shot would fly over the animal.
    /// </summary>
    private static CombatAim AnimalAim(FoundationSession session, string owner = SurvivorsMeleeTests.Owner,
            decimal? share = null)
    {
        WorldPoint feet = Ground(session: session);
        CampAnimal nearest = Animals(session: session).OrderBy(keySelector: animal =>
                Math.Abs(value: animal.X - feet.X)).First();
        (decimal left, decimal bottom, decimal right, decimal top) box = CampWildlifeResources.Box(
                world: CampSeamTests.Root(session: session).World, animal: nearest);
        return BowShots.Raised(session: session, x: (box.left + box.right) / 2, y: (box.bottom + box.top) / 2,
                share: share ?? CampSeamTests.Root(session: session).Definitions.Combat.Draw.MinimumSpeed,
                owner: owner);
    }

    private static CampAnimal Prey(string id, string species, int day, decimal x)
    {
        return new CampAnimal(id: id, species: species, zone: "left.wildlife.1", day: day, x: x,
                facing: 1, health: species is "rabbit" ? 15 : 40);
    }

    private static CampBundle Flight(RunPublication root, CampAnimal[] animals,
            decimal characterX)
    {
        RunPopulation population = root.Population;
        foreach (RunSurvivor survivor in population.Survivors)
        {
            population = population.Replace(previous: survivor, current: survivor with
            {
                PositionSubunitsExact = characterX,
            });
        }

        CampResourcesState resources = root.Camp.Resources;
        return new CampBundle(camp: root.Camp.WithResources(resources: resources.WithAnimals(animals: [.. animals],
                wildlifeDraw: resources.WildlifeDraw)), population: population, inventory: root.Inventory,
                world: root.World, combat: root.Combat);
    }

    private static decimal Fled(RunPublication root, string species, decimal gap,
            long[] milliseconds)
    {
        const decimal Character = -8_000;
        CampBundle bundle = Flight(root: root, animals: [Prey(id: FirstRabbit, species: species, day: 1,
                x: Character - gap)], characterX: Character);
        long now = root.ElapsedMilliseconds;
        foreach (long step in milliseconds)
        {
            bundle = RunCampResources.Advance(candidate: bundle, interval: new CampInterval(previous: now,
                    now: now + step, definitions: root.Definitions));
            now += step;
        }

        return Character - bundle.Camp.Resources.Animals.Single().X;
    }

    private static void Publish(Dictionary<long, string> published, FoundationSession session)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        published[roster.Revision] = world.GetProperty(propertyName: "Wildlife").GetRawText();
    }

    private static string[] Batch(string zone, int day)
    {
        return [.. new[] { ("rabbit", 1), ("rabbit", 2), ("deer", 1) }.Select(selector: entry =>
                CampWildlifeResources.AnimalId(zone: zone, day: day, species: entry.Item1, ordinal: entry.Item2))];
    }

    private static void Dawned(FoundationSession session, int day)
    {
        RunPublication root = CampSeamTests.Root(session: session);
        root.Camp.Clock.Day.ShouldBe(expected: day);
        root.Camp.Clock.Processed.Contains(value: RunCampClock.DawnEventId(day: day, dawnEvent: "introduce-wildlife"),
                comparer: StringComparer.Ordinal).ShouldBeTrue();
        root.Camp.Resources.WildlifeDay.ShouldBe(expected: day);
    }

    private static (string, decimal, int, decimal, string)[] Snapshot(FoundationSession session)
    {
        return [.. Animals(session: session).OrderBy(keySelector: animal => animal.Id, comparer: StringComparer.Ordinal)
                .Select(selector: animal => (animal.Id, animal.X, animal.Facing, animal.Health, string.Join(
                        separator: ",", values: Meat(session: session, animalId: animal.Id).Select(selector: item =>
                                FormattableString.Invariant(formattable: $"{item.Id}:{item.Quantity}")))))];
    }

    private static FoundationSession Restored(byte[] data)
    {
        FoundationSession session = Authored();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return session;
    }

    private static JsonObject Animal(JsonObject root, string id)
    {
        return CampSeamTests.Rows(root: root, section: "Resources", name: "Animals")
                .Select(selector: node => node.ShouldNotBeNull().AsObject())
                .Single(predicate: node => StringComparer.Ordinal.Equals(x: node["Id"]?.GetValue<string>(), y: id));
    }

    private static void SeedRabbit(FoundationSession session)
    {
        JsonObject root = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        CampSeamTests.Section(root: root, name: "Resources")["Animals"] = JsonNode.Parse(json: """
                [{"Id":"right.wildlife.1.d1.rabbit.1","Species":"rabbit","Zone":"right.wildlife.1","Day":1,
                "X":45000,"Facing":-1,"Health":15}]
                """);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out string? error)
                .ShouldBeTrue(customMessage: error);
    }

    private static long Mint(FoundationSession session)
    {
        long next = session.Inventory.NextItemId;
        session.TryEditInventory(edit: (inventory, definitions, _) => inventory.MintStacks(
                definition: definitions.Items[definitions.Camp.Wildlife.MeatItemId], quantity: 2,
                location: new AnimalBody(animalId: Rabbit))).ShouldBeTrue();
        session.Inventory.NextItemId.ShouldBe(expected: next + 1);
        return next;
    }

    private static JsonObject Location(JsonObject root, long id)
    {
        return Item(root: root, id: id)["Location"].ShouldNotBeNull().AsObject();
    }

    private static string PublicWorld(FoundationSession session)
    {
        (_, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        return world.GetRawText();
    }

    private static FoundationHudState Hud(FoundationSession session)
    {
        (_, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows) =
                Scope(session: session, scope: "status");
        return FoundationHudState.Read(view: new FoundationRunView(revision: session.Snapshot.Revision,
                epoch: generation, token: token, header: header, rows: rows), survivor: SurvivorsMeleeTests.Owner,
                generation: 1).ShouldNotBeNull();
    }

    private static ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> Views(FoundationSession session)
    {
        return session.ReadRunViews(identity: Identity(session: session))?.views
                ?? throw new InvalidOperationException(message: "WILDLIFE_VIEWS");
    }

    private static (string scope, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows)
            Scope(FoundationSession session, string scope)
    {
        return Views(session: session).Single(predicate: view => StringComparer.Ordinal.Equals(x: view.scope,
                y: scope));
    }

    private static long[] ViewIds(FoundationSession session)
    {
        List<long> ids = [];
        foreach ((_, _, _, JsonElement header, ImmutableArray<JsonElement> rows) in Views(session: session))
        {
            Collect(element: header, ids: ids);
            foreach (JsonElement row in rows)
            {
                Collect(element: row, ids: ids);
            }
        }

        return [.. ids];
    }

    private static void Collect(JsonElement element, List<long> ids)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement entry in element.EnumerateArray())
            {
                Collect(element: entry, ids: ids);
            }
        }
        else if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (property.Name.EndsWith(value: "Id", comparisonType: StringComparison.Ordinal)
                        && property.Value.ValueKind == JsonValueKind.Number
                        && property.Value.TryGetInt64(value: out long value))
                {
                    ids.Add(item: value);
                }

                Collect(element: property.Value, ids: ids);
            }
        }
    }

    private static string Dispatch(FoundationSession session, long sequence, InventoryModelCommand command)
    {
        return session.DispatchRunAction(identity: Identity(session: session), key: (SurvivorsMeleeTests.Owner, 1,
                sequence), kind: command.Kind, request: command.Request).status;
    }

    private static (string session, string binding, string player) Identity(FoundationSession session)
    {
        return (session.Snapshot.SessionId, "local", "host");
    }
}
