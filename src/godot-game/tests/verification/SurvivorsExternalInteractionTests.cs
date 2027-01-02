using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using Shouldly;
using Xunit;
using Model = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies external target, stash paging and access-loss presentation decisions.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsExternalInteractionTests
{
    /// <summary>Page requests use the committed token, preserve identity and reject malformed input.</summary>
    [Fact]
    public void ExternalPager_CurrentToken_RejectsBadInput()
    {
        FoundationSession session = Start();
        RunInventory before = session.Inventory;
        int newPage = before.StashPageCount + 1;
        string pageText = newPage.ToString(provider: CultureInfo.InvariantCulture);
        session.TryEditInventory(edit: (current, _, _) => new RunInventory(items: current.Items,
                stashGrid: current.StashGrid, stashPageCount: newPage, nextItemId: current.NextItemId)).ShouldBeTrue();
        Dispatch(session: session, sequence: 1, command: InventoryRequests.SelectTarget(target: _stash))
                .ShouldBe(expected: "Ready");
        JsonElement header = Scope(session: session, scope: "external").header;
        int page = header.GetProperty(propertyName: "Page").GetInt32();
        int total = header.GetProperty(propertyName: "PageCount").GetInt32();
        header.GetProperty(propertyName: "Width").GetInt32().ShouldBe(expected: 10);
        header.GetProperty(propertyName: "Height").GetInt32().ShouldBe(expected: 10);
        foreach (string invalid in new[] { "", "1", "0", "500", "-1", "2.0", " 2", "２",
                new string(c: '9', count: 400) })
        {
            InventoryRequests.PageRequest(text: invalid, current: page, total: total, token: 1).ShouldBeNull();
        }

        InventoryRequests.PageRequest(text: pageText, current: page, total: total, token: 0).ShouldBeNull();
        InventoryModelCommand next = InventoryRequests.PageRequest(text: pageText, current: page, total: total,
                token: 1).ShouldNotBeNull();
        Dispatch(session: session, sequence: 2, command: next).ShouldBe(expected: "Ready");
        Scope(session: session, scope: "external").rows.ShouldBeEmpty();
        Dispatch(session: session, sequence: 3,
                command: InventoryRequests.PageRequest(text: "1", current: newPage, total: total, token: 1)
                        .ShouldNotBeNull()).ShouldBe(expected: "AccessLost");
        Dispatch(session: session, sequence: 4,
                command: InventoryRequests.PageRequest(text: "1", current: newPage, total: total, token: 2)
                        .ShouldNotBeNull()).ShouldBe(expected: "Ready");
        Scope(session: session, scope: "external").rows.Length.ShouldBeGreaterThan(expected: 0);
        session.Inventory.Items.ShouldBe(expected: before.Items);
    }

    /// <summary>Equal-label permitted targets stay distinct and a claimed survivor loses the old scope.</summary>
    [Fact]
    public void NearbySelection_EqualLabels_UseStablePermittedIdentities()
    {
        FoundationSession session = Start();
        (string kind, string id) first = ("Npc", "survivor-02");
        (string kind, string id) second = ("Npc", "survivor-03");
        ImmutableArray<(string kind, string id)> nearby =
                InventoryReadback.Nearby(rows: Scope(session: session, scope: "nearby").rows);
        nearby.ShouldContain(expected: first);
        nearby.ShouldContain(expected: second);
        nearby.ShouldNotContain(expected: ("Npc", Owner));
        Dispatch(session: session, sequence: 1,
                command: InventoryRequests.SelectTarget(target: first)).ShouldBe(expected: "Ready");
        InventoryReadback.ExternalTarget(header: Scope(session: session, scope: "external").header)
                .ShouldBe(expected: first);
        session.AddParticipant(bindingId: "guest", playerId: "guest-player", actorId: "guest-actor", label: "Guest")
                .ShouldBeTrue();
        session.MarkReady(bindingId: "guest").ShouldBeTrue();
        InventoryReadback.Nearby(rows: Scope(session: session, scope: "nearby").rows).ShouldNotContain(expected: first);
        Views(session: session).Any(predicate: view => view.scope is "external").ShouldBeFalse();
        Dispatch(session: session, sequence: 2, command: InventoryRequests.SelectTarget(target: second))
                .ShouldBe(expected: "Ready");
        InventoryReadback.ExternalTarget(header: Scope(session: session, scope: "external").header)
                .ShouldBe(expected: second);
    }

    /// <summary>Access loss closes exterior descendants and cancels affected previews without moving items.</summary>
    [Fact]
    public void ExternalRevocation_AccessLost_KeepsIndependentOwnWindows()
    {
        FoundationSession session = Start();
        InventoryItem bag = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack");
        InventoryModelItem personal = InventoryReadback.ReadItem(row: Scope(session: session, scope: "own")
                .rows.Single(predicate: row => row.GetProperty(propertyName: "Id").GetInt64() == bag.Id));
        Dispatch(session: session, sequence: 1, command: InventoryRequests.SelectTarget(target: _stash))
                .ShouldBe(expected: "Ready");
        InventoryModelItem nearby = Scope(session: session, scope: "external").rows
                .Select(selector: InventoryReadback.ReadItem).First(predicate: item => item.StorageWidth.HasValue);
        RunInventory before = session.Inventory;
        var workspace = new Model();
        var bounds = new InventoryModelRect(x: 24, y: 68, width: 1232, height: 576);
        workspace.Show(external: true);
        workspace.OpenBag(item: personal, parent: null, external: false, source: bounds, bounds: bounds)
                .ShouldNotBeNull();
        workspace.OpenBag(item: nearby, parent: null, external: true, source: bounds, bounds: bounds).ShouldNotBeNull();
        workspace.Begin(item: personal, external: false, token: 0, split: false).ShouldBeTrue();
        workspace.AccessLost(keepExternal: true, aimedExternal: false);
        workspace.Drag.ShouldNotBeNull();
        workspace.AccessLost(keepExternal: false, aimedExternal: true);
        workspace.Drag.ShouldBeNull();
        workspace.Open.ShouldBeTrue();
        workspace.External.ShouldBeFalse();
        workspace.Windows.Single().Item.Id.ShouldBe(expected: personal.Id);
        session.Inventory.ShouldBeSameAs(expected: before);
    }

    /// <summary>Open nested windows survive automatic requests at the real recipient limit.</summary>
    [Fact]
    public void WindowSelectors_ProtocolLimit_KeepExistingBags()
    {
        FoundationSession session = Start();
        InventoryItem bag = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack");
        InventoryModelItem personal = Scope(session: session, scope: "own").rows
                .Select(selector: InventoryReadback.ReadItem).Single(predicate: item => item.Id == bag.Id);
        var workspace = new Model();
        var bounds = new InventoryModelRect(x: 24, y: 68, width: 1232, height: 576);
        workspace.Show(external: true);
        int limit = FoundationProtocol.MaximumWindowSelectors;
        long[] ids = [.. Enumerable.Range(start: 1, count: limit).Select(selector: index => (long)index)];
        foreach (long id in ids)
        {
            workspace.OpenBag(item: personal with { Id = id }, parent: null, external: false,
                    source: bounds, bounds: bounds).ShouldNotBeNull();
        }

        long additional = limit + 1;
        workspace.RequestedWindows(external: false, equipped: [additional]).ShouldBe(expected: ids);
        workspace.OpenBag(item: personal with { Id = additional }, parent: null, external: false, source: bounds,
                bounds: bounds).ShouldBeNull();
        workspace.OpenBag(item: personal with { Id = additional }, parent: null, external: true, source: bounds,
                bounds: bounds).ShouldNotBeNull();
        workspace.CloseBag(id: ids[0]);
        workspace.RequestedWindows(external: false, equipped: [additional])
                .ShouldBe(expected: [.. ids.Skip(count: 1), additional]);
    }

    /// <summary>Quick transfer projects an effect only for the matching action and current stash page.</summary>
    [Fact]
    public void DepositEffect_SelectedStashPage_UsesExactAction()
    {
        FoundationSession session = Start();
        InventoryItem item = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        InventoryModelItem personal = InventoryReadback.ReadItem(row: Scope(session: session, scope: "own")
                .rows.Single(predicate: row => row.GetProperty(propertyName: "Id").GetInt64() == item.Id));
        Dispatch(session: session, sequence: 1, command: InventoryRequests.SelectTarget(target: _stash))
                .ShouldBe(expected: "Ready");
        Dispatch(session: session, sequence: 2,
                command: InventoryRequests.Quick(item: personal, token: 1, deposit: true))
                .ShouldBe(expected: "Applied");
        JsonElement header = Scope(session: session, scope: "external").header;
        InventoryReadback.DepositHighlight(header: header, target: _stash, sequence: 1).ShouldBeNull();
        InventoryReadback.DepositHighlight(header: header, target: ("Stash", "other"), sequence: 2).ShouldBeNull();
        (ImmutableArray<(int x, int y)> cells, int more) effect = InventoryReadback.DepositHighlight(
                header: header, target: _stash, sequence: 2).ShouldNotBeNull();
        StashCell location = session.Inventory.Find(itemId: item.Id).ShouldNotBeNull().Location
                .ShouldBeOfType<StashCell>();
        effect.cells.ShouldContain(expected: (location.X, location.Y));
        effect.more.ShouldBe(expected: 0);
    }

    /// <summary>Quick withdrawal follows the actual carried merge order and leaves both hands empty.</summary>
    [Theory]
    [InlineData("Stash", RunWorld.StashId)]
    [InlineData("Npc", "survivor-02")]
    [InlineData("Corpse", "nearby-corpse")]
    [InlineData("Pile", "nearby-pile")]
    public void QuickWithdraw_ActualCarry_MergesWithoutEquipping(string kind, string targetId)
    {
        FoundationSession session = Start();
        InventoryItem bag = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack");
        ItemDefinition definition = session.Definitions.Items["IT-08"];
        var carried = new InventoryItem(id: session.Inventory.NextItemId, definitionId: definition.Id,
                quantity: 1, condition: null, location: RunItemTransfer.Container(definition: definition,
                        containerId: bag.Id, x: 0, y: 0), storageGrid: null);
        session.TryEditInventory(edit: (inventory, _, _) =>
                inventory.WithItems(items: inventory.Items.Add(item: carried), nextItemId: carried.Id + 1))
                .ShouldBeTrue();
        long? container = SeedExternalBerries(session: session, kind: kind, targetId: targetId);
        Dispatch(session: session, sequence: 1, command: InventoryRequests.SelectTarget(target: (kind, targetId)))
                .ShouldBe(expected: "Ready");
        InventoryModelItem selected = Scope(session: session, scope: "external", container: container)
                .rows.Select(selector: InventoryReadback.ReadItem)
                .First(predicate: entry => entry.Definition is "IT-08");
        RunInventory before = session.Inventory;
        Dispatch(session: session, sequence: 2,
                command: InventoryRequests.Quick(item: selected, token: 400, deposit: false))
                .ShouldBe(expected: "AccessLost");
        session.Inventory.ShouldBeSameAs(expected: before);
        Dispatch(session: session, sequence: 3,
                command: InventoryRequests.Quick(item: selected, token: 1, deposit: false))
                .ShouldBe(expected: "Applied");
        session.Inventory.Find(itemId: carried.Id).ShouldNotBeNull().Quantity.ShouldBeGreaterThan(expected: 1);
        session.Inventory.Equipped(survivorId: Owner, slot: "left-hand").ShouldBeNull();
        session.Inventory.Equipped(survivorId: Owner, slot: "right-hand").ShouldBeNull();
    }

    private const string Owner = SurvivorsMeleeTests.Owner;
    private static readonly (string kind, string id) _stash = ("Stash", RunWorld.StashId);

    private static FoundationSession Start()
    {
        var stash = new WorldAnchor(id: RunWorld.StashId, contact: new WorldPoint(x: -5500, y: 0),
                kind: WorldAccess.Stash);
        var corpse = new WorldAnchor(id: "nearby-corpse", contact: new WorldPoint(x: -7900, y: 0),
                kind: WorldAccess.Corpse);
        var pile = new WorldAnchor(id: "nearby-pile", contact: new WorldPoint(x: -7800, y: 0),
                kind: WorldAccess.Pile);
        var world = new RunWorld(origin: default, groundContactSubunits: 0, mainBuilding: default,
                ranges: RunWorld.DefaultRanges, defenses: [], blockers: [], hostiles: [],
                anchors: [stash, corpse, pile]);
        return SurvivorsMeleeTests.Start(world: world);
    }

    private static long? SeedExternalBerries(FoundationSession session, string kind, string targetId)
    {
        if (kind is "Stash")
        {
            return null;
        }

        InventoryItem from = session.Inventory.Items.First(predicate: item => item.DefinitionId is "IT-08"
                && item.Location is StashCell);
        ItemPath source = session.Inventory.PathTo(itemId: from.Id).ShouldNotBeNull();
        if (kind is "Npc")
        {
            InventoryItem bag = SurvivorsMeleeTests.Equip(session: session, id: "IT-23", slot: "backpack",
                    owner: targetId);
            ContainerCell cell = RunItemTransfer.Container(definition: session.Definitions.Items["IT-08"],
                    containerId: bag.Id, x: 0, y: 0);
            session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.Move(inventory: inventory,
                    expected: source, destination: cell)).ShouldBeTrue();
            return bag.Id;
        }

        session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.Drop(inventory: inventory,
                expected: source, pileId: targetId)).ShouldBeTrue();
        return null;
    }

    private static (JsonElement header, ImmutableArray<JsonElement> rows) Scope(FoundationSession session, string scope,
            long? container = null)
    {
        (_, _, _, JsonElement header, ImmutableArray<JsonElement> rows) = Views(session: session, container: container)
                .Single(predicate: entry => StringComparer.Ordinal.Equals(x: entry.scope, y: scope));
        return (header, rows);
    }

    private static ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> Views(FoundationSession session, long? container = null)
    {
        return session.ReadRunViews(identity: Identity(session: session), externalGrid: container)?.views
                ?? throw new InvalidOperationException(message: "WORKSPACE");
    }

    private static string Dispatch(FoundationSession session, long sequence, InventoryModelCommand command)
    {
        return session.DispatchRunAction(identity: Identity(session: session), key: (Owner, 1, sequence),
                kind: command.Kind, request: command.Request).status;
    }

    private static (string session, string binding, string player) Identity(FoundationSession session)
    {
        return (session.Snapshot.SessionId, "local", "host");
    }
}
