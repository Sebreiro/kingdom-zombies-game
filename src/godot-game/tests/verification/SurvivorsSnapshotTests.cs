using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies detached authoritative run snapshots and their continuation.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsSnapshotTests
{
    /// <summary>
    /// A guest reserved a place, and its survivor died before the guest confirmed its first state. The run saves and
    /// loads. After that the guest becomes ready and gets another survivor, as in the run that went on.
    /// </summary>
    [Fact]
    public void Restore_GuestWhoDiedBeforeReady_KeepsTheRun()
    {
        FoundationSession session = CampDefeatTests.Away();
        session.AddParticipant(bindingId: "guest", playerId: "guest-player", actorId: "guest-actor", label: "guest")
                .ShouldBeTrue();
        string victim = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        CampDefeatTests.Slay(session: session, victims: victim);
        session.Snapshot.Participants[1].Ready.ShouldBeFalse();
        session.Population.FindLease(bindingId: "guest").ShouldBeNull();
        CampOrderTests.RoundTrip(session: session);
        FoundationSession restored = CampDefeatTests.Away();
        restored.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        foreach (FoundationSession run in new[] { session, restored })
        {
            run.MarkReady(bindingId: "guest").ShouldBeTrue();
            run.Step(elapsedMilliseconds: (long)run.Definitions.RespawnDelay);
            long death = run.ReadSuccession(bindingId: "guest").ShouldNotBeNull().DeathGeneration.ShouldNotBeNull();
            run.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: "guest",
                    deathGeneration: death, sequence: 1)]).Single().Status.ShouldBe(
                            expected: SuccessionStatus.Assigned);
        }

        restored.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
    }

    /// <summary>Neighboring equal stacks keep their individual identities and clock revision.</summary>
    [Fact]
    public void Phase06_E118_CapturesOneDetachedRunWithExactElapsedTime()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        session.Step(elapsedMilliseconds: 123);
        InventoryItem left = SurvivorsInventoryTests.Item(session: session, definitionId: "IT-01");
        InventoryItem right = SurvivorsInventoryTests.Item(session: session, definitionId: "IT-01", ordinal: 1);
        byte[] data = session.CaptureRunSnapshot();
        session.Step(elapsedMilliseconds: 1);
        FoundationSession restored = Load(data: data);
        restored.LocalWorld.elapsedMilliseconds.ShouldBe(expected: 123);
        SurvivorsInventoryTests.Find(session: restored, id: left.Id).ShouldBe(expected: left);
        SurvivorsInventoryTests.Find(session: restored, id: right.Id).ShouldBe(expected: right);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
    }

    /// <summary>Saved grid extents keep an outlying placement after the configured grid narrows.</summary>
    [Fact]
    public void Phase06_E119_RestorePreservesSavedExtentsAndLegalExtrema()
    {
        FoundationSession source = SurvivorsInventoryTests.Start();
        InventoryItem sourceItem = SurvivorsInventoryTests.Seed(session: source, definitionId: "IT-01");
        var cell = (StashCell)sourceItem.Location;
        StashCell outer = SurvivorsInventoryTests.Cell(session: source, item: sourceItem, page: cell.Page,
                x: 9, y: 9);
        SurvivorsInventoryTests.Move(session: source, source: sourceItem, target: outer).ShouldBeTrue();
        InventoryItem bow = SurvivorsInventoryTests.Seed(session: source, definitionId: "IT-07");
        var bowCell = (StashCell)bow.Location;
        StashCell rotated = SurvivorsInventoryTests.Cell(session: source, item: bow,
                page: bowCell.Page, x: 6, y: 8, rotated: true);
        SurvivorsInventoryTests.Move(session: source, source: bow, target: rotated).ShouldBeTrue();
        source.TryAddHostile(id: "beyond", position: RunWorld.TravelLimitSubunits + 1, facing: -1, health: 100)
                .ShouldBeFalse();
        source.TryAddHostile(id: "limit", position: RunWorld.TravelLimitSubunits, facing: -1, health: 100)
                .ShouldBeTrue();
        FoundationSession current = StartWithChangedGeometry();
        current.Definitions.StashGrid.Width.ShouldBe(expected: 7);
        current.TryRestoreRunSnapshot(data: source.CaptureRunSnapshot(), error: out string? error)
                .ShouldBeTrue(customMessage: error);
        current.Inventory.StashGrid.ShouldBe(expected: new GridSize(width: 10, height: 10));
        RunSavedLayout layout = current.Inventory.SavedLayout.ShouldNotBeNull();
        layout.LegacyStash.ShouldBeTrue();
        layout.Items[bow.Id].legacy.ShouldBeTrue();
        SurvivorsInventoryTests.Find(session: current, id: bow.Id).Location.ShouldBe(expected: rotated);
        SurvivorsInventoryTests.Find(session: current, id: sourceItem.Id).Location.ShouldBe(expected: outer);
        current.Population.Survivors.Single(predicate: survivor => survivor.Hostile).PositionSubunitsExact
                .ShouldBe(expected: RunWorld.TravelLimitSubunits);
        Load(data: current.CaptureRunSnapshot()).Inventory.StashGrid.ShouldBe(expected: current.Inventory.StashGrid);
    }

    /// <summary>Empty and single-item inventories keep their exact records and next identity.</summary>
    [Fact]
    public void Phase06_E121_RestoresEmptyAndSingleCollections()
    {
        FoundationSession source = SurvivorsInventoryTests.Start();
        InventoryItem item = SurvivorsInventoryTests.Item(session: source, definitionId: "IT-01");
        long next = source.Inventory.NextItemId;
        source.TryEditInventory(edit: (current, _, _) => current.WithItems(items: [item])).ShouldBeTrue();
        FoundationSession single = Load(data: source.CaptureRunSnapshot());
        single.Inventory.Items.Single().ShouldBe(expected: item);
        single.Inventory.NextItemId.ShouldBe(expected: next);
        source.TryEditInventory(edit: (current, _, _) => current.WithItems(items: [])).ShouldBeTrue();
        FoundationSession empty = Load(data: source.CaptureRunSnapshot());
        empty.Inventory.Items.IsEmpty.ShouldBeTrue();
        empty.Inventory.NextItemId.ShouldBe(expected: next);
        empty.UnderInventoryAuthority(action: root => root?.Combat.Arrows.IsEmpty).ShouldBe(expected: true);
    }

    /// <summary>A contested transfer and capture publish matching coordinates and host revisions.</summary>
    [Fact]
    public void Phase06_E120_ConcurrentCaptureMatchesExactlyOneCommittedTransferRevision()
    {
        FoundationSession source = SurvivorsInventoryTests.Start();
        InventoryItem item = SurvivorsInventoryTests.Seed(session: source, definitionId: "IT-01");
        var before = (StashCell)item.Location;
        StashCell after = SurvivorsInventoryTests.Cell(session: source, item: item, page: before.Page, x: 2);
        long revision = source.Snapshot.Revision;
        byte[]? captured = null;
        SurvivorsInventoryTests.Race(first: () =>
        {
            captured = source.CaptureRunSnapshot();
            return true;
        }, second: () => SurvivorsInventoryTests.Move(session: source, source: item, target: after))
                .ShouldBe(expected: 2);
        FoundationSession restored = Load(data: captured.ShouldNotBeNull());
        restored.Snapshot.Revision.ShouldBeInRange(from: revision, to: revision + 1);
        SurvivorsInventoryTests.Find(session: restored, id: item.Id).Location.ShouldBe(
                expected: restored.Snapshot.Revision == revision ? before : after);
        restored.Inventory.Items.Count(predicate: row => row.Id == item.Id).ShouldBe(expected: 1);
    }

    /// <summary>Duplicate fields cannot replace the active root, even with the same value.</summary>
    [Fact]
    public void Phase06_E122_RejectsAmbiguousRecordsWithoutChangingTheRoot()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        byte[] baseline = session.CaptureRunSnapshot();
        byte[] duplicate = Encoding.UTF8.GetBytes(s:
                Encoding.UTF8.GetString(bytes: baseline).Insert(startIndex: 1, value: "\"Version\":3,"));
        AssertRejected(session: session, data: duplicate, baseline: baseline);
        CheckMalformedCandidates(session: session, baseline: baseline);
        CheckProjectileAndFoodReplay();
    }

    /// <summary>
    /// A run is saved with version 3. A saved document of version 1, from before the camp buildings, and one of version
    /// 2, from before the saves on disk, are refused with the version code and change nothing.
    /// </summary>
    [Fact]
    public void SavedRun_VersionOne_IsRefused()
    {
        FoundationSession session = SurvivorsInventoryTests.Start();
        byte[] baseline = session.CaptureRunSnapshot();
        JsonObject saved = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        saved["Version"].ShouldNotBeNull().GetValue<int>().ShouldBe(expected: 3);
        foreach (int version in new[] { 1, 2 })
        {
            saved["Version"] = version;
            byte[] old = Encoding.UTF8.GetBytes(s: saved.ToJsonString());
            AssertRejected(session: session, data: old, baseline: baseline);
            session.TryRestoreRunSnapshot(data: old, error: out string? error).ShouldBeFalse();
            error.ShouldNotBeNull().ShouldContain(expected: "RUN_SNAPSHOT_VERSION_OR_CLOCK");
        }
    }

    /// <summary>Stored order keys, receipts and random progress continue across reordered records.</summary>
    [Fact]
    public void Phase06_E123_ShuffledRecordsKeepPendingSlotsAndRandomContinuation()
    {
        CheckPendingOrder();
        CheckRandomContinuation();
    }

    /// <summary>Precise state and whole quantities survive through detached bytes.</summary>
    [Fact]
    public void Phase06_E124_KeepsFractionalConditionAndVitalsWithIntegralCounts()
    {
        FoundationSession source = SurvivorsInventoryTests.Start();
        InventoryItem weapon = SurvivorsInventoryTests.Seed(session: source, definitionId: "IT-07",
                condition: 17.123456789m);
        InventoryItem coins = SurvivorsInventoryTests.Item(session: source, definitionId: "IT-01");
        source.TryUpdateVitals(survivorId: SurvivorsInventoryTests.Survivor, health: 88.123456789m,
                stamina: 62.123456789m).ShouldBeTrue();
        FoundationSession restored = Load(data: source.CaptureRunSnapshot());
        SurvivorsInventoryTests.Find(session: restored, id: weapon.Id).Condition.ShouldBe(expected: 17.123456789m);
        SurvivorsInventoryTests.Find(session: restored, id: coins.Id).Quantity.ShouldBe(expected: coins.Quantity);
        restored.Population.Survivors[0].Health.ShouldBe(expected: 88.123456789m);
        restored.Population.Survivors[0].Stamina.ShouldBe(expected: 62.123456789m);
    }

    /// <summary>
    /// Active sprint, bow recovery and flinch restore into the exact same public appearance. Only the last hit is gone,
    /// because a run on disk does not hold it, so nobody sees an old blow again.
    /// </summary>
    [Fact]
    public void RunSnapshot_ActiveCues_PreserveAppearanceWithoutReplay()
    {
        FoundationSession source = SurvivorsMeleeTests.Start();
        ItemActionController controller = SurvivorsMeleeTests.Control();
        source.TryAcceptMotion(controller: controller, sequence: 1, input: new LocomotionInput(
                right: true, sprint: true)).accepted.ShouldBeTrue();
        source.Step(elapsedMilliseconds: 100);
        SurvivorsMeleeTests.Enemy(session: source, id: "flinch", x: -7000);
        source.AttackUncontrolled(survivorId: "flinch", sequence: 1).Hits.Single().TargetId
                .ShouldBe(expected: SurvivorsMeleeTests.Owner);
        _ = SurvivorsMeleeTests.Equip(session: source, id: "IT-07", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: source, id: "IT-02", slot: "right-hand");
        var aim = new CombatAim(x: 2000.25, y: 321.5);
        source.Attack(controller: controller, sequence: 2, aim: aim).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        JsonElement world = source.ReadRunPublic().ShouldNotBeNull().world;
        JsonElement pose = world.GetProperty(propertyName: "Actors")[0];
        pose.GetProperty(propertyName: "Movement").GetString().ShouldBe(expected: "faster");
        pose.GetProperty(propertyName: "StrikeAt").GetDecimal().ShouldBe(expected: 100);
        pose.GetProperty(propertyName: "AimX").GetDouble().ShouldBe(expected: aim.X);
        pose.GetProperty(propertyName: "FlinchAt").GetDecimal().ShouldBe(expected: 100);

        byte[] captured = source.CaptureRunSnapshot();
        FoundationSession restored = Load(data: captured);
        pose.GetProperty(propertyName: "Hit").GetProperty(propertyName: "At").GetDecimal().ShouldBe(expected: 100);
        JsonNode unhit = JsonNode.Parse(json: world.GetRawText()).ShouldNotBeNull();
        unhit["Actors"].ShouldNotBeNull()[0].ShouldNotBeNull()["Hit"] = null;
        AssertSameProjection(expected: JsonSerializer.SerializeToElement(value: unhit),
                actual: restored.ReadRunPublic().ShouldNotBeNull().world);
        restored.Attack(controller: controller, sequence: 2, aim: aim).Replayed.ShouldBeTrue();
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        RejectEdit(session: restored, baseline: captured, edit: root =>
                Member(root: Member(root: root, key: "Population"), key: "Survivors")[0]
                        .ShouldNotBeNull()["FlinchAt"] = 101);
    }

    internal static FoodRequest ConsumeOne(FoundationSession source, ItemActionController controller)
    {
        InventoryItem pocket = source.Inventory.Equipped(survivorId: SurvivorsMeleeTests.Owner, slot: "legs")
                .ShouldNotBeNull();
        InventoryItem food = SurvivorsInventoryTests.Seed(session: source, definitionId: "IT-10", quantity: 2);
        ContainerCell cell = RunItemTransfer.Container(definition: source.Definitions.Items["IT-10"],
                containerId: pocket.Id, x: 0, y: 0);
        SurvivorsInventoryTests.Move(session: source, source: food, target: cell).ShouldBeTrue();
        var request = new FoodRequest(expected: source.Inventory.PathTo(itemId: food.Id).ShouldNotBeNull());
        source.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 50, stamina: 100).ShouldBeTrue();
        source.ConsumeFood(controller: controller, sequence: 7, request: request).Status
                .ShouldBe(expected: FoodStatus.Consumed);
        return request;
    }

    private static void AssertSameProjection(JsonElement expected, JsonElement actual)
    {
        foreach (JsonProperty field in expected.EnumerateObject())
        {
            JsonElement restored = actual.GetProperty(propertyName: field.Name);
            if (field.Value.ValueKind == JsonValueKind.Array)
            {
                string[] RecordSet(JsonElement records)
                {
                    return [.. records.EnumerateArray().Select(selector: row =>
                            row.GetRawText()).Order(comparer: StringComparer.Ordinal)];
                }

                RecordSet(records: restored).ShouldBe(expected: RecordSet(records: field.Value));
            }
            else
            {
                JsonElement.DeepEquals(element1: restored, element2: field.Value).ShouldBeTrue();
            }
        }
    }

    private static FoundationSession Load(byte[] data)
    {
        FoundationSession restored = SurvivorsInventoryTests.Start();
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return restored;
    }

    private static void CheckMalformedCandidates(FoundationSession session, byte[] baseline)
    {
        RejectEdit(session: session, baseline: baseline, edit: root => root["Version"] = 4);
        RejectEdit(session: session, baseline: baseline, edit: root => root["Elapsed"] = -1);
        RejectEdit(session: session, baseline: baseline, edit: root => root["Extra"] = 1);
        RejectEdit(session: session, baseline: baseline, edit: root => _ = root.Remove(propertyName: "Succession"));
        RejectEdit(session: session, baseline: baseline, edit: root => root["World"] = null);
        RejectEdit(session: session, baseline: baseline, edit: root => Items(root: root).Add(item: null));
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Items(root: root).Add(item: Items(root: root)[0].ShouldNotBeNull().DeepClone()));
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Items(root: root)[0].ShouldNotBeNull()["DefinitionId"] = "missing");
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Items(root: root)[0].ShouldNotBeNull()["Quantity"] = 1.5m);
        RejectEdit(session: session, baseline: baseline, edit: SetContainerCycle);
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Member(root: Member(root: root, key: "Population"), key: "Leases")[0]
                        .ShouldNotBeNull()["SurvivorId"] = "absent");
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Member(root: Member(root: root, key: "Population"), key: "Survivors")[1]
                        .ShouldNotBeNull()["InsideId"] = "main");
        RejectEdit(session: session, baseline: baseline, edit: root =>
                Member(root: root, key: "Succession")["DrawPosition"] = 1_000_001L);
    }

    private static void SetContainerCycle(JsonObject root)
    {
        JsonNode item = Items(root: root).First(predicate: row =>
                Member(root: row.ShouldNotBeNull(), key: "DefinitionId").GetValue<string>() is "IT-12")
                .ShouldNotBeNull();
        JsonNode location = Member(root: item, key: "Location");
        location["Kind"] = 4;
        location["TargetId"] = null;
        location["Slot"] = null;
        location["GridId"] = Member(root: item, key: "Id").DeepClone();
        location["X"] = 0;
        location["Y"] = 0;
        location["Rotated"] = false;
        location["Footprint"] = Member(root: Member(root: item, key: "Layout"), key: "Footprint").DeepClone();
    }

    private static void RejectEdit(FoundationSession session, byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject changes = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: changes);
        AssertRejected(session: session, data: Encoding.UTF8.GetBytes(s: changes.ToJsonString()), baseline: baseline);
    }

    private static void AssertRejected(FoundationSession session, byte[] data, byte[] baseline)
    {
        byte[] source = [.. data];
        RunPublication? before = session.UnderInventoryAuthority(action: root => root);
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeFalse();
        error.ShouldNotBeNullOrEmpty();
        session.UnderInventoryAuthority(action: root => root).ShouldBeSameAs(expected: before);
        session.CaptureRunSnapshot().ShouldBe(expected: baseline);
        data.ShouldBe(expected: source);
    }

    private static void CheckProjectileAndFoodReplay()
    {
        FoundationSession source = SurvivorsMeleeTests.Start();
        ItemActionController controller = SurvivorsMeleeTests.Control();
        FoodRequest food = ConsumeOne(source: source, controller: controller);
        SurvivorsMeleeTests.Enemy(session: source, id: "arrow-target", x: 1000.123m, health: 1);
        InventoryItem bow = SurvivorsMeleeTests.Equip(session: source, id: "IT-07", slot: "left-hand");
        InventoryItem ammo = SurvivorsMeleeTests.Equip(session: source, id: "IT-02", slot: "right-hand");
        CombatAim aim = BowShots.Raised(session: source, x: 1000, y: 1000);
        BowShots.Loose(session: source, controller: controller, sequence: 8, aim: aim).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        byte[] flight = source.CaptureRunSnapshot();
        FoundationSession restored = Load(data: flight);
        restored.Attack(controller: controller, sequence: 8, aim: aim).Replayed.ShouldBeTrue();
        restored.ConsumeFood(controller: controller, sequence: 7, request: food).Replayed.ShouldBeTrue();
        restored.Inventory.Find(itemId: ammo.Id).ShouldBeNull();
        restored.Inventory.Find(itemId: bow.Id).ShouldNotBeNull().Condition.ShouldBe(expected: bow.Condition - 1);
        restored.CaptureRunSnapshot().ShouldBe(expected: flight);
        source.Step(elapsedMilliseconds: 1000);
        restored.Step(elapsedMilliseconds: 1000);
        byte[] impact = restored.CaptureRunSnapshot();
        impact.ShouldBe(expected: source.CaptureRunSnapshot());
        LootState loot = SurvivorsDeathTests.Loot(session: restored);
        loot.Deaths.Count.ShouldBe(expected: 1);
        LootDeath death = loot.Deaths["arrow-target"];
        (death.At != decimal.Truncate(d: death.At)).ShouldBeTrue();
        loot.Targets[death.CorpseId].EmptySince.ShouldBe(expected: death.At);
        restored.TryRestoreRunSnapshot(data: impact, error: out string? error).ShouldBeTrue(customMessage: error);
        long remaining = decimal.ToInt64(d: decimal.Ceiling(d: death.At + restored.Definitions.LootEmptyDelay))
                - restored.LocalWorld.elapsedMilliseconds;
        restored.Step(elapsedMilliseconds: remaining);
        SurvivorsDeathTests.Loot(session: restored).Targets.ContainsKey(key: death.CorpseId).ShouldBeFalse();
        SurvivorsDeathTests.Loot(session: restored).Deaths.Count.ShouldBe(expected: 1);
        byte[] cleaned = restored.CaptureRunSnapshot();
        Load(data: cleaned).CaptureRunSnapshot().ShouldBe(expected: cleaned);
    }

    private static void CheckPendingOrder()
    {
        FoundationSession source = StartPopulation(count: 4);
        _ = SurvivorsDeathTests.Join(session: source);
        _ = SurvivorsDeathTests.Join(session: source, binding: "leave");
        _ = SurvivorsDeathTests.Join(session: source, binding: "final");
        AddKiller(session: source);
        _ = SurvivorsMeleeTests.Equip(session: source, id: "IT-03", slot: "left-hand", owner: "killer");
        _ = SurvivorsMeleeTests.Equip(session: source, id: "IT-04", slot: "right-hand", owner: "killer");
        source.TryUpdateVitals(survivorId: "survivor-02", health: 1, stamina: 100).ShouldBeTrue();
        Kill(session: source, survivor: "survivor-01", sequence: 1);
        SuccessionRequest guest = Respawn(binding: "guest", epoch: 2);
        SuccessionRequest host = Respawn(binding: "local", epoch: 1);
        source.RequestRespawns(requests: [guest, host]).Select(selector: result => result.Status)
                .ShouldBe(expected: [SuccessionStatus.Waiting, SuccessionStatus.Waiting]);
        byte[] saved = source.CaptureRunSnapshot();
        byte[] shuffled = Shuffle(data: saved);
        FoundationSession restored = Load(data: shuffled);
        restored.CaptureRunSnapshot().ShouldBe(expected: saved);
        restored.RequestRespawns(requests: [guest, host]).All(predicate: result => result.Replayed).ShouldBeTrue();
        restored.RemoveParticipant(bindingId: "leave").ShouldBeTrue();
        restored.ReadSuccession(bindingId: "local").ShouldNotBeNull().SurvivorId.ShouldBe(expected: "survivor-03");
        restored.ReadSuccession(bindingId: "guest").ShouldNotBeNull()
                .Status.ShouldBe(expected: SuccessionStatus.Waiting);
        restored.RemoveParticipant(bindingId: "final").ShouldBeTrue();
        restored.ReadSuccession(bindingId: "guest").ShouldNotBeNull().SurvivorId.ShouldBe(expected: "survivor-04");
    }

    private static void CheckRandomContinuation()
    {
        FoundationSession source = StartPopulation(count: 5);
        AddKiller(session: source);
        Kill(session: source, survivor: "survivor-01", sequence: 1);
        source.RequestRespawns(requests: [Respawn(binding: "local", epoch: 1)]).Single().Status
                .ShouldBe(expected: SuccessionStatus.Assigned);
        SuccessionView first = source.ReadSuccession(bindingId: "local").ShouldNotBeNull();
        long draw = source.UnderInventoryAuthority(action: root => root?.Succession.DrawPosition)
                .ShouldNotBeNull();
        draw.ShouldBeGreaterThan(expected: 0);
        byte[] snapshot = source.CaptureRunSnapshot();
        FoundationSession restored = Load(data: Shuffle(data: snapshot));
        restored.TryRestoreRunSnapshot(data: snapshot, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: snapshot);
        string next = first.SurvivorId.ShouldNotBeNull();
        long generation = first.Generation.ShouldNotBeNull();
        PutSuccessorInFront(session: source, generation: generation);
        PutSuccessorInFront(session: restored, generation: generation);
        SuccessionRequest request = Respawn(binding: "local", epoch: generation);
        Kill(session: source, survivor: next, sequence: 2);
        Kill(session: restored, survivor: next, sequence: 2);
        source.RequestRespawns(requests: [request]).Single().Status.ShouldBe(expected: SuccessionStatus.Assigned);
        restored.RequestRespawns(requests: [request]).Single().Status.ShouldBe(expected: SuccessionStatus.Assigned);
        restored.CaptureRunSnapshot().ShouldBe(expected: source.CaptureRunSnapshot());
    }

    private static FoundationSession StartPopulation(int count)
    {
        RunDefinitions baseline = RunDefinitions.Default;
        var start = new StartSettings(survivorCount: count, role: "woodcutter",
                outfit: baseline.StartingOutfit, stash: []);
        var vitals = new SurvivorSettings(maximumHealth: 100, maximumStamina: 100,
                refugeUnits: 12, dangerUnits: 12);
        var inventory = new InventorySettings(stashGrid: baseline.StashGrid,
                maximumContainerLevels: 3, quickSlotCount: 4, localUnits: 3, stashUnits: 4);
        var definitions = new RunDefinitions(start: start, survivors: vitals, inventory: inventory,
                items: baseline.Items, food: baseline.Food, combat: baseline.Combat);
        return new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor", secret: "combat",
                world: RunWorld.Foundation, definitions: definitions);
    }

    private static FoundationSession StartWithChangedGeometry()
    {
        RunDefinitions baseline = RunDefinitions.Default;
        var start = new StartSettings(survivorCount: baseline.SurvivorCount,
                role: baseline.InitialRole, outfit: baseline.StartingOutfit, stash: []);
        var vitals = new SurvivorSettings(maximumHealth: baseline.MaximumHealth,
                maximumStamina: baseline.MaximumStamina, refugeUnits: baseline.Ranges.RefugeUnits,
                dangerUnits: baseline.Ranges.DangerUnits);
        var inventory = new InventorySettings(stashGrid: new GridSize(width: 7, height: 10),
                maximumContainerLevels: 3, quickSlotCount: 4, localUnits: 3, stashUnits: 4);
        ItemDefinition old = baseline.Items["IT-07"];
        var bow = new ItemDefinition(id: old.Id, footprint: new GridSize(width: 1, height: 3),
                maxStack: old.MaxStack, weightKilograms: old.WeightKilograms, rotatable: old.Rotatable,
                slot: old.Slot, storage: old.Storage, maximumCondition: old.MaximumCondition,
                appearance: old.Appearance);
        var definitions = new RunDefinitions(start: start, survivors: vitals, inventory: inventory,
                items: baseline.Items.SetItem(key: bow.Id, value: bow), food: baseline.Food, combat: baseline.Combat);
        return new FoundationSession(sessionId: "run", playerId: "host", actorId: "host-wire", secret: "run",
                world: RunWorld.Foundation, definitions: definitions);
    }

    private static void PutSuccessorInFront(FoundationSession session, long generation)
    {
        var control = new ItemActionController(sessionId: "combat", bindingId: "local", generation: generation);
        session.TryAcceptMotion(controller: control, sequence: 1, input: new LocomotionInput(right: true))
                .accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 100);
    }

    private static void AddKiller(FoundationSession session)
    {
        SurvivorsMeleeTests.Enemy(session: session, id: "killer", x: -7500);
    }

    private static void Kill(FoundationSession session, string survivor, long sequence)
    {
        session.TryUpdateVitals(survivorId: survivor, health: 1, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "killer", sequence: sequence).Hits.Any(predicate: hit =>
                hit.Lethal && StringComparer.Ordinal.Equals(x: hit.TargetId, y: survivor)).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
    }

    private static SuccessionRequest Respawn(string binding, long epoch)
    {
        return new SuccessionRequest(sessionId: "combat", bindingId: binding, deathGeneration: epoch, sequence: 1);
    }

    /// <summary>
    /// Turns the rows around whose order means nothing. The links keep theirs: it says which player came last.
    /// </summary>
    private static byte[] Shuffle(byte[] data)
    {
        JsonObject root = JsonNode.Parse(utf8Json: data).ShouldNotBeNull().AsObject();
        foreach (JsonNode parent in new[] { root, Member(root: root, key: "Inventory"),
                Member(root: root, key: "Population"), Member(root: root, key: "Loot"),
                Member(root: root, key: "Succession") })
        {
            foreach (JsonArray rows in parent.AsObject().Where(predicate: property => property.Key is not "Links")
                    .Select(selector: property => property.Value).OfType<JsonArray>())
            {
                JsonNode?[] reverse = [.. rows.Reverse().Select(selector: row => row?.DeepClone())];
                rows.Clear();
                foreach (JsonNode? row in reverse)
                {
                    rows.Add(item: row);
                }
            }
        }

        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    private static JsonArray Items(JsonObject root)
    {
        return Member(root: Member(root: root, key: "Inventory"), key: "Items").AsArray();
    }

    private static JsonNode Member(JsonNode root, string key)
    {
        return root[key].ShouldNotBeNull();
    }
}
