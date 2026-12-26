using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Command = KingdomZombies.Foundation.InputWorkspaceCommand;
using InventoryModel = KingdomZombies.Foundation.Inventory.FoundationInventoryInteraction;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the engine-free camp window model (B-12): main-building routing through a real camp scope, the request
/// lifetime, tabs, closing rules, Escape steps, the click gate and the bag limit. The frame of the window stands in
/// <see cref="CampWindowChromeTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampInteractionTests
{
    /// <summary>
    /// Tracer: a real coordinator's camp scope at the main building opens the model on Stash, and the ordinary select
    /// action for the stash target gives a host-authorized external view of the shared stash.
    /// </summary>
    [Fact]
    public void CampTracer_MainBuildingInteract_OpensStashWithStashSelected()
    {
        Model.StashTarget.ShouldBe(expected: (WorldAccess.Stash.ToString(), RunWorld.StashId));
        FoundationCoordinator solo = Solo();
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        Reach(coordinator: solo, offset: 0);
        solo.Update(elapsedMilliseconds: 0);
        long epoch = Epoch(coordinator: solo);
        CampWindowSignal signal = Model.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull();
        signal.ShouldBe(expected: new CampWindowSignal(epoch: epoch, atMainBuilding: true));
        var model = new Model();
        model.Observe(signal: signal, epoch: epoch, connected: true).ShouldBe(expected: CampWindowClosing.None);
        model.Current.ShouldBe(expected: signal);
        model.Decide(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Open);
        model.Show(epoch: epoch);
        (model.Open, model.Active, model.Pending).ShouldBe(expected: (true, CampWindowTab.Stash, false));
        InventoryModelCommand select = InventoryRequests.SelectTarget(target: Model.StashTarget);
        _ = solo.SubmitRunAction(kind: select.Kind, request: select.Request).ShouldNotBeNull();
        solo.Update(elapsedMilliseconds: 0);
        FoundationRunView external = solo.ReadRunRender().ShouldNotBeNull().Views["external"];
        InventoryReadback.ExternalTarget(header: external.Header).ShouldBe(expected: Model.StashTarget);
        external.Header.GetProperty(propertyName: "TargetId").GetString().ShouldBe(expected: "foundation.stash");
    }

    /// <summary>
    /// Away from the main building, without a request, for another epoch, with an ill-typed signal or with the own
    /// workspace open, E keeps its delivered Phase 6 route.
    /// </summary>
    [Fact]
    public void CampTracer_AwayOrUnrequested_DelegatesInteract()
    {
        FoundationCoordinator solo = Solo();
        Reach(coordinator: solo, offset: 0);
        long epoch = Epoch(coordinator: solo);
        Model.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldBeNull();
        Delegates(readback: solo.ReadRunRender(), epoch: epoch);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        FoundationRunReadback near = solo.ReadRunRender().ShouldNotBeNull();
        Model.Read(readback: near, epoch: epoch).ShouldNotBeNull().AtMainBuilding.ShouldBeTrue();
        Model.Read(readback: near, epoch: epoch + 1).ShouldBeNull();
        Model.Read(readback: near, epoch: 0).ShouldBeNull();
        Delegates(readback: near, epoch: epoch + 1);
        foreach (string header in new[] { "{\"AtMainBuilding\":1}", "{\"AtMainBuilding\":null}", "{}", "[]" })
        {
            FoundationRunReadback forged = WithCamp(readback: near, header: header);
            Model.Read(readback: forged, epoch: epoch).ShouldBeNull(customMessage: header);
            Delegates(readback: forged, epoch: epoch);
        }

        var model = new Model();
        _ = model.Observe(signal: Model.Read(readback: near, epoch: epoch), epoch: epoch, connected: true);
        model.Decide(command: Command.Interact, workspaceOpen: true).ShouldBe(expected: CampWindowRoute.Delegate);
        Reach(coordinator: solo, offset: 100_000);
        solo.Update(elapsedMilliseconds: 0);
        Model.Read(readback: solo.ReadRunRender(), epoch: epoch).ShouldNotBeNull().AtMainBuilding.ShouldBeFalse();
        Delegates(readback: solo.ReadRunRender(), epoch: epoch);
    }

    /// <summary>A camp scope beside the workspace views never throws in Version or makes a projection stale.</summary>
    [Fact]
    public void CampVersion_CampScope_LeavesWorkspaceProjectionCurrent()
    {
        FoundationCoordinator solo = Solo();
        Reach(coordinator: solo, offset: 0);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        FoundationRunReadback readback = solo.ReadRunRender().ShouldNotBeNull();
        readback.Views.ContainsKey(key: Model.CampScope).ShouldBeTrue();
        string version = InventoryReadback.Version(readback: readback);
        var without = new FoundationRunReadback(roster: readback.Roster, world: readback.World,
                views: readback.Views.Remove(key: Model.CampScope), feedback: readback.Feedback);
        version.ShouldBe(expected: InventoryReadback.Version(readback: without));
        InventoryReadback.Version(readback: WithCamp(readback: readback, header: "{\"AtMainBuilding\":false}"))
                .ShouldBe(expected: version);
    }

    /// <summary>Closed, every command keeps its delivered route; open, E is consumed, I closes, Escape steps.</summary>
    [Fact]
    public void CampRoute_OpenWindow_ConsumesClosesAndSteps()
    {
        var model = new Model();
        foreach (Command command in Enum.GetValues<Command>())
        {
            model.Decide(command: command, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Delegate);
        }

        _ = model.Observe(signal: new CampWindowSignal(epoch: 3, atMainBuilding: true), epoch: 3, connected: true);
        model.Decide(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Open);
        model.Decide(command: Command.Inventory, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Delegate);
        model.Decide(command: Command.Escape, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Delegate);
        model.Show(epoch: 3);
        model.Decide(command: Command.Interact, workspaceOpen: true).ShouldBe(expected: CampWindowRoute.Consume);
        model.Decide(command: Command.Inventory, workspaceOpen: true).ShouldBe(expected: CampWindowRoute.Close);
        model.Decide(command: Command.Escape, workspaceOpen: true).ShouldBe(expected: CampWindowRoute.EscapeStash);
        _ = model.Select(tab: CampWindowTab.People);
        model.Decide(command: Command.Escape, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.EscapeTab);
        model.Close();
        model.Decide(command: Command.Escape, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Delegate);
    }

    /// <summary>The scope is requested once per living epoch and retried at most every 1000 ms while absent.</summary>
    [Fact]
    public void CampScope_RequestLifetime_OncePerEpochWithRetry()
    {
        var model = new Model();
        model.NeedsRequest(epoch: 0, now: 0).ShouldBeFalse();
        model.NeedsRequest(epoch: 1, now: 0).ShouldBeTrue();
        model.Requested(epoch: 1, now: 100);
        model.NeedsRequest(epoch: 1, now: 100).ShouldBeFalse();
        model.NeedsRequest(epoch: 1, now: 1099).ShouldBeFalse();
        model.NeedsRequest(epoch: 1, now: 1100).ShouldBeTrue();
        model.Requested(epoch: 1, now: 1100);
        _ = model.Observe(signal: new CampWindowSignal(epoch: 1, atMainBuilding: false), epoch: 1, connected: true);
        model.NeedsRequest(epoch: 1, now: 9000).ShouldBeFalse();
        model.NeedsRequest(epoch: 2, now: 9000).ShouldBeTrue();
        model.NeedsRequest(epoch: 0, now: 9000).ShouldBeFalse();
        model.Snapshot().RequestedEpoch.ShouldBe(expected: 1);
        model.Reset();
        model.Snapshot().ShouldBe(expected: new CampWindowObservation(open: false, tab: "Stash", pending: false,
                atMainBuilding: null, requestedEpoch: 0));
    }

    /// <summary>
    /// Tab selection reports leaving and entering Stash. On the camp Stash tab bags clamp below the top row and
    /// above y 644, closing clears the limit but keeps positions, and a reset forgets them (D-04).
    /// </summary>
    [Fact]
    public void CampTabs_LeaveAndReturnStash_ClosesBagsKeepsPositionsAndClamps()
    {
        var model = new Model();
        model.Select(tab: CampWindowTab.People).ShouldBe(expected: (false, false));
        model.Show(epoch: 1);
        model.Select(tab: CampWindowTab.Stash).ShouldBe(expected: (false, false));
        model.Select(tab: CampWindowTab.People).ShouldBe(expected: (true, false));
        model.Select(tab: CampWindowTab.Food).ShouldBe(expected: (false, false));
        model.Select(tab: CampWindowTab.Main).ShouldBe(expected: (false, false));
        model.Select(tab: CampWindowTab.Stash).ShouldBe(expected: (false, true));
        model.Active.ShouldBe(expected: CampWindowTab.Stash);
        var bounds = new InventoryModelRect(x: 0, y: 0, width: 1280, height: 720);
        var frames = new InventoryScreenFrames(width: 1280, height: 720, external: true);
        InventoryModelRect limit = frames.WindowLimit;
        limit.ShouldBe(expected: new InventoryModelRect(x: 24, y: 68, width: 1232, height: 576));
        frames.CampContent.ShouldBe(expected: new InventoryModelRect(x: 24, y: 112, width: 1232, height: 480));
        var workspace = new InventoryModel();
        InventoryModelItem bag = Bag();
        var source = new InventoryModelRect(x: 100, y: 40, width: 52, height: 46);
        workspace.Show(external: true);
        workspace.Limit = limit;
        workspace.OpenBag(item: bag, parent: null, external: false, source: source, bounds: bounds)
                .ShouldNotBeNull().Frame.Y.ShouldBe(expected: 68);
        InventoryModelRect moved = workspace.MoveBag(id: bag.Id, x: 300, y: 600, bounds: bounds)
                .ShouldNotBeNull().Frame;
        (moved.Y + moved.Height).ShouldBe(expected: 644);
        workspace.Close();
        (workspace.Windows.Count, workspace.Limit).ShouldBe(expected: (0, (InventoryModelRect?)null));
        workspace.Show(external: true);
        workspace.Limit = limit;
        workspace.OpenBag(item: bag, parent: null, external: false, source: source, bounds: bounds)
                .ShouldNotBeNull().Frame.ShouldBe(expected: moved);
        workspace.Reset();
        workspace.Limit.ShouldBeNull();
        workspace.Show(external: true);
        workspace.OpenBag(item: bag, parent: null, external: false, source: source, bounds: bounds)
                .ShouldNotBeNull().Frame.Y.ShouldBe(expected: 40);
    }

    /// <summary>
    /// D-05: the same epoch at the main building stays open, access loss closes with its notice, epoch or connection
    /// changes close silently, and an absent scope keeps the window open and pending.
    /// </summary>
    [Fact]
    public void CampAccess_ClosingRules_FollowD05()
    {
        var model = new Model();
        model.Accepts(tab: CampWindowTab.Stash).ShouldBeFalse();
        var near = new CampWindowSignal(epoch: 5, atMainBuilding: true);
        _ = model.Observe(signal: near, epoch: 5, connected: true);
        model.Show(epoch: 5);
        model.Observe(signal: near, epoch: 5, connected: true).ShouldBe(expected: CampWindowClosing.None);
        model.Open.ShouldBeTrue();
        model.Accepts(tab: CampWindowTab.Stash).ShouldBeTrue();
        model.Accepts(tab: CampWindowTab.People).ShouldBeFalse();
        model.Observe(signal: near with { AtMainBuilding = false }, epoch: 5, connected: true)
                .ShouldBe(expected: CampWindowClosing.AccessLost);
        Model.AccessCopy.ShouldBe(expected: "camp.access.main");
        model.Observe(signal: null, epoch: 0, connected: true).ShouldBe(expected: CampWindowClosing.Silent);
        model.Observe(signal: near with { Epoch = 6 }, epoch: 6, connected: true)
                .ShouldBe(expected: CampWindowClosing.Silent);
        model.Observe(signal: near, epoch: 5, connected: false).ShouldBe(expected: CampWindowClosing.Silent);
        model.Observe(signal: null, epoch: 5, connected: true).ShouldBe(expected: CampWindowClosing.None);
        (model.Open, model.Pending).ShouldBe(expected: (true, true));
        model.Accepts(tab: CampWindowTab.Stash).ShouldBeFalse();
        model.Observe(signal: near, epoch: 5, connected: true).ShouldBe(expected: CampWindowClosing.None);
        model.Pending.ShouldBeFalse();
        model.Close();
        model.Accepts(tab: CampWindowTab.Stash).ShouldBeFalse();
    }

    /// <summary>
    /// E156: with a host and one guest, the host's open camp window stays open on each tab while 2000 ms pass in
    /// 500 ms exchanges. The world clock advances, the guest keeps moving, the host scope stays at the main building,
    /// the host input context blocks gameplay and the guest away from the main building keeps its Phase 6 route.
    /// </summary>
    [Fact]
    public void Phase07_E156_OpenWindowKeepsWorldRunning()
    {
        var room = new SurvivorsPublicationTests.Room();
        FoundationCoordinator guest = room.Join(sender: 2);
        FoundationCoordinator host = room.Host;
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: host);
        string walker = guest.LocalRunControl.ShouldNotBeNull().survivorId;
        guest.Submit(direction: 1).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest, elapsed: 1000);
        decimal hostX = Contact(session: session, coordinator: host).X;
        int away = Contact(session: session, coordinator: guest).X >= hostX ? -1 : 1;
        Reach(coordinator: host, offset: away * 1000);
        host.RequestRunCamp(open: true).ShouldBeTrue();
        guest.RequestRunCamp(open: true).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        long hostEpoch = Epoch(coordinator: host);
        long guestEpoch = Epoch(coordinator: guest);
        var model = new Model();
        _ = model.Observe(signal: Model.Read(readback: host.ReadRunRender(), epoch: hostEpoch), epoch: hostEpoch,
                connected: true);
        model.Decide(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Open);
        model.Show(epoch: hostEpoch);
        long elapsed = Elapsed(host: host);
        decimal walked = Walker(session: session, survivor: walker);
        foreach (CampWindowTab tab in CampWindowChrome.Tabs)
        {
            _ = model.Select(tab: tab);
            room.Exchange(sender: 2, guest: guest, elapsed: 500);
            elapsed += 500;
            Elapsed(host: host).ShouldBe(expected: elapsed);
            decimal now = Walker(session: session, survivor: walker);
            now.ShouldBeGreaterThan(expected: walked, customMessage: tab.ToString());
            walked = now;
            CampWindowSignal signal = Model.Read(readback: host.ReadRunRender(), epoch: hostEpoch).ShouldNotBeNull();
            signal.AtMainBuilding.ShouldBeTrue();
            model.Observe(signal: signal, epoch: hostEpoch, connected: true).ShouldBe(expected: CampWindowClosing.None);
            (model.Open, model.Active).ShouldBe(expected: (true, tab));
            var visitor = new Model();
            _ = visitor.Observe(signal: Model.Read(readback: guest.ReadRunRender(), epoch: guestEpoch)
                    .ShouldNotBeNull(), epoch: guestEpoch, connected: true);
            visitor.Current.ShouldNotBeNull().AtMainBuilding.ShouldBeFalse();
            visitor.Decide(command: Command.Interact, workspaceOpen: false).ShouldBe(
                    expected: CampWindowRoute.Delegate);
        }

        var input = new FoundationInput();
        input.SetContext(gameplay: FoundationInput.WorldAllowed(alive: true, focused: true, popup: false, panel: true,
                guiFocused: false));
        input.Set(key: 68, pressed: true);
        input.Direction.ShouldBe(expected: 0);
        input.Set(key: 49, pressed: true);
        input.Held(key: 49).ShouldBeFalse();
        input.Mouse(pressed: true);
        input.TakeClick(world: true).ShouldBeFalse();
    }

    /// <summary>
    /// E168: Escape steps the panel first (drag, menu, list, bags, field, then the window), and only a further Escape
    /// with the window closed reaches the run menu. Open, no world click and no inactive or pending tab is accepted.
    /// </summary>
    [Fact]
    public void Phase07_E168_EscapeClosesPanelBeforeMenu()
    {
        (bool drag, bool menu, bool list, int bags, bool editing) state = (true, true, true, 2, true);
        List<CampWindowEscapeStep> steps = [];
        CampWindowEscapeStep step;
        do
        {
            step = Model.Step(drag: state.drag, menu: state.menu, list: state.list, bags: state.bags,
                    editing: state.editing);
            steps.Add(item: step);
            state = Apply(state: state, step: step);
        }
        while (step != CampWindowEscapeStep.CloseWindow);

        steps.ShouldBe(expected:
        [
            CampWindowEscapeStep.CancelDrag, CampWindowEscapeStep.DismissMenu, CampWindowEscapeStep.LeaveList,
            CampWindowEscapeStep.CloseBag, CampWindowEscapeStep.CloseBag, CampWindowEscapeStep.LeaveField,
            CampWindowEscapeStep.CloseWindow,
        ]);
        var model = new Model();
        _ = model.Observe(signal: new CampWindowSignal(epoch: 4, atMainBuilding: true), epoch: 4, connected: true);
        model.Show(epoch: 4);
        _ = model.Select(tab: CampWindowTab.Food);
        model.Decide(command: Command.Escape, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.EscapeTab);
        var input = new FoundationInput();
        input.SetContext(gameplay: FoundationInput.WorldAllowed(alive: true, focused: true, popup: false,
                panel: model.Open, guiFocused: false));
        input.Mouse(pressed: true);
        input.TakeClick(world: false).ShouldBeFalse();
        model.Accepts(tab: CampWindowTab.Food).ShouldBeTrue();
        model.Accepts(tab: CampWindowTab.People).ShouldBeFalse();
        _ = model.Observe(signal: null, epoch: 4, connected: true);
        model.Accepts(tab: CampWindowTab.Food).ShouldBeFalse();
        model.Close();
        model.Decide(command: Command.Escape, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Delegate);
    }

    private static FoundationCoordinator Solo()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, fixture: "field");
        solo.Update(elapsedMilliseconds: 0);
        return solo;
    }

    private static long Epoch(FoundationCoordinator coordinator)
    {
        return coordinator.LocalRunControl.ShouldNotBeNull().generation;
    }

    private static WorldPoint Contact(FoundationSession session, FoundationCoordinator coordinator)
    {
        string survivor = coordinator.LocalRunControl.ShouldNotBeNull().survivorId;
        return CampSeamTests.Root(session: session).World.ActorContact(
                survivor: SurvivorsMeleeTests.Survivor(session: session, id: survivor));
    }

    /// <summary>Puts the stash anchor at the coordinator's survivor contact plus an offset in subunits.</summary>
    private static void Reach(FoundationCoordinator coordinator, long offset)
    {
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: coordinator);
        RunWorld world = CampSeamTests.Root(session: session).World;
        WorldPoint contact = Contact(session: session, coordinator: coordinator);
        var stash = new WorldAnchor(id: RunWorld.StashId, contact: new WorldPoint(x: contact.X + offset,
                y: contact.Y), kind: WorldAccess.Stash);
        var moved = new RunWorld(origin: world.Origin, groundContactSubunits: world.GroundContactSubunits,
                mainBuilding: world.MainBuilding, ranges: world.Settings, defenses: world.Defenses,
                blockers: world.Blockers, hostiles: world.Hostiles, anchors: world.Anchors.Where(predicate: anchor =>
                        !StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)).Append(element: stash),
                survivorBarriers: world.SurvivorBarriers);
        session.TryReplaceRunWorld(candidate: moved).ShouldBeTrue();
    }

    private static void Delegates(FoundationRunReadback? readback, long epoch)
    {
        var model = new Model();
        _ = model.Observe(signal: Model.Read(readback: readback, epoch: epoch), epoch: epoch, connected: true);
        model.Decide(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Delegate);
    }

    private static FoundationRunReadback WithCamp(FoundationRunReadback readback, string header)
    {
        FoundationRunView camp = readback.Views[Model.CampScope];
        var forged = new FoundationRunView(revision: camp.Revision, epoch: camp.Epoch, token: camp.Token,
                header: JsonDocument.Parse(json: header).RootElement.Clone(), rows: camp.Rows);
        return new FoundationRunReadback(roster: readback.Roster, world: readback.World,
                views: readback.Views.SetItem(key: Model.CampScope, value: forged), feedback: readback.Feedback);
    }

    private static long Elapsed(FoundationCoordinator host)
    {
        return host.ReadRunRender().ShouldNotBeNull().World.ShouldNotBeNull().GetProperty(propertyName: "Elapsed")
                .GetInt64();
    }

    private static decimal Walker(FoundationSession session, string survivor)
    {
        return session.ReadRunPublic().ShouldNotBeNull().world.GetProperty(propertyName: "Actors").EnumerateArray()
                .Single(predicate: actor => StringComparer.Ordinal.Equals(x: actor.GetProperty(propertyName: "Id")
                        .GetString(), y: survivor)).GetProperty(propertyName: "X").GetDecimal();
    }

    private static InventoryModelItem Bag()
    {
        return new InventoryModelItem(id: 77, stamp: "s77", definition: "IT-23", name: "Bag", icon: "bag", quantity: 1,
                maxStack: 1, weight: 1, condition: null, maximumCondition: null, width: 2, height: 2,
                storageWidth: 4, storageHeight: 4, equipmentSlot: "", food: false, rotatable: false,
                location: new InventoryModelLocation(kind: "equipment", targetId: "survivor-01", slot: "backpack"));
    }

    private static (bool drag, bool menu, bool list, int bags, bool editing) Apply(
            (bool drag, bool menu, bool list, int bags, bool editing) state, CampWindowEscapeStep step)
    {
        return step switch
        {
            CampWindowEscapeStep.CancelDrag => state with { drag = false },
            CampWindowEscapeStep.DismissMenu => state with { menu = false },
            CampWindowEscapeStep.LeaveList => state with { list = false },
            CampWindowEscapeStep.CloseBag => state with { bags = state.bags - 1 },
            CampWindowEscapeStep.LeaveField => state with { editing = false },
            _ => state,
        };
    }
}
