using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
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
/// lifetime, tabs, closing rules, Escape steps, the click gate, the header layout, the bag limit and the window copy.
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
    /// The measured tabs start at the left limit, Close camp ends at the right one, and a heading that is too wide
    /// ellipsizes.
    /// </summary>
    [Fact]
    public void CampHeader_MeasuredWidths_TabsLeftCloseRightAndEllipsize()
    {
        CampWindowHeader header = CampWindowChrome.Layout(left: 24, tabRight: 508, right: 1256, closeWidth: 112,
                tabWidths: [73, 85, 124, 142]);
        header.TabLefts.ShouldBe(expected: [24f, 105f, 198f, 330f]);
        header.TabWidths.ShouldBe(expected: [73f, 85f, 124f, 142f]);
        header.CloseLeft.ShouldBe(expected: 1144);
        CampWindowHeader wide = CampWindowChrome.Layout(left: 24, tabRight: 508, right: 1256, closeWidth: 138,
                tabWidths: [73, 85, 124, 142]);
        wide.CloseLeft.ShouldBe(expected: 1118);
        InventoryModelRect load = new InventoryScreenFrames(width: 1280, height: 720, external: true).Load;
        (wide.CloseLeft - load.X - load.Width).ShouldBe(expected: 16);
        Model.Fit(measured: 180, available: 245).ShouldBe(expected: (180f, false));
        Model.Fit(measured: 180, available: 150).ShouldBe(expected: (150f, true));
        Model.Fit(measured: 180, available: -40).ShouldBe(expected: (0f, true));
        foreach (ImmutableArray<float> widths in new ImmutableArray<float>[]
        {
            [79, 98, 128], [79, 98, 128, -1], [79, float.NaN, 128, 152], [79, 98, float.PositiveInfinity, 152],
            default,
        })
        {
            Should.Throw<ArgumentOutOfRangeException>(actual: () => CampWindowChrome.Layout(left: 24, tabRight: 508,
                    right: 1256, closeWidth: 138, tabWidths: widths));
        }

        foreach ((float left, float limit, float right, float close) in new[] { (24f, 508f, 1256f, -1f),
            (-1f, 508f, 1256f, 138f), (24f, float.NaN, 1256f, 138f), (24f, 508f, float.NaN, 138f) })
        {
            Should.Throw<ArgumentOutOfRangeException>(actual: () => CampWindowChrome.Layout(left: left,
                    tabRight: limit, right: right, closeWidth: close, tabWidths: [79, 98, 128, 152]));
        }

        Should.Throw<ArgumentOutOfRangeException>(actual: () => Model.Fit(measured: -1, available: 10));
        Should.Throw<ArgumentOutOfRangeException>(actual: () => Model.Fit(measured: float.NaN, available: 10));
    }

    /// <summary>
    /// The tabs end at least one gap before the health meter. Tabs that fit exactly keep their widths. Of wider ones
    /// the widest are cut and share the space, and every gap stays 8 px.
    /// </summary>
    [Fact]
    public void CampHeader_WideTabs_EndBeforeTheHealthMeter()
    {
        float limit = new InventoryScreenFrames(width: 1280, height: 720, external: true).Health.X
                - CampWindowChrome.Gap;
        limit.ShouldBe(expected: 508);
        foreach ((float[] measured, float[] lefts, float[] widths) in new (float[], float[], float[])[]
        {
            ([78, 97, 132, 153], [24, 110, 215, 355], [78, 97, 132, 153]),
            ([78, 97, 132, 154], [24, 110, 215, 355], [78, 97, 132, 153]),
            ([100, 120, 150, 170], [24, 132, 260, 388], [100, 120, 120, 120]),
            ([170, 90, 170, 100], [24, 167, 265, 408], [135, 90, 135, 100]),
            ([200, 201, 202, 203], [24, 147, 270, 393], [115, 115, 115, 115]),
            ([80, 141, 141, 141], [24, 112, 246, 381], [80, 126, 127, 127]),
        })
        {
            CampWindowHeader header = CampWindowChrome.Layout(left: 24, tabRight: limit, right: 1256,
                    closeWidth: 113, tabWidths: [.. measured]);
            header.TabLefts.ShouldBe(expected: lefts);
            header.TabWidths.ShouldBe(expected: widths);
            (header.TabLefts[3] + header.TabWidths[3]).ShouldBe(expected: limit);
            header.CloseLeft.ShouldBe(expected: 1143);
        }
    }

    /// <summary>The HUD reason exists only while open; the reach hint only while closed at the main building.</summary>
    [Fact]
    public void CampHud_CaptureAndReach_FollowWindowState()
    {
        var model = new Model();
        (model.CaptureId, model.ReachId).ShouldBe(expected: ((string?)null, (string?)null));
        _ = model.Observe(signal: new CampWindowSignal(epoch: 2, atMainBuilding: false), epoch: 2, connected: true);
        model.ReachId.ShouldBeNull();
        _ = model.Observe(signal: new CampWindowSignal(epoch: 2, atMainBuilding: true), epoch: 2, connected: true);
        (model.CaptureId, model.ReachId).ShouldBe(expected: ((string?)null, "camp.hint.main"));
        model.Show(epoch: 2);
        (model.CaptureId, model.ReachId).ShouldBe(expected: ("camp.hud.close-camp-first", (string?)null));
        model.Close();
        model.CaptureId.ShouldBeNull();
        _ = model.Observe(signal: new CampWindowSignal(epoch: 2, atMainBuilding: true), epoch: 2, connected: false);
        model.ReachId.ShouldBeNull();
    }

    /// <summary>
    /// D-38 (07-31 Run 5 F55): with the camp window open on People, Tab past the last person skips the HUD's
    /// disabled Open inventory and wraps to the first camp tab, whichever side of the camp window the HUD sits on in
    /// the scene tree. Before the repair the button was a stop, so the Tab landed on it and its focus was released.
    /// </summary>
    [Fact]
    public void CampFocus_TabPastLastControl_WrapsToCampTabs()
    {
        Model model = Shown();
        bool stop = FoundationHudState.OpenFocusStop(browsing: true, capture: model.CaptureId);
        stop.ShouldBeFalse();
        TabStep(tree: PeopleTree(hud: stop, hudFirst: true), from: LastPerson, forward: true)
                .ShouldBe(expected: FirstTab);
        TabStep(tree: PeopleTree(hud: stop, hudFirst: false), from: LastPerson, forward: true)
                .ShouldBe(expected: FirstTab);
        TabStep(tree: PeopleTree(hud: true, hudFirst: true), from: LastPerson, forward: true)
                .ShouldBe(expected: OpenInventory, customMessage: "the Run 5 order without D-38");
    }

    /// <summary>D-38: Shift+Tab from the first camp tab skips Open inventory and wraps to the last person.</summary>
    [Fact]
    public void CampFocus_ShiftTabFromFirstTab_WrapsToLastControl()
    {
        Model model = Shown();
        bool stop = FoundationHudState.OpenFocusStop(browsing: true, capture: model.CaptureId);
        foreach (bool hudFirst in new[] { true, false })
        {
            TabStep(tree: PeopleTree(hud: stop, hudFirst: hudFirst), from: FirstTab, forward: false)
                    .ShouldBe(expected: LastPerson);
        }

        TabStep(tree: PeopleTree(hud: true, hudFirst: true), from: FirstTab, forward: false)
                .ShouldBe(expected: OpenInventory, customMessage: "the order without D-38");
    }

    /// <summary>
    /// D-38: once the camp window closes, Open inventory is a focus stop again, as delivered; the Phase 6
    /// own-inventory workspace (browsing without a camp capture reason) never changed it.
    /// </summary>
    [Fact]
    public void CampFocus_WindowCloses_OpenInventoryRegainsFocusStop()
    {
        Model model = Shown();
        FoundationHudState.OpenFocusStop(browsing: true, capture: model.CaptureId).ShouldBeFalse();
        model.Close();
        model.CaptureId.ShouldBeNull();
        bool stop = FoundationHudState.OpenFocusStop(browsing: false, capture: model.CaptureId);
        stop.ShouldBeTrue();
        ImmutableArray<(string Path, bool Stop)> world = [(OpenInventory, stop)];
        TabStep(tree: world, from: OpenInventory, forward: true).ShouldBe(expected: OpenInventory);
        FoundationHudState.OpenFocusStop(browsing: true, capture: null).ShouldBeTrue(
                customMessage: "the Phase 6 workspace keeps the delivered focus stop");
        FoundationHudState.OpenFocusStop(browsing: false, capture: Model.CaptureCopy).ShouldBeTrue(
                customMessage: "a stale reason without browsing leaves the button live");
    }

    /// <summary>Every row the window shows resolves in TXT-01 and in the longer TXT-02 replacement catalog.</summary>
    [Fact]
    public void CampCopy_WindowRows_ResolveInBothCatalogs()
    {
        var english = FoundationCampCopy.Parse(catalog: Catalog(name: "en.json"), catalogId: "TXT-01");
        var expanded = FoundationCampCopy.Parse(catalog: Catalog(name: "expanded.json"),
                catalogId: "TXT-02");
        string[] ids =
        [
            .. CampWindowChrome.Tabs.Select(selector: CampWindowChrome.TabCopy), Model.CloseCopy, Model.PendingCopy,
            Model.UnavailableCopy, Model.AccessCopy, Model.CaptureCopy, Model.HintCopy,
        ];
        ids.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBe(expected: 10);
        foreach (string id in ids)
        {
            string text = english.Text(id: id);
            text.ShouldNotBeNullOrWhiteSpace(customMessage: id);
            expanded.Text(id: id).Length.ShouldBeGreaterThanOrEqualTo(expected: text.Length, customMessage: id);
        }

        english.Text(id: Model.CloseCopy).ShouldBe(expected: "Close camp");
        english.Text(id: Model.HintCopy).ShouldBe(expected: "Main building in reach (E).");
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

    internal const string OpenInventory = "RunHud/Actions/OpenInventory";

    /// <summary>
    /// A simplified test model of keyboard Tab order within one window, after Godot 4.7.2's
    /// Control.find_next_valid_focus and find_prev_valid_focus: a flat circular list of the visible controls in
    /// scene-tree pre-order, of which only those with focus mode All are stops. A disabled button keeps its focus mode,
    /// so it stays a stop. It leaves out focus_next and focus_previous overrides, top-level and sub-window boundaries
    /// and the engine's recursive search, and its lists are written by hand, so it proves the predicate and the
    /// intended order, not the engine. The rendered camp.solo.people Tab cycle gives engine evidence for the camp
    /// window only; the site panel has model evidence only. <paramref name="tree"/> lists the visible controls in tree
    /// order with whether each is a stop; the result is the next or previous stop after <paramref name="from"/>, or
    /// null when no control is a stop.
    /// </summary>
    internal static string? TabStep(ImmutableArray<(string Path, bool Stop)> tree, string from, bool forward)
    {
        int start = tree.Select(selector: entry => entry.Path).ToList().IndexOf(item: from);
        start.ShouldBeGreaterThanOrEqualTo(expected: 0);
        for (int step = 1; step <= tree.Length; step++)
        {
            int index = (((start + (forward ? step : -step)) % tree.Length) + tree.Length) % tree.Length;
            if (tree[index].Stop)
            {
                return tree[index].Path;
            }
        }

        return null;
    }

    private const string Camp = "CampWindow/CampPanels/";
    private const string FirstTab = Camp + "CampTab_Stash";
    private const string LastPerson = Camp + "CampContent/JobPeople/PeopleRows/Survivor_survivor-06";

    private static Model Shown()
    {
        var model = new Model();
        _ = model.Observe(signal: new CampWindowSignal(epoch: 2, atMainBuilding: true), epoch: 2, connected: true);
        model.Show(epoch: 2);
        model.CaptureId.ShouldBe(expected: Model.CaptureCopy);
        return model;
    }

    /// <summary>
    /// The visible buttons of the People tab in tree order: the four tabs, Close camp, Recruit, the job list with the
    /// row, the minus and the plus of each job, and the people of the selected row, here the unemployed. The rows of
    /// the unemployed and of the players have no minus and no plus. A button that is off is no stop, so with little
    /// money only the plus of two jobs is one. The HUD's Open inventory stands before the camp window (it is built
    /// first in a run) or after it (rebuilt after the camp window in a later session; 07-RENDERED-EVIDENCE F55).
    /// </summary>
    private static ImmutableArray<(string Path, bool Stop)> PeopleTree(bool hud, bool hudFirst)
    {
        const string Line = Camp + "CampContent/Jobs/JobRows/JobLine_";
        string[] buttons = ["JobRow_", "JobMinus_", "JobPlus_"];
        string[] rows = [.. FoundationCampRoster.Roles.Select(selector: role => role.Id),
            FoundationCampRoster.ControlledGroup];
        ImmutableArray<(string Path, bool Stop)> camp =
        [
            .. CampWindowChrome.Tabs.Select(selector: tab => (Camp + "CampTab_" + tab.ToString(), true)),
            (Camp + "CloseCamp", true), (Camp + "CampContent/RecruitButton", true),
            .. rows.SelectMany(selector: row => buttons.Where(predicate: button => button is "JobRow_"
                    || row is not ("unassigned" or FoundationCampRoster.ControlledGroup)).Select(selector: button =>
                            (Line + row + "/" + button + row, button is "JobRow_"
                                    || (button is "JobPlus_" && row is "gatherer" or "worker")))),
            .. Enumerable.Range(start: 2, count: 5).Select(selector: index => (Camp
                    + "CampContent/JobPeople/PeopleRows/Survivor_survivor-0" + index, true)),
        ];
        return hudFirst ? camp.Insert(index: 0, item: (OpenInventory, hud)) : camp.Add(item: (OpenInventory, hud));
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

    private static byte[] Catalog(string name)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text", path3: name));
    }
}
