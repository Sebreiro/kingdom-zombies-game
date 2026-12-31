using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Command = KingdomZombies.Foundation.InputWorkspaceCommand;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;
using Sites = KingdomZombies.Foundation.Camp.FoundationCampSites;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the engine-free Main building and site panel models (B-12): site reach from the camp scope and the frame
/// rule, the UA-3 E route, the panel's closing and Escape rules, the shared request tracker, every status, work,
/// order and feedback line, the fail-closed readers and the UI-SPEC geometry, against real coordinators and seeded
/// readbacks with 07-05's field names.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampSitePanelTests
{
    /// <summary>
    /// Tracer: a real solo coordinator starts beside the empty site of the barracks, so E would open that site at once.
    /// It walks into the reach of left.tower.1, E opens the site panel on it, and the host accepts a camp-build of
    /// exactly the visible 40 money once; the frame's paid progress then shows in the panel.
    /// </summary>
    [Fact]
    public void SiteTracer_TowerSite_BuildsVisibleOrderOnce()
    {
        FoundationCampCopy copy = CampTabTests.English();
        (FoundationCoordinator solo, long epoch) = Ordinary();
        FoundationRunReadback start = solo.ReadRunRender().ShouldNotBeNull();
        Sites.InReach(readback: start, epoch: epoch, survivor: Owner).ShouldBe(expected: [Barracks]);
        var model = new Model();
        Observe(model: model, readback: start, epoch: epoch).ShouldBe(expected: CampWindowClosing.None);
        model.Current.ShouldNotBeNull().AtMainBuilding.ShouldBeFalse();
        model.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.Open);
        model.Decide(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Delegate);
        _ = CampSaleTests.Carry(session: SurvivorsPublicationTests.Session(coordinator: solo), definitionId: "IT-01",
                quantity: 40);
        FoundationRunReadback near = Walk(coordinator: solo, epoch: epoch, site: Tower);
        Sites.InReach(readback: near, epoch: epoch, survivor: Owner).ShouldBe(expected: [Tower]);
        Observe(model: model, readback: near, epoch: epoch).ShouldBe(expected: CampWindowClosing.None);
        model.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.Open);
        model.SiteState.ShowSite(epoch: epoch).ShouldBeTrue();
        (model.Site, model.Accepts(tab: CampWindowTab.Main)).ShouldBe(expected: (Tower, true));
        var sites = new Sites();
        sites.Open(watermark: CampRosterReader.LastEvent(world: near.World));
        CampOrderView before = Build(sites: sites, copy: copy, readback: near, epoch: epoch, model: model, now: 1000);
        (before.Title, before.Work.Line).ShouldBe(expected: ("Tower 1 (left)", "No paid work order."));
        before.Orders.Select(selector: block => (block.Text, block.Enabled)).ShouldBe(
                expected: [("Build Tower · 40 money", true)]);
        long money = Money(readback: near, epoch: epoch);
        long watermark = CampRosterReader.LastEvent(world: near.World);
        CampWindowTerms terms = Sites.Order(view: before, kind: "camp-build").ShouldNotBeNull();
        terms.Kind.ShouldBe(expected: "camp-build");
        terms.Request.GetRawText().ShouldBe(expected: """{"Site":"left.tower.1","Price":40}""");
        CampWindowOutcome outcome = model.Requests.Track(tab: CampWindowTab.Main, terms: terms,
                receipt: solo.SubmitRunAction(kind: terms.Kind, request: terms.Request), watermark: watermark,
                now: 1000).ShouldNotBeNull();
        (outcome.Accepted, model.InFlight).ShouldBe(expected: (true, null));
        Build(sites: sites, copy: copy, readback: near, epoch: epoch, model: model, now: 2999).Feedback.ShouldBe(
                expected: "Order placed. Workers start when it is safe.");
        Build(sites: sites, copy: copy, readback: near, epoch: epoch, model: model, now: 3000).Feedback
                .ShouldBeNull();
        solo.Update(elapsedMilliseconds: 0);
        FoundationRunReadback after = solo.ReadRunRender().ShouldNotBeNull();
        Frame(copy: copy, sites: sites, readback: after, epoch: epoch, model: model);
        Money(readback: after, epoch: epoch).ShouldBe(expected: money - 40);
        ImmutableArray<(string Kind, string? Subject)> events = Events(readback: after, above: watermark);
        events.Count(predicate: item => item == ("OrderAccepted", Tower)).ShouldBe(expected: 1);
        events.Count(predicate: item => item == ("Payment", Owner)).ShouldBe(expected: 1);
    }

    /// <summary>
    /// Reach comes from order rows that target a Wall, Tower or uncleared Clearing, nearest first then ordinal ID; a
    /// frame without a row is in reach within exactly 3 u of (site X, Ground); no scope of the epoch gives null.
    /// </summary>
    [Fact]
    public void SiteReach_CampRows_ListNearestOpenableSites()
    {
        object[] sites =
        [
            Site(id: Wall, kind: "Wall", x: -25_000, state: "Unbuilt"),
            Site(id: Tower, kind: "Tower", x: -21_000, state: "Unbuilt"),
            Site(id: "main", kind: "Main", side: "Center", x: 0, health: 600, maximum: 600),
            Site(id: "left.clearing.1", kind: "Clearing", x: -50_000, tier: 0, state: "Unbuilt"),
            Site(id: "left.clearing.2", kind: "Clearing", x: -60_000, tier: 0, state: "Completed"),
        ];
        object[] builds = [Row(kind: "camp-build", target: Wall, price: 20, status: "Accepted"),
            Row(kind: "camp-build", target: Tower, price: 40, status: "InsufficientMoney")];
        Reach(readback: Seeded(sites: sites, rows: builds, actorX: -24_000)).ShouldBe(expected: [Wall, Tower]);
        Reach(readback: Seeded(sites: sites, rows: builds, actorX: -23_000)).ShouldBe(expected: [Tower, Wall]);
        Reach(readback: Seeded(sites: sites, rows: builds)).ShouldBe(expected: [Tower, Wall]);
        object[] others =
        [
            Row(kind: "camp-recruit", target: null, price: 12, status: "Accepted"),
            Row(kind: "camp-sell", target: "IT-08", price: 1, status: "Accepted"),
            Row(kind: "camp-role", target: Owner + "/hunter", price: 5, status: "Accepted"),
            Row(kind: "camp-upgrade", target: "main", price: 80, status: "Accepted"),
            Row(kind: "camp-build", target: "left.wall.9", price: 20, status: "Accepted"),
            Row(kind: "camp-clear", target: "left.clearing.2", price: 15, status: "Accepted"),
        ];
        Reach(readback: Seeded(sites: sites, rows: others, actorX: -24_000)).ShouldBeEmpty();
        Reach(readback: Seeded(sites: sites, rows: [.. others, .. builds, Row(kind: "camp-clear",
                target: "left.clearing.1", price: 15, status: "OrderInProgress")], actorX: -24_000))
                .ShouldBe(expected: [Wall, Tower, "left.clearing.1"]);
        FoundationRunReadback seeded = Seeded(sites: sites, rows: builds, actorX: -24_000);
        Sites.InReach(readback: seeded, epoch: BaseEpoch() + 1, survivor: Owner).ShouldBeNull();
        Sites.InReach(readback: Without(readback: seeded, scope: Model.CampScope), epoch: BaseEpoch(),
                survivor: Owner).ShouldBeNull();
        Sites.InReach(readback: null, epoch: BaseEpoch(), survivor: Owner).ShouldBeNull();
        Reach(readback: Seeded(sites: sites, rows: [])).ShouldBeEmpty();
        object[] frames =
        [
            Site(id: Wall, kind: "Wall", x: -25_000, state: "Frame", health: 62.5, maximum: 250,
                    order: "Construction", orderTier: 1, done: 0, total: 20),
            Site(id: "left.wall.2", kind: "Wall", x: -19_000, state: "Completed", health: 250, maximum: 250),
            Site(id: "left.wall.3", kind: "Wall", x: -19_000, state: "Unbuilt"),
        ];
        Reach(readback: Seeded(sites: frames, rows: [], actorX: -22_000)).ShouldBe(expected: [Wall]);
        Reach(readback: Seeded(sites: frames, rows: [], actorX: -25_000, actorY: -3_000)).ShouldBe(
                expected: [Wall]);
        Reach(readback: Seeded(sites: frames, rows: [], actorX: -21_999)).ShouldBeEmpty();
        Reach(readback: Seeded(sites: frames, rows: [], actorX: -22_000)).ShouldNotContain(
                elementPredicate: id => Same(left: id, right: "left.wall.2"));
        using var map = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config/map-sites.json")));
        JsonElement[] structures = [.. map.RootElement.GetProperty(propertyName: "walls").EnumerateArray()
                .Concat(second: map.RootElement.GetProperty(propertyName: "towers").EnumerateArray())];
        structures.Length.ShouldBe(expected: 16);
        structures.ShouldAllBe(elementPredicate: site => site.GetProperty(propertyName: "interactionRadius")
                .GetInt64() * 1000 == Sites.FrameReachSubunits);
    }

    /// <summary>
    /// The barracks, the sawmill and the workshop are reached like a wall or a tower: through their order rows, as a
    /// frame without a row within exactly 3 u, and as the open site while its row is missing.
    /// </summary>
    [Fact]
    public void SiteReach_CampBuildings_CountLikeWallsAndTowers()
    {
        object[] empty =
        [
            Site(id: Barracks, kind: "Barracks", x: -6_700, tier: 0, state: "Unbuilt"),
            Site(id: Workshop, kind: "Workshop", side: "Right", x: 6_600, tier: 0, state: "Unbuilt"),
            Site(id: Sawmill, kind: "Sawmill", side: "Right", x: 13_100, tier: 0, state: "Unbuilt"),
        ];
        object[] builds = [Row(kind: "camp-build", target: Sawmill, price: 60, status: "InsufficientMoney"),
            Row(kind: "camp-build", target: Barracks, price: 60, status: "Accepted"),
            Row(kind: "camp-build", target: Workshop, price: 60, status: "Accepted")];
        Reach(readback: Seeded(sites: empty, rows: builds, actorX: 0)).ShouldBe(
                expected: [Workshop, Barracks, Sawmill]);
        Reach(readback: Seeded(sites: empty, rows: [], actorX: -6_700)).ShouldBeEmpty();
        Held(readback: Seeded(sites: empty, rows: [], actorX: 10_100), open: Sawmill).ShouldBe(expected: [Sawmill]);
        Held(readback: Seeded(sites: empty, rows: [], actorX: 10_099), open: Sawmill).ShouldBeEmpty();
        object[] frame = [Site(id: Barracks, kind: "Barracks", x: -6_700, tier: 0, state: "Frame", health: 100,
                maximum: 400, order: "Construction", orderTier: 1, done: 0, total: 60)];
        Reach(readback: Seeded(sites: frame, rows: [], actorX: -9_700)).ShouldBe(expected: [Barracks]);
        Reach(readback: Seeded(sites: frame, rows: [], actorX: -9_701)).ShouldBeEmpty();
        using var buildings = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(
                path1: ProofProtocol.Root, path2: "src/godot-game/game/content/config/buildings.json")));
        JsonElement[] sites = [.. buildings.RootElement.GetProperty(propertyName: "sites").EnumerateArray()];
        sites.Select(selector: site => site.GetProperty(propertyName: "id").GetString()).ShouldBe(
                expected: [Barracks, Workshop, Sawmill]);
        sites.ShouldAllBe(elementPredicate: site => site.GetProperty(propertyName: "interactionRadius")
                .GetInt64() * 1000 == Sites.FrameReachSubunits);
    }

    /// <summary>
    /// UA-3: the main building comes first, then a site in reach, then the delivered Phase 6 nearby route; the open
    /// panel answers every command, so the camp window never opens over it.
    /// </summary>
    [Fact]
    public void SiteRoute_Priority_MainThenSiteThenNearby()
    {
        Model main = Panel(epoch: 5, sites: [Wall], atMainBuilding: true, show: false);
        main.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.None);
        main.Decide(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowRoute.Open);
        Model away = Panel(epoch: 5, sites: [Wall], atMainBuilding: false, show: false);
        away.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.Open);
        away.DecideSite(command: Command.Interact, workspaceOpen: true).ShouldBe(expected: CampWindowSiteRoute.None);
        away.DecideSite(command: Command.Inventory, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.None);
        away.DecideSite(command: Command.Escape, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.None);
        Panel(epoch: 5, sites: [], atMainBuilding: false, show: false).DecideSite(command: Command.Interact,
                workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.None);
        Model window = Panel(epoch: 5, sites: [Wall], atMainBuilding: false, show: false);
        window.Show(epoch: 5);
        window.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.None);
        window.SiteState.ShowSite(epoch: 5).ShouldBeFalse();
        var spectator = new Model();
        _ = spectator.Observe(signal: null, epoch: 0, connected: true);
        _ = spectator.SiteState.ObserveSites(sites: null, cleared: false, epoch: 0, connected: true);
        spectator.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(
                expected: CampWindowSiteRoute.None);
        spectator.SiteState.ShowSite(epoch: 0).ShouldBeFalse();
        Model open = Panel(epoch: 5, sites: [Wall], atMainBuilding: false, show: true);
        open.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(
                expected: CampWindowSiteRoute.Consume);
        open.DecideSite(command: Command.Inventory, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.Close);
        open.DecideSite(command: Command.Escape, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.Escape);
        Enum.GetValues<Command>().ShouldAllBe(elementPredicate: command => open.DecideSite(command: command,
                workspaceOpen: false) != CampWindowSiteRoute.None);
        _ = open.Observe(signal: new CampWindowSignal(epoch: 5, atMainBuilding: true), epoch: 5, connected: true);
        open.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(
                expected: CampWindowSiteRoute.Consume);
    }

    /// <summary>
    /// AC-41: the open panel stays while its site is in reach, closes with access lost when the site leaves the rows,
    /// silently for a cleared clearing, another epoch or a disconnect, and waits while the scope is absent. It shares
    /// the window's one request tracker under Tab.Main.
    /// </summary>
    [Fact]
    public void SitePanel_ClosingRules_FollowAccess()
    {
        Model model = Panel(epoch: 7, sites: [Wall, Tower], atMainBuilding: false, show: true);
        model.Site.ShouldBe(expected: Wall);
        model.SiteState.ObserveSites(sites: [Tower, Wall], cleared: false, epoch: 7, connected: true).ShouldBe(
                expected: CampWindowClosing.None);
        model.SiteState.ObserveSites(sites: [Tower], cleared: false, epoch: 7, connected: true).ShouldBe(
                expected: CampWindowClosing.AccessLost);
        Model.SiteAccessCopy.ShouldBe(expected: "camp.access.site");
        Panel(epoch: 7, sites: [Wall], atMainBuilding: false, show: true).SiteState.ObserveSites(sites: [],
                cleared: true, epoch: 7, connected: true).ShouldBe(expected: CampWindowClosing.Silent);
        foreach ((long epoch, bool connected) in new[] { (8L, true), (0L, true), (7L, false) })
        {
            Panel(epoch: 7, sites: [Wall], atMainBuilding: false, show: true).SiteState.ObserveSites(sites: [Wall],
                    cleared: false, epoch: epoch, connected: connected).ShouldBe(expected: CampWindowClosing.Silent);
        }

        Model waiting = Panel(epoch: 7, sites: [Wall], atMainBuilding: false, show: true);
        waiting.SiteState.ObserveSites(sites: null, cleared: false, epoch: 7, connected: true).ShouldBe(
                expected: CampWindowClosing.None);
        (waiting.Site, waiting.SitePending, waiting.Accepts(tab: CampWindowTab.Main)).ShouldBe(
                expected: (Wall, true, false));
        waiting.SiteState.ObserveSites(sites: [Wall], cleared: false, epoch: 7, connected: true).ShouldBe(
                expected: CampWindowClosing.None);
        (waiting.SitePending, waiting.Accepts(tab: CampWindowTab.Main)).ShouldBe(expected: (false, true));
        new[] { CampWindowTab.Stash, CampWindowTab.People, CampWindowTab.Food }.ShouldAllBe(
                elementPredicate: tab => !waiting.Accepts(tab: tab));
        CampWindowTerms terms = Build(site: Wall);
        waiting.Requests.Track(tab: CampWindowTab.Main, terms: terms, receipt: (3, "Pending"), watermark: 0, now: 10)
                .ShouldBeNull();
        waiting.Accepts(tab: CampWindowTab.Main).ShouldBeFalse();
        _ = waiting.Requests.Resolve(feedback: (3, "OrderInProgress", false), now: 20).ShouldNotBeNull();
        waiting.Requests.Result(tab: CampWindowTab.Main, now: 60_000).ShouldNotBeNull().Status.ShouldBe(
                expected: "OrderInProgress");
        waiting.SiteState.ToggleSiteList();
        _ = waiting.Requests.Track(tab: CampWindowTab.Main, terms: terms, receipt: (4, "Pending"), watermark: 0,
                now: 30);
        waiting.SiteState.CloseSite();
        (waiting.Site, waiting.SiteList, waiting.SitePending, waiting.InFlight).ShouldBe(
                expected: (null, false, false, null));
        waiting.Requests.Result(tab: CampWindowTab.Main, now: 60_000).ShouldBeNull();
        waiting.Accepts(tab: CampWindowTab.Main).ShouldBeFalse();
    }

    /// <summary>
    /// E168 for the site panel: Escape leaves the site list first, then closes the panel; the selector switches the
    /// site; the HUD reason, the world hint and the observation follow the panel.
    /// </summary>
    [Fact]
    public void SitePanel_Escape_LeavesListThenCloses()
    {
        Model model = Panel(epoch: 9, sites: [Wall, Tower], atMainBuilding: false, show: true);
        model.SiteStep().ShouldBe(expected: CampWindowEscapeStep.CloseWindow);
        model.SiteState.ToggleSiteList();
        model.SiteStep().ShouldBe(expected: CampWindowEscapeStep.LeaveList);
        model.SiteState.ToggleSiteList();
        model.SiteStep().ShouldBe(expected: CampWindowEscapeStep.CloseWindow);
        model.SiteState.ToggleSiteList();
        model.SiteState.ChooseSite(id: Tower);
        (model.Site, model.SiteList).ShouldBe(expected: (Tower, false));
        Should.Throw<ArgumentOutOfRangeException>(actual: () => model.SiteState.ChooseSite(id: "left.portal.1"));
        model.CaptureId.ShouldBe(expected: "camp.hud.close-site-first");
        model.ReachId.ShouldBeNull();
        model.SiteState.ToggleSiteList();
        string json = JsonSerializer.Serialize(value: model.Snapshot());
        json.ShouldEndWith(expected: "\"Feedback\":null,\"Site\":\"left.tower.1\",\"SiteList\":true,"
                + "\"Reach\":[\"left.wall.1\",\"left.tower.1\"]}");
        model.SiteState.CloseSite();
        (model.CaptureId, model.ReachId).ShouldBe(expected: (null, "camp.hint.site"));
        model.Snapshot().Site.ShouldBeNull();
        Panel(epoch: 9, sites: [Wall], atMainBuilding: true, show: false).ReachId.ShouldBe(expected: "camp.hint.main");
        Panel(epoch: 9, sites: [], atMainBuilding: false, show: false).ReachId.ShouldBeNull();
        Model window = Panel(epoch: 9, sites: [Wall], atMainBuilding: true, show: false);
        window.Show(epoch: 9);
        (window.ReachId, window.CaptureId).ShouldBe(expected: (null, "camp.hud.close-camp-first"));
    }

    /// <summary>
    /// D-38 for the site panel: while it is open Open inventory is no focus stop, so Tab past the panel's last control
    /// (the site selector, built after the body when several sites are in reach) wraps to Close site, and Shift+Tab
    /// from Close site wraps to it; closing the panel restores the stop.
    /// </summary>
    [Fact]
    public void SiteFocus_TabAtEitherEnd_WrapsInsideThePanel()
    {
        Model model = Panel(epoch: 9, sites: [Wall, Tower], atMainBuilding: false, show: true);
        bool stop = FoundationHudState.OpenFocusStop(browsing: true, capture: model.CaptureId);
        stop.ShouldBeFalse();
        string close = "SitePanel/SitePanels/CloseSite";
        string last = "SitePanel/SitePanels/SiteSelector";
        ImmutableArray<(string Path, bool Stop)> site =
        [
            (close, true), ("SitePanel/SitePanels/SiteBody/SiteColumn/Order_camp-upgrade", true),
            ("SitePanel/SitePanels/SiteBody/SiteColumn/Order_camp-repair", true), (last, true),
        ];
        foreach (ImmutableArray<(string Path, bool Stop)> tree in new[]
                {
                    site.Insert(index: 0, item: (CampWindowChromeTests.OpenInventory, stop)),
                    site.Add(item: (CampWindowChromeTests.OpenInventory, stop)),
                })
        {
            CampWindowChromeTests.TabStep(tree: tree, from: last, forward: true).ShouldBe(expected: close);
            CampWindowChromeTests.TabStep(tree: tree, from: close, forward: false).ShouldBe(expected: last);
        }

        model.SiteState.CloseSite();
        model.CaptureId.ShouldBeNull();
        FoundationHudState.OpenFocusStop(browsing: false, capture: model.CaptureId).ShouldBeTrue();
    }

    /// <summary>
    /// AC-41: an open site panel pauses nothing: the world advances exactly by the elapsed time, the panel stays open,
    /// and world input is captured.
    /// </summary>
    [Fact]
    public void SitePanel_OpenPanel_KeepsWorldRunning()
    {
        (FoundationCoordinator solo, long epoch) = Ordinary();
        FoundationRunReadback near = Walk(coordinator: solo, epoch: epoch, site: Tower);
        var model = new Model();
        _ = Observe(model: model, readback: near, epoch: epoch);
        model.SiteState.ShowSite(epoch: epoch).ShouldBeTrue();
        model.Site.ShouldBe(expected: Tower);
        long elapsed = Elapsed(readback: near);
        solo.Update(elapsedMilliseconds: 500);
        FoundationRunReadback later = solo.ReadRunRender().ShouldNotBeNull();
        Elapsed(readback: later).ShouldBe(expected: elapsed + 500);
        Observe(model: model, readback: later, epoch: epoch).ShouldBe(expected: CampWindowClosing.None);
        model.Site.ShouldBe(expected: Tower);
        FoundationInput.WorldAllowed(alive: true, focused: true, popup: false, panel: model.Site is not null,
                guiFocused: false).ShouldBeFalse();
    }

    /// <summary>
    /// B-18 guest projection only: a guest's camp-build is Pending and blocks presses; the guest readback's action
    /// result resolves it as Accepted, and the guest's next Sites row shows the tower frame.
    /// </summary>
    [Fact]
    public void SiteRequest_GuestBuild_ResolvesFromActionResult()
    {
        FoundationCampCopy copy = CampTabTests.English();
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource);
        FoundationCoordinator guest = room.Join(sender: 2);
        guest.RequestRunCamp(open: true).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        (string survivor, long epoch, long _) = guest.LocalRunControl.ShouldNotBeNull();
        _ = CampSaleTests.Carry(session: SurvivorsPublicationTests.Session(coordinator: room.Host),
                definitionId: "IT-01", quantity: 40, owner: survivor);
        FoundationRunReadback near = GuestWalk(room: room, guest: guest, survivor: survivor, epoch: epoch);
        var model = new Model();
        _ = model.Observe(signal: Model.Read(readback: near, epoch: epoch), epoch: epoch, connected: true);
        _ = model.SiteState.ObserveSites(sites: Sites.InReach(readback: near, epoch: epoch, survivor: survivor),
                cleared: false, epoch: epoch, connected: true);
        model.SiteState.ShowSite(epoch: epoch).ShouldBeTrue();
        model.Site.ShouldBe(expected: Tower);
        CampOrderView view = new Sites().Build(copy: copy, readback: near, epoch: epoch, survivor: survivor,
                generation: epoch, site: Tower, result: null, inFlight: null, now: 0);
        CampWindowTerms terms = Sites.Order(view: view, kind: "camp-build").ShouldNotBeNull();
        model.Requests.Track(tab: CampWindowTab.Main, terms: terms, receipt: guest.SubmitRunAction(kind: terms.Kind,
                request: terms.Request), watermark: 0, now: 10).ShouldBeNull();
        model.InFlight.ShouldNotBeNull().Terms.ShouldBe(expected: terms);
        model.Accepts(tab: CampWindowTab.Main).ShouldBeFalse();
        room.Exchange(sender: 2, guest: guest);
        model.Requests.Resolve(feedback: guest.ReadRunRender().ShouldNotBeNull().Feedback, now: 20).ShouldNotBeNull()
                .Accepted.ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        CampOrderSite frame = Sites.Sites(world: guest.ReadRunRender().ShouldNotBeNull().World).Single(
                predicate: site => Same(left: site.Id, right: Tower));
        (frame.State, frame.Health, frame.Maximum).ShouldBe(expected: ("Frame", 75d, 300d));
    }

    /// <summary>
    /// 07-27 finding 4, real guest wire: the action result and the private camp scope of an accepted camp-build reach
    /// the guest before its public world, so the scope has no row for the tower (a frame has none) while the world
    /// still shows it Unbuilt. The open panel keeps the tower, shows camp.success.order, keeps it on the Frame row,
    /// and closes with access lost only once the guest's public position is beyond 3 u.
    /// </summary>
    [Fact]
    public void SiteReach_GuestScopeBeforeWorld_KeepsOrderedSiteOpen()
    {
        FoundationCampCopy copy = CampTabTests.English();
        var room = new SurvivorsPublicationTests.Room(read: SurvivorsLoadTests.Resource);
        FoundationCoordinator guest = room.Join(sender: 2);
        guest.RequestRunCamp(open: true).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        (string survivor, long epoch, long _) = guest.LocalRunControl.ShouldNotBeNull();
        _ = CampSaleTests.Carry(session: SurvivorsPublicationTests.Session(coordinator: room.Host),
                definitionId: "IT-01", quantity: 40, owner: survivor);
        FoundationRunReadback near = GuestWalk(room: room, guest: guest, survivor: survivor, epoch: epoch);
        var model = new Model();
        GuestObserve(model: model, readback: near, epoch: epoch, survivor: survivor).ShouldBe(
                expected: CampWindowClosing.None);
        model.SiteState.ShowSite(epoch: epoch).ShouldBeTrue();
        model.Site.ShouldBe(expected: Tower);
        var sites = new Sites();
        CampOrderView view = sites.Build(copy: copy, readback: near, epoch: epoch, survivor: survivor,
                generation: epoch, site: Tower, result: null, inFlight: null, now: 0);
        CampWindowTerms terms = Sites.Order(view: view, kind: "camp-build").ShouldNotBeNull();
        model.Requests.Track(tab: CampWindowTab.Main, terms: terms, receipt: guest.SubmitRunAction(kind: terms.Kind,
                request: terms.Request), watermark: 0, now: 10).ShouldBeNull();
        room.Exchange(sender: 2, guest: guest);
        FoundationRunReadback gap = guest.ReadRunRender().ShouldNotBeNull();
        Sites.Sites(world: gap.World).Single(predicate: site => Same(left: site.Id, right: Tower)).State.ShouldBe(
                expected: "Unbuilt");
        Sites.Offers(readback: gap, epoch: epoch).ShouldNotBeNull().ShouldNotContain(
                elementPredicate: offer => Same(left: offer.TargetId, right: Tower));
        Sites.InReach(readback: gap, epoch: epoch, survivor: survivor).ShouldNotBeNull().ShouldBeEmpty();
        GuestObserve(model: model, readback: gap, epoch: epoch, survivor: survivor).ShouldBe(
                expected: CampWindowClosing.None);
        model.Site.ShouldBe(expected: Tower);
        model.Requests.Resolve(feedback: gap.Feedback, now: 20).ShouldNotBeNull().Accepted.ShouldBeTrue();
        sites.Build(copy: copy, readback: gap, epoch: epoch, survivor: survivor, generation: epoch, site: Tower,
                result: model.Requests.Result(tab: CampWindowTab.Main, now: 20), inFlight: model.InFlight,
                now: 20).FeedbackId
                .ShouldBe(expected: "camp.success.order");
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        FoundationRunReadback frame = guest.ReadRunRender().ShouldNotBeNull();
        Sites.Sites(world: frame.World).Single(predicate: site => Same(left: site.Id, right: Tower)).State.ShouldBe(
                expected: "Frame");
        GuestObserve(model: model, readback: frame, epoch: epoch, survivor: survivor).ShouldBe(
                expected: CampWindowClosing.None);
        for (int step = 0; step < 300 && model.Site is not null; step++)
        {
            guest.SubmitRunMotion(direction: 1, sprint: false, jump: false).ShouldBeTrue();
            room.Exchange(sender: 2, guest: guest, elapsed: 100);
            FoundationRunReadback walked = guest.ReadRunRender().ShouldNotBeNull();
            CampWindowClosing closing = GuestObserve(model: model, readback: walked, epoch: epoch, survivor: survivor);
            decimal distance = Math.Abs(value: PublicX(world: walked.World, survivor: survivor) - Sites.Sites(
                    world: walked.World).Single(predicate: site => Same(left: site.Id, right: Tower)).X);
            if (closing is CampWindowClosing.None)
            {
                distance.ShouldBeLessThanOrEqualTo(expected: Sites.FrameReachSubunits);
                continue;
            }

            (closing, distance > Sites.FrameReachSubunits).ShouldBe(expected: (CampWindowClosing.AccessLost, true));
            model.SiteState.CloseSite();
        }

        model.Site.ShouldBeNull();
    }

    /// <summary>
    /// The open-site hold of finding 4 on seeded inconsistent readbacks: an open Wall or Tower with no camp-scope row
    /// stays in reach within exactly 3 u of (site X, Ground) whatever its public state (Unbuilt before a frame shows,
    /// Destroyed before a rebuild frame shows, Completed before the scope's new rows), and not at 3.001 u. Sites that
    /// are not open, and clearings, keep 07-24's rule.
    /// </summary>
    [Fact]
    public void SiteReach_OpenSiteWithoutRow_HoldsOnlyWithinThreeUnits()
    {
        object[] sites =
        [
            Site(id: Wall, kind: "Wall", x: -25_000, state: "Unbuilt"),
            Site(id: Tower, kind: "Tower", x: -21_000, tier: 1, state: "Destroyed", health: 0, maximum: 300),
            Site(id: "left.wall.2", kind: "Wall", x: -19_000, state: "Completed", health: 250, maximum: 250),
            Site(id: "left.clearing.1", kind: "Clearing", x: -22_000, tier: 0, state: "Unbuilt"),
        ];
        Reach(readback: Seeded(sites: sites, rows: [], actorX: -22_000)).ShouldBeEmpty();
        Held(readback: Seeded(sites: sites, rows: [], actorX: -22_000), open: Wall).ShouldBe(expected: [Wall]);
        Held(readback: Seeded(sites: sites, rows: [], actorX: -21_999), open: Wall).ShouldBeEmpty();
        Held(readback: Seeded(sites: sites, rows: [], actorX: -25_000, actorY: -3_000), open: Wall).ShouldBe(
                expected: [Wall]);
        Held(readback: Seeded(sites: sites, rows: [], actorX: -25_000, actorY: -3_001), open: Wall).ShouldBeEmpty();
        Held(readback: Seeded(sites: sites, rows: [], actorX: -22_000), open: Tower).ShouldBe(expected: [Tower]);
        Held(readback: Seeded(sites: sites, rows: [], actorX: -24_001), open: Tower).ShouldBeEmpty();
        Held(readback: Seeded(sites: sites, rows: [], actorX: -22_000), open: "left.wall.2").ShouldBe(
                expected: ["left.wall.2"]);
        Held(readback: Seeded(sites: sites, rows: [], actorX: -22_000), open: "left.clearing.1").ShouldBeEmpty();
        object[] build = [Row(kind: "camp-build", target: Wall, price: 20, status: "Accepted")];
        Held(readback: Seeded(sites: sites, rows: build, actorX: -22_000), open: Tower).ShouldBe(
                expected: [Tower, Wall]);
        Held(readback: Seeded(sites: sites, rows: build, actorX: -10_000), open: Wall).ShouldBe(expected: [Wall]);
        Sites.InReach(readback: Seeded(sites: sites, rows: [], actorX: -22_000), epoch: BaseEpoch() + 1,
                survivor: Owner, open: Wall).ShouldBeNull();
        Sites.InReach(readback: Seeded(sites: sites, rows: [], actorX: -22_000), epoch: BaseEpoch(), survivor: null,
                open: Wall).ShouldNotBeNull().ShouldBeEmpty();
    }

    /// <summary>
    /// AC-40, UIC-16: the status lines name tier and tier name for completed and destroyed structures, the frame or
    /// destroyed state, health with its fraction and the benefits; an upgrade keeps the old tier's lines.
    /// </summary>
    [Fact]
    public void SiteStatus_States_ShowTierHealthAndBenefits()
    {
        FoundationCampCopy copy = CampTabTests.English();
        CampOrderView wall = View(row: Site(id: Wall, tier: 2, health: 900, maximum: 900));
        (wall.TierLine, wall.StateLine, wall.HealthLine, wall.HealthFraction).ShouldBe(expected: (
                "Wall · Tier 2 · " + copy.Text(id: "structure.wall-2.name"), null, "Health 900 / 900", 1d));
        wall.Benefits.ShouldBeEmpty();
        CampOrderView frame = View(row: Site(id: Tower, kind: "Tower", x: -21_000, tier: 0, state: "Frame", health: 75,
                maximum: 300, order: "Construction", orderTier: 1, done: 0, total: 30));
        (frame.TierLine, frame.StateLine, frame.HealthLine, frame.HealthFraction).ShouldBe(expected: (null,
                "Unfinished frame: no border, archers or capacity until complete.", "Health 75 / 300", 0.25));
        frame.Benefits.ShouldBeEmpty();
        object[] guards = [Guard(id: "guard-1", structure: Tower), Guard(id: "guard-2", structure: Tower),
            Guard(id: "guard-3", structure: "left.tower.2"), Guard(id: "guard-4", structure: null)];
        View(row: Site(id: Tower, kind: "Tower", x: -21_000, tier: 2, health: 500, maximum: 500), guards: guards)
                .Benefits.ShouldBe(expected: ["Archers 2"]);
        CampOrderView destroyed = View(row: Site(id: Wall, tier: 2, state: "Destroyed", health: 0, maximum: 900));
        (destroyed.TierLine, destroyed.StateLine, destroyed.HealthLine).ShouldBe(expected: ("Wall · Tier 2 · "
                + copy.Text(id: "structure.wall-2.name"), "Destroyed. Rebuild it first.", "Health 0 / 900"));
        CampOrderView unbuilt = View(row: Site(id: Wall, tier: 0, state: "Unbuilt"));
        (unbuilt.TierLine, unbuilt.StateLine, unbuilt.HealthLine, unbuilt.HealthFraction).ShouldBe(
                expected: (null, null, null, null));
        CampOrderView main = View(row: MainRow(tier: 1, health: 600));
        (main.Title, main.TierLine, main.HealthLine).ShouldBe(expected: ("Main building",
                "Main building · Tier 1 · Campfire and boxes", "Health 600 / 600"));
        main.Benefits.ShouldBe(expected: ["Stash pages: unlimited"], customMessage: "a world without a Works row");
        object[] works = [MainWorks(places: 6, inside: 4)];
        View(row: MainRow(tier: 1, health: 600), works: works).Benefits.ShouldBe(expected: ["Places 6",
            "People inside 4", "Stash pages: unlimited"]);
        object[] attached = [Guard(id: "guard-1", structure: "main"), Guard(id: "guard-2", structure: Tower)];
        View(row: MainRow(tier: 3, health: 1800), works: [MainWorks(places: 10, inside: 0)], guards: attached)
                .Benefits.ShouldBe(expected: ["Places 10", "People inside 0", "Stash pages: unlimited",
                    "Attached archers 1 (share the main building's health)"]);
        CampOrderView upgrading = View(row: Site(id: "main", kind: "Main", side: "Center", x: 0, tier: 1, health: 600,
                maximum: 1000, order: "Upgrade", orderTier: 2, done: 5, total: 60), works: works);
        (upgrading.TierLine, upgrading.Work.Line).ShouldBe(expected: (main.TierLine,
                "Paid upgrade to tier 2 · 5 / 60 worker-seconds"));
        upgrading.Benefits.ShouldBe(expected: ["Places 6", "People inside 4", "Stash pages: unlimited"]);
    }

    /// <summary>
    /// D-15, D-18: the paid-work block shows the order line with its worker-second fraction, the workers against the
    /// configured maximum and the specific waiting reason; with no order only camp.work.none is built.
    /// </summary>
    [Fact]
    public void SiteWork_PaidOrders_ShowProgressWorkersAndWaiting()
    {
        CampOrderWork construction = View(row: Site(id: Wall, tier: 0, state: "Frame", health: 62.5, maximum: 250,
                order: "Construction", orderTier: 1, done: 10, total: 20, workers: 2)).Work;
        (construction.Line, construction.Fraction, construction.Repair, construction.Workers).ShouldBe(expected: (
                "Paid construction · 10 / 20 worker-seconds", 0.5, false, "Workers 2 / 3"));
        View(row: Site(id: Wall, tier: 1, health: 250, maximum: 900, order: "Upgrade", orderTier: 2, done: 1,
                total: 4)).Work.Line.ShouldBe(expected: "Paid upgrade to tier 2 · 1 / 4 worker-seconds");
        View(row: Site(id: Wall, tier: 0, state: "Frame", health: 225, maximum: 900, order: "Rebuild", orderTier: 2,
                done: 3, total: 12)).Work.Line.ShouldBe(expected: "Paid rebuild at tier 2 · 3 / 12 worker-seconds");
        CampOrderWork clearing = View(row: Site(id: "left.clearing.1", kind: "Clearing", x: -50_000, tier: 0,
                state: "Unbuilt", order: "Clearing", done: 15, total: 30)).Work;
        (clearing.Line, clearing.Fraction).ShouldBe(expected: ("Paid clearing · 15 / 30 worker-seconds", 0.5));
        foreach ((string? waiting, string? text) in new (string?, string?)[]
        {
            ("Worker", "Waiting for a worker. Give a survivor the Worker job in the People tab."),
            ("Danger", "Paused: danger nearby."), ("Night", "Paused for the night."),
            ("Route", "Paused: no safe route."), (null, null),
        })
        {
            View(row: Site(id: Wall, tier: 0, state: "Frame", health: 62.5, maximum: 250, order: "Construction",
                    orderTier: 1, done: 0, total: 20, waiting: waiting)).Work.Waiting.ShouldBe(expected: text);
        }

        CampOrderWork none = View(row: Site(id: Wall, tier: 1, health: 250, maximum: 250)).Work;
        (none.Line, none.Fraction, none.Workers, none.Waiting).ShouldBe(expected: ("No paid work order.", null,
                null, null));
        Sites.MaximumWorkers.ShouldBe(expected: 3);
    }

    /// <summary>
    /// UIC-15, D-16, UA-11: a paid repair reads current against maximum health with a health-coloured fraction that
    /// falls with damage and rises with repairs, truncated below full, and shows no new repair fee.
    /// </summary>
    [Fact]
    public void SiteRepair_FurtherDamage_FallsAndRisesWithoutNewFee()
    {
        object[] rows = [Row(kind: "camp-repair", target: Wall, price: 40, status: "OrderInProgress"),
            Row(kind: "camp-upgrade", target: Wall, price: 130, status: "OrderInProgress")];
        CampOrderView repair = View(row: Repairing(health: 1120), rows: rows);
        (repair.Work.Line, repair.Work.Fraction, repair.Work.Repair).ShouldBe(expected: (
                "Paid repair · Health 1120 / 1400", 0.8, true));
        View(row: Repairing(health: 1000), rows: rows).Work.Fraction.ShouldNotBeNull().ShouldBe(expected: 0.714,
                tolerance: 0.0005);
        CampOrderView almost = View(row: Repairing(health: 1399.999), rows: rows);
        (almost.Work.Line, almost.HealthLine).ShouldBe(expected: ("Paid repair · Health 1399.99 / 1400",
                "Health 1399.99 / 1400"));
        almost.Work.Fraction.ShouldNotBeNull().ShouldBeLessThan(expected: 1);
        repair.Orders.Select(selector: block => (block.Kind, block.Text, block.Enabled, block.Note)).ShouldBe(
                expected: [("camp-upgrade", "Upgrade to tier 3 · 130 money", false,
                    "A paid order is already in progress here.")]);
    }

    /// <summary>
    /// D-12, AC-40: an Accepted row is an enabled priced block with its explanation; a blocked row is disabled with
    /// its specific reason; NotEligible is not shown and an unknown status reads camp.error.unavailable.
    /// </summary>
    [Fact]
    public void SiteOrders_RowStatus_ShowsPricedBlocksAndReasons()
    {
        CampOrderView completed = View(row: Site(id: Wall, tier: 2, health: 700, maximum: 900), rows:
        [
            Row(kind: "camp-repair", target: Wall, price: 40, status: "Accepted"),
            Row(kind: "camp-upgrade", target: Wall, price: 130, status: "Accepted"),
            Row(kind: "camp-rebuild", target: Wall, price: 80, status: "NotEligible"),
        ]);
        completed.Orders.Select(selector: block => (block.Kind, block.Text, block.Enabled, block.Note)).ShouldBe(
                expected:
                [
                    ("camp-upgrade", "Upgrade to tier 3 · 130 money", true,
                        "Tier 2 stays active until the upgrade finishes. Completion restores full health."),
                    ("camp-repair", "Repair to full health · 40 money", true, Repair),
                ]);
        Block(row: Site(id: Wall, tier: 2, state: "Destroyed", health: 0, maximum: 900), kind: "camp-rebuild",
                price: 80, status: "Accepted").ShouldBe(expected: ("Rebuild at tier 2 · 80 money", true,
                "Rebuilds directly at tier 2. No border or archers until finished."));
        Block(row: Site(id: "left.clearing.1", kind: "Clearing", x: -50_000, tier: 0, state: "Unbuilt"),
                kind: "camp-clear", price: 15, status: "Accepted").ShouldBe(expected: ("Clear trees · 15 money", true,
                "Opens the building sites behind these trees. Clearing gives no wood; food plants stay."));
        Block(row: Site(id: Wall, tier: 0, state: "Unbuilt"), kind: "camp-build", price: 20, status: "Accepted")
                .ShouldBe(expected: ("Build Wall · 20 money", true, null));
        object completedWall = Site(id: Wall, tier: 2, health: 700, maximum: 900);
        foreach ((string status, string note) in new[]
        {
            ("InsufficientMoney", "Need 130 carried money; you carry 12. Withdraw money from the stash first."),
            ("TierRequired", "Requires a completed main building at tier 3."),
            ("TreesBlock", "Trees block this site. Clear them first."),
            ("PortalBlocks", "Unreachable: an active portal blocks the route."),
            ("OrderInProgress", "A paid order is already in progress here."),
            ("FullHealth", "Already at full health."),
            ("Destroyed", "Destroyed. Rebuild it first."),
            ("Unavailable", "Camp unavailable. Reopen it to try again."),
        })
        {
            Block(row: completedWall, kind: "camp-upgrade", price: 130, status: status).ShouldBe(expected: (
                    "Upgrade to tier 3 · 130 money", false, note), customMessage: status);
        }

        View(row: completedWall, rows: [Row(kind: "camp-upgrade", target: Wall, price: 130, status: "NotEligible")])
                .Orders.ShouldBeEmpty();
    }

    /// <summary>
    /// The tier-3 upgrade row has no price and shows Highest tier reached. disabled; only enabled blocks build terms,
    /// always {"Site", "Price"} with the visible price; no other control exists, and the main takes no build row.
    /// </summary>
    [Fact]
    public void SiteOrders_HighestTierAndTerms_SubmitOnlyVisibleRows()
    {
        CampOrderView top = View(row: Site(id: Wall, tier: 3, health: 1000, maximum: 1400), rows:
        [
            Row(kind: "camp-repair", target: Wall, price: 40, status: "Accepted"),
            Row(kind: "camp-upgrade", target: Wall, price: null, status: "HighestTier"),
        ]);
        top.Orders.Select(selector: block => (block.Kind, block.Text, block.Enabled, block.Note, block.Price))
                .ShouldBe(expected:
                [
                    ("camp-upgrade", "Highest tier reached.", false, null, null),
                    ("camp-repair", "Repair to full health · 40 money", true, top.Orders[1].Note, 40),
                ]);
        Sites.Order(view: top, kind: "camp-upgrade").ShouldBeNull();
        Sites.Order(view: top, kind: "camp-build").ShouldBeNull();
        CampWindowTerms repair = Sites.Order(view: top, kind: "camp-repair").ShouldNotBeNull();
        (repair.Kind, repair.Request.GetRawText(), repair.Subject, repair.Quantity, repair.Price).ShouldBe(
                expected: ("camp-repair", """{"Site":"left.wall.1","Price":40}""", Wall, 1L, 40L));
        Sites.Order(view: View(row: Site(id: Wall, tier: 2, health: 700, maximum: 900), rows: [Row(
                kind: "camp-upgrade", target: Wall, price: 130, status: "InsufficientMoney")]), kind: "camp-upgrade")
                .ShouldBeNull();
        string[] prefixes = ["Build ", "Upgrade to tier ", "Repair to full health · ", "Rebuild at tier ",
            "Clear trees · ", "Highest tier reached.", "Placing order"];
        top.Orders.ShouldAllBe(elementPredicate: block => Sites.OrderKinds.Contains(item: block.Kind,
                equalityComparer: StringComparer.Ordinal) && prefixes.Any(predicate: prefix => block.Text.StartsWith(
                        value: prefix, comparisonType: StringComparison.Ordinal)));
        Sites.CopyIds.ShouldAllBe(elementPredicate: id => !id.Contains(value: "top-up",
                comparisonType: StringComparison.Ordinal) && !id.Contains(value: "maintenance",
                        comparisonType: StringComparison.Ordinal) && !id.Contains(value: "pause",
                                comparisonType: StringComparison.Ordinal));
        foreach (string kind in new[] { "camp-build", "camp-clear" })
        {
            Should.Throw<InvalidDataException>(actual: () => View(row: MainRow(tier: 1, health: 600), site: "main",
                    rows: [Row(kind: kind, target: "main", price: 20, status: "Accepted")])).Message
                    .ShouldStartWith(expected: "CAMP_SITE_ROW", customMessage: kind);
        }

        View(row: MainRow(tier: 1, health: 300), site: "main", rows:
        [
            Row(kind: "camp-repair", target: "main", price: 30, status: "Accepted"),
            Row(kind: "camp-upgrade", target: "main", price: 80, status: "TierRequired"),
        ]).Orders.Length.ShouldBe(expected: 2);
    }

    /// <summary>
    /// UIC-03: the creator's empty-state sentence shows only when true: no order, Completed at the highest tier and
    /// full health, and every remaining row FullHealth or HighestTier. While a paid order runs and no button stands
    /// there, the line says that instead.
    /// </summary>
    [Fact]
    public void SiteOrders_FullHealthHighestTier_ShowsEmptyState()
    {
        const string None = "Full health at the highest tier. Nothing to buy here now.";
        CampOrderView full = View(row: Site(id: Wall, tier: 3, health: 1400, maximum: 1400), rows:
        [
            Row(kind: "camp-upgrade", target: Wall, price: null, status: "HighestTier"),
            Row(kind: "camp-repair", target: Wall, price: 40, status: "FullHealth"),
        ]);
        (full.Orders.IsEmpty, full.Empty, full.Work.Line).ShouldBe(expected: (true, None, "No paid work order."));
        View(row: Site(id: Wall, tier: 3, health: 1400, maximum: 1400)).Empty.ShouldBe(expected: None);
        CampOrderView tierOne = View(row: Site(id: Wall, tier: 1, health: 250, maximum: 250));
        (tierOne.Orders.IsEmpty, tierOne.Empty).ShouldBe(expected: (true, null));
        CampOrderView damaged = View(row: Site(id: Wall, tier: 3, health: 1000, maximum: 1400), rows:
        [
            Row(kind: "camp-upgrade", target: Wall, price: null, status: "HighestTier"),
            Row(kind: "camp-repair", target: Wall, price: 40, status: "Accepted"),
        ]);
        (damaged.Orders.Length, damaged.Empty).ShouldBe(expected: (2, null));
        CampOrderView frame = View(row: Site(id: Wall, tier: 0, state: "Frame", health: 62.5, maximum: 250,
                order: "Construction", orderTier: 1, done: 0, total: 20), rows:
                [Row(kind: "camp-repair", target: Wall, price: 40, status: "NotEligible")]);
        (frame.Orders.IsEmpty, frame.Empty).ShouldBe(expected: (true, "A paid order is already in progress here."));
        frame.Work.Fraction.ShouldNotBeNull();
    }

    /// <summary>
    /// UIC-05, UIC-06, UA-12: an in-flight order disables every block with the pending label; a rejection names the
    /// action and reason with one full stop before No money was spent., and stays until dismissed.
    /// </summary>
    [Fact]
    public void SiteFeedback_Requests_FollowLifetimes()
    {
        object wall = Site(id: Wall, tier: 2, health: 700, maximum: 900);
        object[] rows = [Row(kind: "camp-repair", target: Wall, price: 40, status: "Accepted"),
            Row(kind: "camp-upgrade", target: Wall, price: 130, status: "Accepted")];
        var sent = new CampWindowSubmission(sequence: 3, tab: CampWindowTab.Main, terms: Terms(kind: "camp-upgrade",
                site: Wall, price: 130), watermark: 0);
        CampOrderView pending = View(row: wall, rows: rows, inFlight: sent);
        pending.Orders.Select(selector: block => (block.Text, block.Enabled)).ShouldBe(expected:
                [("Placing order…", false), ("Repair to full health · 40 money", false)]);
        (pending.Feedback, pending.FeedbackId).ShouldBe(expected: ("Placing order…", "camp.pending.order"));
        CampOrderView rejected = View(row: wall, rows: rows, now: 60_000,
                result: new CampWindowOutcome(submission: sent, status: "OrderInProgress", at: 100));
        (rejected.Feedback, rejected.FeedbackId).ShouldBe(expected: ("Order not completed: A paid order is already"
                + " in progress here. No money was spent.", "camp.error.not-completed"));
        View(row: wall, rows: rows, result: new CampWindowOutcome(submission: sent, status: "StaleQuote", at: 0))
                .Feedback.ShouldBe(expected: "Order not completed: Camp unavailable. Reopen it to try again. No money"
                        + " was spent.");
        View(row: wall, rows: rows, result: new CampWindowOutcome(submission: sent, status: "OutOfReach", at: 0))
                .Feedback.ShouldBe(expected: "Order not completed: Wall 1 (left) is out of reach. Move closer to"
                        + " reopen. No money was spent.");
        View(row: wall, rows: rows, result: new CampWindowOutcome(submission: sent, status: "InsufficientMoney", at: 0))
                .Feedback.ShouldBe(expected: "Order not completed: Need 130 carried money; you carry 12. No money"
                        + " was spent.");
        var placed = new CampWindowOutcome(submission: sent, status: "Accepted", at: 1000);
        View(row: wall, rows: rows, result: placed, now: 2999).FeedbackId.ShouldBe(expected: "camp.success.order");
        View(row: wall, rows: rows, result: placed, now: 3000).Feedback.ShouldBeNull();
        var model = new Model();
        _ = model.Requests.Track(tab: CampWindowTab.Main, terms: sent.Terms, receipt: (4, "OrderInProgress"),
                watermark: 0, now: 0);
        model.Requests.Result(tab: CampWindowTab.Main, now: 60_000).ShouldNotBeNull();
        model.Requests.Dismiss(tab: CampWindowTab.Main);
        View(row: wall, rows: rows,
                result: model.Requests.Result(tab: CampWindowTab.Main, now: 60_000)).Feedback.ShouldBeNull();
    }

    /// <summary>
    /// UIC-06: completion and destruction events above the opening watermark show for the open site: the tier line
    /// after an upgrade for 2 s, the repair line after a repair, and the destroyed line until dismissed.
    /// </summary>
    [Fact]
    public void SiteFeedback_Events_FollowLifetimes()
    {
        var sites = new Sites();
        sites.Open(watermark: 5);
        sites.Open(watermark: 1);
        object upgrading = Site(id: Wall, tier: 2, health: 900, maximum: 900, order: "Upgrade", orderTier: 3,
                done: 1, total: 2);
        object done = Site(id: Wall, tier: 3, health: 1400, maximum: 1400);
        object[] old = [Event(id: 5, kind: "OrderCompleted", subject: Wall)];
        object[] events = [.. old, Event(id: 6, kind: "OrderCompleted", subject: Wall),
            Event(id: 7, kind: "OrderCompleted", subject: Tower)];
        View(row: upgrading, events: old, sites: sites, now: 0).Feedback.ShouldBeNull();
        View(row: done, events: old, sites: sites, now: 500).Feedback.ShouldBeNull();
        View(row: done, events: events, sites: sites, now: 1000).Feedback.ShouldBe(
                expected: "Wall tier 3 complete. Full health restored.");
        View(row: done, events: events, sites: sites, now: 2999).FeedbackId.ShouldBe(expected: "camp.success.tier");
        View(row: done, events: events, sites: sites, now: 3000).Feedback.ShouldBeNull();
        var repairs = new Sites();
        repairs.Open(watermark: 0);
        _ = View(row: Repairing(health: 1300), sites: repairs, now: 0);
        View(row: Site(id: Wall, tier: 2, health: 1400, maximum: 1400), sites: repairs, now: 100,
                events: [Event(id: 1, kind: "OrderCompleted", subject: Wall)]).Feedback.ShouldBe(
                        expected: "Repair complete. Full health.");
        var ended = new Sites();
        ended.Open(watermark: 0);
        object[] destroyed = [Event(id: 2, kind: "OrderEnded", subject: Wall)];
        object ruin = Site(id: Wall, tier: 1, state: "Destroyed", health: 0, maximum: 250);
        View(row: ruin, events: destroyed, sites: ended, now: 0).Feedback.ShouldBe(
                expected: "Destroyed. The paid order ended without a refund.");
        View(row: ruin, events: destroyed, sites: ended, now: 60_000).FeedbackId.ShouldBe(
                expected: "camp.error.destroyed");
        ended.Dismiss();
        View(row: ruin, events: destroyed, sites: ended, now: 60_000).Feedback.ShouldBeNull();
        sites.Reset();
        sites.Open(watermark: 6);
        View(row: done, events: events, sites: sites, now: 0).Feedback.ShouldBeNull();
    }

    /// <summary>
    /// D-23: every row the model formats resolves in TXT-01 and TXT-02, the nine tier names resolve, and the worker
    /// maximum and highest tier match the packaged configuration.
    /// </summary>
    [Fact]
    public void SiteCopy_PanelRows_ResolveInBothCatalogs()
    {
        CampTabTests.Resolves(ids: [.. Sites.CopyIds, .. CampBuildingLines.CopyIds]);
        FoundationCampCopy copy = CampTabTests.English();
        foreach (string kind in new[] { "main", "wall", "tower" })
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                copy.Text(id: "structure." + kind + "-" + tier + ".name").ShouldNotBeNullOrWhiteSpace();
            }
        }

        using var jobs = JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config/jobs.json")));
        jobs.RootElement.GetProperty(propertyName: "work").GetProperty(propertyName: "maximumWorkers").GetInt32()
                .ShouldBe(expected: Sites.MaximumWorkers);
        Sites.HighestTier.ShouldBe(expected: 3);
        new[] { Model.SiteHintCopy, Model.SiteCaptureCopy, Model.SiteAccessCopy, Model.SiteCloseCopy,
            Model.OrderPendingCopy }.ShouldAllBe(elementPredicate: id => Sites.CopyIds.Contains(item: id,
                    equalityComparer: StringComparer.Ordinal));
    }

    /// <summary>
    /// T-07-118: malformed Sites rows and order rows fail closed with CAMP_SITE_ROW, an InsufficientMoney block
    /// without the status scope with CAMP_SITE_SCOPE, and bar fractions stay within 0..1.
    /// </summary>
    [Fact]
    public void SiteRows_MalformedWire_FailsClosed()
    {
        foreach ((string Field, string Value)[] overrides in new (string, string)[][]
        {
            [("Kind", "\"Gate\"")], [("State", "\"Ruined\"")], [("Order", "\"Paint\"")], [("Waiting", "\"Rain\"")],
            [("Tier", "4")], [("Health", "-1")], [("Health", "1e400")], [("Maximum", "0")],
            [("WorkDone", "5"), ("WorkTotal", "4")], [("WorkTotal", "0")], [("State", "\"Destroyed\""), ("Tier", "0")],
            [("X", "\"far\"")], [("Order", "\"Upgrade\""), ("WorkDone", "0"), ("WorkTotal", "4")],
        })
        {
            string label = string.Join(separator: ",", values: overrides.Select(selector: item => item.Field));
            Should.Throw<InvalidDataException>(actual: () => Sites.Sites(world: RawWorld(rows: [Raw(
                    overrides: overrides)]))).Message.ShouldStartWith(expected: "CAMP_SITE_ROW", customMessage: label);
        }

        Sites.Sites(world: RawWorld(rows: [Raw(overrides: [])])).Length.ShouldBe(expected: 1);
        string valid = Raw(overrides: []);
        Should.Throw<InvalidDataException>(actual: () => Sites.Sites(world: RawWorld(rows: [valid, valid])))
                .Message.ShouldStartWith(expected: "CAMP_SITE_ROW");
        object site = Site(id: Wall, tier: 2, health: 700, maximum: 900);
        foreach (object row in new[]
        {
            new { Kind = "camp-upgrade", TargetId = (object?)5, Price = (int?)130, Status = "Accepted" },
            new { Kind = "camp-repair", TargetId = (object?)Wall, Price = (int?)null, Status = "Accepted" },
            new { Kind = "camp-upgrade", TargetId = (object?)Wall, Price = (int?)null, Status = "Accepted" },
            new { Kind = "camp-upgrade", TargetId = (object?)Wall, Price = (int?)-1, Status = "Accepted" },
        })
        {
            Should.Throw<InvalidDataException>(actual: () => Sites.Offers(readback: Seeded(sites: [site],
                    rows: [row]), epoch: BaseEpoch())).Message.ShouldStartWith(expected: "CAMP_SITE_ROW");
        }

        FoundationRunReadback broke = Without(readback: Seeded(sites: [site], rows: [Row(kind: "camp-upgrade",
                target: Wall, price: 130, status: "InsufficientMoney")]), scope: "status");
        Should.Throw<InvalidDataException>(actual: () => new Sites().Build(copy: CampTabTests.English(),
                readback: broke, epoch: BaseEpoch(), survivor: Owner, generation: BaseEpoch(), site: Wall,
                result: null, inFlight: null, now: 0)).Message.ShouldStartWith(expected: "CAMP_SITE_SCOPE");
        CampOrderView over = View(row: Site(id: Wall, tier: 2, health: 1500, maximum: 1400, order: "Repair",
                orderTier: 2, done: 0));
        (over.HealthFraction, over.Work.Fraction).ShouldBe(expected: (1d, 1d));
    }

    /// <summary>
    /// UA-4 and the UI-SPEC main-tab table at 1280x720: the site panel frame, header, selector, body and feedback
    /// line, and the Main building columns, blocks, empty body and feedback line.
    /// </summary>
    [Fact]
    public void SiteGeometry_ReferenceCanvas_MatchesUiSpec()
    {
        Rect frame = Sites.SiteFrame(bounds: new Rect(x: 24, y: 112, width: 1232, height: 528));
        frame.ShouldBe(expected: new Rect(x: 808, y: 112, width: 448, height: 528));
        (frame.Y + frame.Height).ShouldBe(expected: 640);
        (648 - (frame.Y + frame.Height)).ShouldBe(expected: 8);
        Sites.SiteHeader(frameWidth: 448, closeWidth: 124).ShouldBe(expected: (316f, 308f));
        foreach ((float width, float close) in new[] { (-1f, 124f), (448f, -1f), (float.NaN, 124f),
            (448f, float.PositiveInfinity) })
        {
            Should.Throw<ArgumentOutOfRangeException>(actual: () => Sites.SiteHeader(frameWidth: width,
                    closeWidth: close));
        }

        Sites.SiteSelector.ShouldBe(expected: new Rect(x: 16, y: 52, width: 416, height: 48));
        Sites.SiteBody(selector: true).ShouldBe(expected: new Rect(x: 16, y: 108, width: 416, height: 348));
        Sites.SiteBody(selector: false).ShouldBe(expected: new Rect(x: 16, y: 52, width: 416, height: 404));
        Sites.SiteFeedback.ShouldBe(expected: new Rect(x: 16, y: 464, width: 416, height: 48));
        (Sites.SiteFeedback.Y + Sites.SiteFeedback.Height).ShouldBe(expected: 512);
        Sites.MainStatus.ShouldBe(expected: new Rect(x: 16, y: 0, width: 584, height: 464));
        Sites.MainOrders.ShouldBe(expected: new Rect(x: 616, y: 0, width: 600, height: 464));
        new[] { Sites.BlockTop(index: 0), Sites.BlockTop(index: 1), Sites.BlockTop(index: 2) }.ShouldBe(
                expected: [44, 156, 268]);
        Should.Throw<ArgumentOutOfRangeException>(actual: () => Sites.BlockTop(index: 3));
        Should.Throw<ArgumentOutOfRangeException>(actual: () => Sites.BlockTop(index: -1));
        (Sites.BlockTop(index: 2) + 52 + 48).ShouldBeLessThanOrEqualTo(expected: 368);
        Sites.MainEmpty.ShouldBe(expected: new Rect(x: 0, y: 44, width: 600, height: 48));
        Sites.MainFeedback.ShouldBe(expected: new Rect(x: 0, y: 416, width: 600, height: 48));
    }

    /// <summary>
    /// A real production start: the main building's Sites row reads tier 1 with its name, full health, six
    /// places, nobody inside by day, unlimited stash pages and no paid work order.
    /// </summary>
    [Fact]
    public void MainStatus_ProductionStart_ShowsTierHealthAndBenefits()
    {
        (FoundationCoordinator solo, long epoch) = Ordinary();
        FoundationRunReadback readback = solo.ReadRunRender().ShouldNotBeNull();
        string main = Sites.MainId(world: readback.World).ShouldNotBeNull();
        main.ShouldBe(expected: "main");
        CampOrderView view = new Sites().Build(copy: CampTabTests.English(), readback: readback, epoch: epoch,
                survivor: Owner, generation: epoch, site: main, result: null, inFlight: null, now: 0);
        (view.Title, view.TierLine, view.HealthLine, view.HealthFraction).ShouldBe(expected: ("Main building",
                "Main building · Tier 1 · Campfire and boxes", "Health 600 / 600", 1d));
        view.Benefits.ShouldBe(expected: ["Places 6", "People inside 0", "Stash pages: unlimited"]);
        (view.Work.Line, view.Work.Fraction, view.Work.Workers).ShouldBe(expected: ("No paid work order.", null,
                null));
        Sites.MainId(world: null).ShouldBeNull();
    }

    /// <summary>
    /// UA-6: on host and solo the site reach sentence replaces the stash sentence and the rest sentence follows
    /// unchanged; without a reach the delivered stash sentence stays.
    /// </summary>
    [Fact]
    public void SiteHint_HostAwayFromMain_ReplacesStashSentence()
    {
        (FoundationCoordinator solo, long _) = Ordinary();
        string hint = HudCopy.World(place: solo.LocalWorld, copy: CampTabTests.English(), instructions: "I",
                reach: "Tower 1 (left) in reach (E).");
        hint.ShouldBe(expected: "I\nTower 1 (left) in reach (E). Safe to rest.");
        HudCopy.World(place: solo.LocalWorld, copy: CampTabTests.English(), instructions: "I").ShouldBe(
                expected: "I\nShared stash out of reach. Safe to rest.");
        CampTabTests.English().Format(id: Model.SiteHintCopy, arguments: [CampCopyArgument.Label(
                name: "site", value: "Tower 1 (left)")]).ShouldBe(expected: "Tower 1 (left) in reach (E).");
    }

    private const string Owner = "survivor-01";
    private const string Tower = "left.tower.1";
    private const string Wall = "left.wall.1";
    private const string Barracks = "left.barracks.1";
    private const string Sawmill = "right.sawmill.1";
    private const string Workshop = "right.workshop.1";
    private const string Repair = "Fixed fee, paid once. Workers repair to full health, including new damage, at no"
            + " extra charge.";

    private static readonly Lazy<FoundationRunReadback> _base = new(valueFactory: BaseReadback);
    private static readonly Lazy<FoundationCampCopy> _english = new(valueFactory: CampTabTests.English);

    /// <summary>Starts an ordinary solo coordinator with its camp scope requested.</summary>
    private static (FoundationCoordinator solo, long epoch) Ordinary()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource);
        solo.Update(elapsedMilliseconds: 0);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        return (solo, solo.LocalRunControl.ShouldNotBeNull().generation);
    }

    /// <summary>A real solo readback whose survivor carries 12 money: the seeded readbacks' status scope.</summary>
    private static FoundationRunReadback BaseReadback()
    {
        (FoundationCoordinator solo, long _) = Ordinary();
        _ = CampSaleTests.Carry(session: SurvivorsPublicationTests.Session(coordinator: solo), definitionId: "IT-01",
                quantity: 12);
        solo.Update(elapsedMilliseconds: 0);
        return solo.ReadRunRender().ShouldNotBeNull();
    }

    private static bool Same(string? left, string? right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    private static long BaseEpoch()
    {
        return _base.Value.Views["status"].Epoch;
    }

    /// <summary>Walks the survivor left in 100 ms steps until the site is in reach, then stops.</summary>
    private static FoundationRunReadback Walk(FoundationCoordinator coordinator, long epoch, string site)
    {
        for (int step = 0; step < 300; step++)
        {
            coordinator.SubmitRunMotion(direction: -1, sprint: false, jump: false).ShouldBeTrue();
            coordinator.Update(elapsedMilliseconds: 100);
            if (Sites.InReach(readback: coordinator.ReadRunRender(), epoch: epoch, survivor: Owner) is { } reach
                    && reach.Contains(item: site, equalityComparer: StringComparer.Ordinal))
            {
                coordinator.SubmitRunMotion(direction: 0, sprint: false, jump: false).ShouldBeTrue();
                coordinator.Update(elapsedMilliseconds: 0);
                return coordinator.ReadRunRender().ShouldNotBeNull();
            }
        }

        throw new ShouldAssertException(message: "The survivor never reached " + site + ".");
    }

    /// <summary>Walks a guest's survivor left through the host until its own camp scope lists the tower.</summary>
    private static FoundationRunReadback GuestWalk(SurvivorsPublicationTests.Room room, FoundationCoordinator guest,
            string survivor, long epoch)
    {
        for (int step = 0; step < 300; step++)
        {
            guest.SubmitRunMotion(direction: -1, sprint: false, jump: false).ShouldBeTrue();
            room.Exchange(sender: 2, guest: guest, elapsed: 100);
            if (Sites.InReach(readback: guest.ReadRunRender(), epoch: epoch, survivor: survivor) is { } reach
                    && reach.Contains(item: Tower, equalityComparer: StringComparer.Ordinal))
            {
                guest.SubmitRunMotion(direction: 0, sprint: false, jump: false).ShouldBeTrue();
                room.Exchange(sender: 2, guest: guest);
                return guest.ReadRunRender().ShouldNotBeNull();
            }
        }

        throw new ShouldAssertException(message: "The guest never reached " + Tower + ".");
    }

    /// <summary>Feeds a model the readback's main-building signal and in-reach list for the epoch.</summary>
    private static CampWindowClosing Observe(Model model, FoundationRunReadback readback, long epoch)
    {
        _ = model.Observe(signal: Model.Read(readback: readback, epoch: epoch), epoch: epoch, connected: true);
        return model.SiteState.ObserveSites(sites: Sites.InReach(readback: readback, epoch: epoch, survivor: Owner),
                cleared: false, epoch: epoch, connected: true);
    }

    /// <summary>Opens a model with a seeded signal and in-reach list, optionally with the site panel shown.</summary>
    private static Model Panel(long epoch, ImmutableArray<string> sites, bool atMainBuilding, bool show)
    {
        var model = new Model();
        _ = model.Observe(signal: new CampWindowSignal(epoch: epoch, atMainBuilding: atMainBuilding), epoch: epoch,
                connected: true);
        _ = model.SiteState.ObserveSites(sites: sites, cleared: false, epoch: epoch, connected: true);
        if (show)
        {
            model.SiteState.ShowSite(epoch: epoch).ShouldBeTrue();
        }

        return model;
    }

    private static CampOrderView Build(Sites sites, FoundationCampCopy copy, FoundationRunReadback readback, long epoch,
            Model model, long now)
    {
        return sites.Build(copy: copy, readback: readback, epoch: epoch, survivor: Owner, generation: epoch,
                site: model.Site.ShouldNotBeNull(), result: model.Requests.Result(tab: CampWindowTab.Main, now: now),
                inFlight: model.InFlight, now: now);
    }

    /// <summary>Checks the tracer's frame view: the paid progress, no block, and the panel kept open.</summary>
    private static void Frame(FoundationCampCopy copy, Sites sites, FoundationRunReadback readback, long epoch,
            Model model)
    {
        CampOrderView frame = Build(sites: sites, copy: copy, readback: readback, epoch: epoch, model: model,
                now: 5000);
        CampOrderSite row = Sites.Sites(world: readback.World).Single(predicate: site => Same(left: site.Id,
                right: Tower));
        (frame.StateLine, frame.TierLine, frame.HealthLine, frame.HealthFraction).ShouldBe(expected: (
                copy.Text(id: "camp.site.frame"), null, "Health 75 / 300", 0.25));
        (frame.Work.Line, frame.Work.Fraction).ShouldBe(expected: ("Paid construction · 0 / 30 worker-seconds", 0d));
        frame.Work.Workers.ShouldBe(expected: "Workers " + row.Workers + " / 3");
        (frame.Orders.IsEmpty, frame.Benefits.IsEmpty).ShouldBe(expected: (true, true));
        Sites.InReach(readback: readback, epoch: epoch, survivor: Owner).ShouldNotBeNull().ShouldContain(
                elementPredicate: id => Same(left: id, right: Tower));
        Observe(model: model, readback: readback, epoch: epoch).ShouldBe(expected: CampWindowClosing.None);
        model.Site.ShouldBe(expected: Tower);
    }

    private static long Money(FoundationRunReadback readback, long epoch)
    {
        return FoundationHudState.Read(view: readback.Views["status"], survivor: Owner, generation: epoch)
                .ShouldNotBeNull().Money;
    }

    private static ImmutableArray<(string Kind, string? Subject)> Events(FoundationRunReadback readback, long above)
    {
        return [.. readback.World.ShouldNotBeNull().GetProperty(propertyName: "CampEvents").EnumerateArray()
                .Where(predicate: row => row.GetProperty(propertyName: "Id").GetInt64() > above)
                .Select(selector: row => (row.GetProperty(propertyName: "Kind").GetString().ShouldNotBeNull(),
                        row.GetProperty(propertyName: "Subject").GetString()))];
    }

    private static long Elapsed(FoundationRunReadback readback)
    {
        return readback.World.ShouldNotBeNull().GetProperty(propertyName: "Elapsed").GetInt64();
    }

    private static ImmutableArray<string> Reach(FoundationRunReadback readback)
    {
        return Sites.InReach(readback: readback, epoch: BaseEpoch(), survivor: Owner).ShouldNotBeNull();
    }

    /// <summary>Gets the seeded in-reach list with the given site open in the panel.</summary>
    private static ImmutableArray<string> Held(FoundationRunReadback readback, string open)
    {
        return Sites.InReach(readback: readback, epoch: BaseEpoch(), survivor: Owner, open: open).ShouldNotBeNull();
    }

    /// <summary>Feeds a model a guest readback's signal and in-reach list with its open site.</summary>
    private static CampWindowClosing GuestObserve(Model model, FoundationRunReadback readback, long epoch,
            string survivor)
    {
        _ = model.Observe(signal: Model.Read(readback: readback, epoch: epoch), epoch: epoch, connected: true);
        return model.SiteState.ObserveSites(sites: Sites.InReach(readback: readback, epoch: epoch, survivor: survivor,
                open: model.Site), cleared: false, epoch: epoch, connected: true);
    }

    /// <summary>Gets the survivor's X from the public Actors rows.</summary>
    private static decimal PublicX(JsonElement? world, string survivor)
    {
        return world.ShouldNotBeNull().GetProperty(propertyName: "Actors").EnumerateArray().Single(
                predicate: actor => Same(left: actor.GetProperty(propertyName: "Id").GetString(), right: survivor))
                .GetProperty(propertyName: "X").GetDecimal();
    }

    private static CampWindowTerms Build(string site)
    {
        return new CampWindowTerms(kind: "camp-build", request: JsonSerializer.SerializeToElement(value: new
        {
            Site = site,
            Price = 20,
        }), subject: site, quantity: 1, price: 20);
    }

    /// <summary>Builds one public Sites row with 07-05's exact field names.</summary>
    private static object Site(string id, string kind = "Wall", string side = "Left", long x = -25_000, int tier = 1,
            string state = "Completed", double? health = null, double? maximum = null, string? order = null,
            int? orderTier = null, double? done = null, double? total = null, int workers = 0, string? waiting = null)
    {
        return new
        {
            Id = id,
            Kind = kind,
            Side = side,
            X = x,
            Tier = tier,
            State = state,
            Health = health,
            Maximum = maximum,
            Order = order,
            OrderTier = orderTier,
            WorkDone = done,
            WorkTotal = total,
            Workers = workers,
            Waiting = waiting,
        };
    }

    /// <summary>Builds one private camp-scope eligibility row with 07-05's exact field names.</summary>
    private static object Row(string kind, string? target, int? price, string status)
    {
        return new { Kind = kind, TargetId = target, Price = price, Status = status };
    }

    /// <summary>
    /// Builds a seeded readback: a public world with the given Sites, Works, Guards and CampEvents rows and the local
    /// actor, and a camp scope of the base status epoch with the given rows, beside the base solo status scope.
    /// </summary>
    private static FoundationRunReadback Seeded(object[] sites, object[] rows, decimal? actorX = null,
            decimal actorY = 0, object[]? guards = null, object[]? events = null, object[]? works = null)
    {
        FoundationRunReadback baseline = _base.Value;
        object[] actors = actorX is { } x ? [new { Id = Owner, X = x, Y = actorY }] : [];
        JsonElement world = JsonSerializer.SerializeToElement(value: new
        {
            Ground = 0L,
            Actors = actors,
            Sites = sites,
            Works = works ?? [],
            Guards = guards ?? [],
            CampEvents = events ?? [],
        });
        JsonElement header = JsonSerializer.SerializeToElement(value: new
        {
            AtMainBuilding = false,
            StashMoney = 0,
            Foods = Array.Empty<object>(),
            Tools = CampPeopleFixture.Tools(),
            Population = 1,
            PopulationCap = 6,
        });
        var camp = new FoundationRunView(revision: 1, epoch: BaseEpoch(), token: 0, header: header,
                rows: [.. rows.Select(selector: row => JsonSerializer.SerializeToElement(value: row))]);
        return new FoundationRunReadback(roster: baseline.Roster, world: world,
                views: baseline.Views.SetItem(key: Model.CampScope, value: camp), feedback: null);
    }

    /// <summary>Builds one site's view over a seeded readback holding only that Sites row.</summary>
    private static CampOrderView View(object row, object[]? rows = null, string? site = null, object[]? guards = null,
            object[]? events = null, object[]? works = null, CampWindowSubmission? inFlight = null,
            CampWindowOutcome? result = null, long now = 0, Sites? sites = null)
    {
        string id = site ?? JsonSerializer.SerializeToElement(value: row).GetProperty(propertyName: "Id").GetString()
                .ShouldNotBeNull();
        FoundationRunReadback readback = Seeded(sites: [row], rows: rows ?? [], guards: guards, events: events,
                works: works);
        return (sites ?? new Sites()).Build(copy: _english.Value, readback: readback, epoch: BaseEpoch(),
                survivor: Owner, generation: BaseEpoch(), site: id, result: result, inFlight: inFlight, now: now);
    }

    /// <summary>Gets the one block a single row gives: its text, enabled flag and note.</summary>
    private static (string Text, bool Enabled, string? Note) Block(object row, string kind, int price, string status)
    {
        string id = JsonSerializer.SerializeToElement(value: row).GetProperty(propertyName: "Id").GetString()
                .ShouldNotBeNull();
        CampOrderBlock block = View(row: row, rows: [Row(kind: kind, target: id, price: price, status: status)])
                .Orders.ShouldHaveSingleItem();
        return (block.Text, block.Enabled, block.Note);
    }

    private static object MainRow(int tier, double health)
    {
        return Site(id: "main", kind: "Main", side: "Center", x: 0, tier: tier, health: health, maximum: health);
    }

    /// <summary>Builds the public Works row of the main building: its places and the people inside.</summary>
    private static object MainWorks(int places, int inside)
    {
        return new
        {
            Id = "main",
            Inside = inside,
            Places = places,
            Alarm = false,
            Workers = (int?)null,
            WorkerLimit = (int?)null,
            Working = (bool?)null,
            Wood = (int?)null,
            WoodLimit = (int?)null,
            Queue = (string[]?)null,
            QueueMoves = (int?)null,
            Products = (string[]?)null,
            Progress = (int?)null,
            StashWood = (int?)null,
            Waiting = (string?)null,
        };
    }

    /// <summary>A tier-2 wall of maximum 1400 under a paid repair at the given health.</summary>
    private static object Repairing(double health)
    {
        return Site(id: Wall, tier: 2, health: health, maximum: 1400, order: "Repair", orderTier: 2, done: 0);
    }

    private static object Guard(string id, string? structure)
    {
        return new { Id = id, StructureId = structure, TargetId = (string?)null };
    }

    private static object Event(long id, string kind, string subject)
    {
        return new { Id = id, Kind = kind, At = 0L, Subject = subject };
    }

    private static CampWindowTerms Terms(string kind, string site, int price)
    {
        return new CampWindowTerms(kind: kind, request: JsonSerializer.SerializeToElement(value: new
        {
            Site = site,
            Price = price,
        }), subject: site, quantity: 1, price: price);
    }

    /// <summary>Writes a valid completed tier-2 wall row as raw JSON with some fields replaced verbatim.</summary>
    private static string Raw((string Field, string Value)[] overrides)
    {
        (string, string)[] valid =
        [
            ("Id", "\"left.wall.1\""), ("Kind", "\"Wall\""), ("Side", "\"Left\""), ("X", "-25000"), ("Tier", "2"),
            ("State", "\"Completed\""), ("Health", "700"), ("Maximum", "900"), ("Order", "null"),
            ("OrderTier", "null"), ("WorkDone", "null"), ("WorkTotal", "null"), ("Workers", "0"), ("Waiting", "null"),
        ];
        var fields = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach ((string field, string value) in valid.Concat(second: overrides))
        {
            fields[field] = value;
        }

        return "{" + string.Join(separator: ",", values: fields.Select(selector: pair => "\"" + pair.Key + "\":"
                + pair.Value)) + "}";
    }

    private static JsonElement RawWorld(string[] rows)
    {
        using var document = JsonDocument.Parse(json: "{\"Sites\":[" + string.Join(separator: ",", values: rows)
                + "]}");
        return document.RootElement.Clone();
    }

    private static FoundationRunReadback Without(FoundationRunReadback readback, string scope)
    {
        return new FoundationRunReadback(roster: readback.Roster, world: readback.World,
                views: readback.Views.Remove(key: scope), feedback: readback.Feedback);
    }
}
