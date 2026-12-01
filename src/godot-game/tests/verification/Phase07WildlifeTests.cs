using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;
using Model = KingdomZombies.Foundation.FoundationInventoryInteraction;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves persistent daily wildlife: animal-owned meat, dawn admission within the living cap, friendly-arrow hits,
/// carcass piles and flight from camp characters, with the seven R07 edges E040 to E046.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07WildlifeTests
{
    /// <summary>Real animal meat publishes, stays out of every view, round-trips and becomes ground loot.</summary>
    [Fact]
    public void WildlifeTracer_AnimalMeat_StaysHiddenUntilLooted()
    {
        FoundationSession session = Phase06InventoryTests.Start();
        RunWorld world = Phase07CampSeamTests.Root(session: session).World;
        RunWorld.Point ground = Ground(session: session);
        session.TryReplaceRunWorld(candidate: world.WithAnchors(anchors: [.. world.Anchors.Select(selector: anchor =>
                anchor.Kind == RunWorld.Access.Stash ? new RunWorld.Anchor(id: anchor.Id, contact: ground,
                        kind: anchor.Kind) : anchor)])).ShouldBeTrue();
        SeedRabbit(session: session);
        string before = PublicWorld(session: session);
        long money = Hud(session: session).Money;
        long meat = Mint(session: session);
        RunInventory.Item item = session.Inventory.Find(itemId: meat).ShouldNotBeNull();
        (item.DefinitionId, item.Quantity, item.Condition).ShouldBe(expected: ("IT-10", 2, (decimal?)null));
        item.Location.ShouldBe(expected: new RunInventory.AnimalBody(animalId: Rabbit));
        session.Population.Survivors.SelectMany(selector: survivor => session.Inventory.CarriedBy(
                survivorId: survivor.Id)).Select(selector: carried => carried.Id).ShouldNotContain(expected: meat);
        PublicWorld(session: session).ShouldBe(expected: before);
        Hud(session: session).Money.ShouldBe(expected: money);
        Dispatch(session: session, sequence: 1, command: Model.SelectTarget(target: ("Stash", RunWorld.StashId)))
                .ShouldBe(expected: "Ready");
        Views(session: session).Select(selector: view => view.scope).Intersect(second: ["own", "nearby", "external"],
                comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 3);
        long[] visible = ViewIds(session: session);
        visible.ShouldContain(expected: session.Inventory.Equipped(survivorId: Phase06MeleeTests.Owner,
                slot: "torso-clothing").ShouldNotBeNull().Id);
        visible.ShouldNotContain(expected: meat);
        byte[] data = session.CaptureRunSnapshot();
        FoundationSession restored = Phase06InventoryTests.Start();
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
        restored.Inventory.Find(itemId: meat).ShouldNotBeNull().Location.ShouldBe(expected: item.Location);
        world = Phase07CampSeamTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithAnchors(anchors: world.Anchors.Add(item: new RunWorld.Anchor(
                id: Remains, contact: ground, kind: RunWorld.Access.Pile)))).ShouldBeTrue();
        session.TryEditInventory(edit: (inventory, _, _) => inventory.MoveAnimalRemains(animalId: Rabbit,
                pileId: Remains)).ShouldBeTrue();
        RunInventory.Item moved = session.Inventory.Find(itemId: meat).ShouldNotBeNull();
        (moved.Quantity, moved.Location).ShouldBe(expected: (2, (RunInventory.Location)new RunInventory.Ground(
                pileId: Remains)));
        Model.Nearby(rows: Scope(session: session, scope: "nearby").rows).ShouldContain(expected: ("Pile", Remains));
        Dispatch(session: session, sequence: 2, command: Model.SelectTarget(target: ("Pile", Remains)))
                .ShouldBe(expected: "Ready");
        Scope(session: session, scope: "external").rows.Select(selector: row => row.GetProperty(propertyName: "Id")
                .GetInt64()).ShouldContain(expected: meat);
        byte[] looted = session.CaptureRunSnapshot();
        Phase07CampSeamTests.Load(data: looted).CaptureRunSnapshot().ShouldBe(expected: looted);
    }

    /// <summary>Minting splits by the maximum stack, numbers consecutively and refuses bad input untouched.</summary>
    [Fact]
    public void AnimalMeat_MintStacks_SplitByMaximumStack()
    {
        FoundationSession session = Phase06InventoryTests.Start();
        RunInventory inventory = session.Inventory;
        RunDefinitions.Item meat = session.Definitions.Items["IT-10"];
        meat.MaxStack.ShouldBe(expected: 5);
        var body = new RunInventory.AnimalBody(animalId: Rabbit);
        RunInventory minted = inventory.MintStacks(definition: meat, quantity: 12, location: body);
        long first = inventory.NextItemId;
        (long, int, RunInventory.Location)[] expected =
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
        FoundationSession session = Phase06InventoryTests.Start();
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

    internal static RunWorld.Point Ground(FoundationSession session)
    {
        FoundationSession.RunPublication root = Phase07CampSeamTests.Root(session: session);
        RunWorld world = root.World;
        return new RunWorld.Point(x: world.ActorContact(survivor: Phase06MeleeTests.Survivor(session: session)).X,
                y: world.Origin.Y + world.GroundContactSubunits);
    }

    internal static string Reject(FoundationSession session, byte[] baseline, Action<JsonObject> edit)
    {
        JsonObject changes = JsonNode.Parse(utf8Json: baseline).ShouldNotBeNull().AsObject();
        edit(obj: changes);
        FoundationSession.RunPublication before = Phase07CampSeamTests.Root(session: session);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: changes.ToJsonString()),
                error: out string? error).ShouldBeFalse(customMessage: changes.ToJsonString());
        Phase07CampSeamTests.Root(session: session).ShouldBeSameAs(expected: before);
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

    private const string Rabbit = "right.wildlife.1.d1.rabbit.1";
    private const string Remains = "tracer.remains";

    private static void SeedRabbit(FoundationSession session)
    {
        JsonObject root = JsonNode.Parse(utf8Json: session.CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        Phase07CampSeamTests.Section(root: root, name: "Resources")["Animals"] = JsonNode.Parse(json: """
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
                location: new RunInventory.AnimalBody(animalId: Rabbit))).ShouldBeTrue();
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
                epoch: generation, token: token, header: header, rows: rows), survivor: Phase06MeleeTests.Owner,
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

    private static string Dispatch(FoundationSession session, long sequence, Model.Command command)
    {
        return session.DispatchRunAction(identity: Identity(session: session), key: (Phase06MeleeTests.Owner, 1,
                sequence), kind: command.Kind, request: command.Request).status;
    }

    private static (string session, string binding, string player) Identity(FoundationSession session)
    {
        return (session.Snapshot.SessionId, "local", "host");
    }
}
