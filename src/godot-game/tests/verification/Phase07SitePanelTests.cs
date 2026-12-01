using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation;
using Shouldly;
using Xunit;
using Command = KingdomZombies.Foundation.FoundationInput.WorkspaceCommand;
using Model = KingdomZombies.Foundation.FoundationCampInteraction;
using Sites = KingdomZombies.Foundation.FoundationCampSites;

namespace KingdomZombies.Phase1.Tests;

/// <summary>
/// Proves the engine-free Main building and site panel models (B-12): site reach from the camp scope and the frame
/// rule, the UA-3 E route, the panel's closing and Escape rules, the shared request tracker, every status, work,
/// order and feedback line, the fail-closed readers and the UI-SPEC geometry, against real coordinators and seeded
/// readbacks with 07-05's field names.
/// </summary>
[Trait("Tier", "1")]
public sealed class Phase07SitePanelTests
{
    /// <summary>
    /// Tracer: a real solo coordinator walks into the reach of left.tower.1, E opens the site panel on it, and the host
    /// accepts a camp-build of exactly the visible 40 money once; the frame's paid progress then shows in the panel.
    /// </summary>
    [Fact]
    public void SiteTracer_TowerSite_BuildsVisibleOrderOnce()
    {
        FoundationCampCopy copy = Phase07CampTabTests.English();
        (FoundationCoordinator solo, long epoch) = Ordinary();
        FoundationRunReadback start = solo.ReadRunRender().ShouldNotBeNull();
        Sites.InReach(readback: start, epoch: epoch, survivor: Owner).ShouldNotBeNull().ShouldBeEmpty();
        var model = new Model();
        Observe(model: model, readback: start, epoch: epoch).ShouldBe(expected: Model.Closing.None);
        model.Current.ShouldNotBeNull().AtMainBuilding.ShouldBeFalse();
        model.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.None);
        model.Decide(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: Model.Route.Delegate);
        _ = Phase07SaleTests.Carry(session: Phase06PublicationTests.Session(coordinator: solo), definitionId: "IT-01",
                quantity: 40);
        FoundationRunReadback near = Walk(coordinator: solo, epoch: epoch, site: Tower);
        Sites.InReach(readback: near, epoch: epoch, survivor: Owner).ShouldBe(expected: [Tower]);
        Observe(model: model, readback: near, epoch: epoch).ShouldBe(expected: Model.Closing.None);
        model.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.Open);
        model.ShowSite(epoch: epoch).ShouldBeTrue();
        (model.Site, model.Accepts(tab: Model.Tab.Main)).ShouldBe(expected: (Tower, true));
        var sites = new Sites();
        sites.Open(watermark: FoundationCampRoster.LastEvent(world: near.World));
        Sites.View before = Build(sites: sites, copy: copy, readback: near, epoch: epoch, model: model, now: 1000);
        (before.Title, before.Work.Line).ShouldBe(expected: ("Tower 1 (left)", "No paid work order."));
        before.Orders.Select(selector: block => (block.Text, block.Enabled)).ShouldBe(
                expected: [("Build Tower · 40 money", true)]);
        long money = Money(readback: near, epoch: epoch);
        long watermark = FoundationCampRoster.LastEvent(world: near.World);
        Model.Terms terms = Sites.Order(view: before, kind: "camp-build").ShouldNotBeNull();
        terms.Kind.ShouldBe(expected: "camp-build");
        terms.Request.GetRawText().ShouldBe(expected: """{"Site":"left.tower.1","Price":40}""");
        Model.Outcome outcome = model.Track(tab: Model.Tab.Main, terms: terms, receipt: solo.SubmitRunAction(
                kind: terms.Kind, request: terms.Request), watermark: watermark, now: 1000).ShouldNotBeNull();
        (outcome.Accepted, model.InFlight).ShouldBe(expected: (true, null));
        Build(sites: sites, copy: copy, readback: near, epoch: epoch, model: model, now: 2999).Feedback.ShouldBe(
                expected: "Order placed. Unassigned workers start when it is safe.");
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
    /// UA-3: the main building comes first, then a site in reach, then the delivered Phase 6 nearby route; the open
    /// panel answers every command, so the camp window never opens over it.
    /// </summary>
    [Fact]
    public void SiteRoute_Priority_MainThenSiteThenNearby()
    {
        Model main = Panel(epoch: 5, sites: [Wall], atMainBuilding: true, show: false);
        main.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.None);
        main.Decide(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: Model.Route.Open);
        Model away = Panel(epoch: 5, sites: [Wall], atMainBuilding: false, show: false);
        away.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.Open);
        away.DecideSite(command: Command.Interact, workspaceOpen: true).ShouldBe(expected: Model.SiteRoute.None);
        away.DecideSite(command: Command.Inventory, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.None);
        away.DecideSite(command: Command.Escape, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.None);
        Panel(epoch: 5, sites: [], atMainBuilding: false, show: false).DecideSite(command: Command.Interact,
                workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.None);
        Model window = Panel(epoch: 5, sites: [Wall], atMainBuilding: false, show: false);
        window.Show(epoch: 5);
        window.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.None);
        window.ShowSite(epoch: 5).ShouldBeFalse();
        var spectator = new Model();
        _ = spectator.Observe(signal: null, epoch: 0, connected: true);
        _ = spectator.ObserveSites(sites: null, cleared: false, epoch: 0, connected: true);
        spectator.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(
                expected: Model.SiteRoute.None);
        spectator.ShowSite(epoch: 0).ShouldBeFalse();
        Model open = Panel(epoch: 5, sites: [Wall], atMainBuilding: false, show: true);
        open.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.Consume);
        open.DecideSite(command: Command.Inventory, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.Close);
        open.DecideSite(command: Command.Escape, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.Escape);
        Enum.GetValues<Command>().ShouldAllBe(elementPredicate: command => open.DecideSite(command: command,
                workspaceOpen: false) != Model.SiteRoute.None);
        _ = open.Observe(signal: new Model.Signal(epoch: 5, atMainBuilding: true), epoch: 5, connected: true);
        open.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: Model.SiteRoute.Consume);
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
        model.ObserveSites(sites: [Tower, Wall], cleared: false, epoch: 7, connected: true).ShouldBe(
                expected: Model.Closing.None);
        model.ObserveSites(sites: [Tower], cleared: false, epoch: 7, connected: true).ShouldBe(
                expected: Model.Closing.AccessLost);
        Model.SiteAccessCopy.ShouldBe(expected: "camp.access.site");
        Panel(epoch: 7, sites: [Wall], atMainBuilding: false, show: true).ObserveSites(sites: [], cleared: true,
                epoch: 7, connected: true).ShouldBe(expected: Model.Closing.Silent);
        foreach ((long epoch, bool connected) in new[] { (8L, true), (0L, true), (7L, false) })
        {
            Panel(epoch: 7, sites: [Wall], atMainBuilding: false, show: true).ObserveSites(sites: [Wall],
                    cleared: false, epoch: epoch, connected: connected).ShouldBe(expected: Model.Closing.Silent);
        }

        Model waiting = Panel(epoch: 7, sites: [Wall], atMainBuilding: false, show: true);
        waiting.ObserveSites(sites: null, cleared: false, epoch: 7, connected: true).ShouldBe(
                expected: Model.Closing.None);
        (waiting.Site, waiting.SitePending, waiting.Accepts(tab: Model.Tab.Main)).ShouldBe(
                expected: (Wall, true, false));
        waiting.ObserveSites(sites: [Wall], cleared: false, epoch: 7, connected: true).ShouldBe(
                expected: Model.Closing.None);
        (waiting.SitePending, waiting.Accepts(tab: Model.Tab.Main)).ShouldBe(expected: (false, true));
        new[] { Model.Tab.Stash, Model.Tab.People, Model.Tab.Food }.ShouldAllBe(
                elementPredicate: tab => !waiting.Accepts(tab: tab));
        Model.Terms terms = Build(site: Wall);
        waiting.Track(tab: Model.Tab.Main, terms: terms, receipt: (3, "Pending"), watermark: 0, now: 10)
                .ShouldBeNull();
        waiting.Accepts(tab: Model.Tab.Main).ShouldBeFalse();
        _ = waiting.Resolve(feedback: (3, "OrderInProgress", false), now: 20).ShouldNotBeNull();
        waiting.Result(tab: Model.Tab.Main, now: 60_000).ShouldNotBeNull().Status.ShouldBe(
                expected: "OrderInProgress");
        waiting.ToggleSiteList();
        _ = waiting.Track(tab: Model.Tab.Main, terms: terms, receipt: (4, "Pending"), watermark: 0, now: 30);
        waiting.CloseSite();
        (waiting.Site, waiting.SiteList, waiting.SitePending, waiting.InFlight).ShouldBe(
                expected: (null, false, false, null));
        waiting.Result(tab: Model.Tab.Main, now: 60_000).ShouldBeNull();
        waiting.Accepts(tab: Model.Tab.Main).ShouldBeFalse();
    }

    /// <summary>
    /// E168 for the site panel: Escape leaves the site list first, then closes the panel; the selector switches the
    /// site; the HUD reason, the world hint and the observation follow the panel.
    /// </summary>
    [Fact]
    public void SitePanel_Escape_LeavesListThenCloses()
    {
        Model model = Panel(epoch: 9, sites: [Wall, Tower], atMainBuilding: false, show: true);
        model.SiteStep().ShouldBe(expected: Model.EscapeStep.CloseWindow);
        model.ToggleSiteList();
        model.SiteStep().ShouldBe(expected: Model.EscapeStep.LeaveList);
        model.ToggleSiteList();
        model.SiteStep().ShouldBe(expected: Model.EscapeStep.CloseWindow);
        model.ToggleSiteList();
        model.ChooseSite(id: Tower);
        (model.Site, model.SiteList).ShouldBe(expected: (Tower, false));
        Should.Throw<ArgumentOutOfRangeException>(actual: () => model.ChooseSite(id: "left.portal.1"));
        model.CaptureId.ShouldBe(expected: "camp.hud.close-site-first");
        model.ReachId.ShouldBeNull();
        model.ToggleSiteList();
        string json = JsonSerializer.Serialize(value: model.Snapshot());
        json.ShouldEndWith(expected: "\"Feedback\":null,\"Site\":\"left.tower.1\",\"SiteList\":true,"
                + "\"Reach\":[\"left.wall.1\",\"left.tower.1\"]}");
        model.CloseSite();
        (model.CaptureId, model.ReachId).ShouldBe(expected: (null, "camp.hint.site"));
        model.Snapshot().Site.ShouldBeNull();
        Panel(epoch: 9, sites: [Wall], atMainBuilding: true, show: false).ReachId.ShouldBe(expected: "camp.hint.main");
        Panel(epoch: 9, sites: [], atMainBuilding: false, show: false).ReachId.ShouldBeNull();
        Model window = Panel(epoch: 9, sites: [Wall], atMainBuilding: true, show: false);
        window.Show(epoch: 9);
        (window.ReachId, window.CaptureId).ShouldBe(expected: (null, "camp.hud.close-camp-first"));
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
        model.ShowSite(epoch: epoch).ShouldBeTrue();
        model.Site.ShouldBe(expected: Tower);
        long elapsed = Elapsed(readback: near);
        solo.Update(elapsedMilliseconds: 500);
        FoundationRunReadback later = solo.ReadRunRender().ShouldNotBeNull();
        Elapsed(readback: later).ShouldBe(expected: elapsed + 500);
        Observe(model: model, readback: later, epoch: epoch).ShouldBe(expected: Model.Closing.None);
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
        FoundationCampCopy copy = Phase07CampTabTests.English();
        var room = new Phase06PublicationTests.Room(read: Phase06LoadTests.Resource);
        FoundationCoordinator guest = room.Join(sender: 2);
        guest.RequestRunCamp(open: true).ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest);
        (string survivor, long epoch, long _) = guest.LocalRunControl.ShouldNotBeNull();
        _ = Phase07SaleTests.Carry(session: Phase06PublicationTests.Session(coordinator: room.Host),
                definitionId: "IT-01", quantity: 40, owner: survivor);
        FoundationRunReadback near = GuestWalk(room: room, guest: guest, survivor: survivor, epoch: epoch);
        var model = new Model();
        _ = model.Observe(signal: Model.Read(readback: near, epoch: epoch), epoch: epoch, connected: true);
        _ = model.ObserveSites(sites: Sites.InReach(readback: near, epoch: epoch, survivor: survivor), cleared: false,
                epoch: epoch, connected: true);
        model.ShowSite(epoch: epoch).ShouldBeTrue();
        model.Site.ShouldBe(expected: Tower);
        Sites.View view = new Sites().Build(copy: copy, readback: near, epoch: epoch, survivor: survivor,
                generation: epoch, site: Tower, result: null, inFlight: null, now: 0);
        Model.Terms terms = Sites.Order(view: view, kind: "camp-build").ShouldNotBeNull();
        model.Track(tab: Model.Tab.Main, terms: terms, receipt: guest.SubmitRunAction(kind: terms.Kind,
                request: terms.Request), watermark: 0, now: 10).ShouldBeNull();
        model.InFlight.ShouldNotBeNull().Terms.ShouldBe(expected: terms);
        model.Accepts(tab: Model.Tab.Main).ShouldBeFalse();
        room.Exchange(sender: 2, guest: guest);
        model.Resolve(feedback: guest.ReadRunRender().ShouldNotBeNull().Feedback, now: 20).ShouldNotBeNull()
                .Accepted.ShouldBeTrue();
        room.Exchange(sender: 2, guest: guest, elapsed: 100);
        Sites.Site frame = Sites.Sites(world: guest.ReadRunRender().ShouldNotBeNull().World).Single(
                predicate: site => Same(left: site.Id, right: Tower));
        (frame.State, frame.Health, frame.Maximum).ShouldBe(expected: ("Frame", 75d, 300d));
    }

    private const string Owner = "survivor-01";
    private const string Tower = "left.tower.1";
    private const string Wall = "left.wall.1";

    private static readonly Lazy<FoundationRunReadback> _base = new(valueFactory: BaseReadback);

    /// <summary>Starts an ordinary solo coordinator with its camp scope requested.</summary>
    private static (FoundationCoordinator solo, long epoch) Ordinary()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: Phase06LoadTests.Resource);
        solo.Update(elapsedMilliseconds: 0);
        solo.RequestRunCamp(open: true).ShouldBeTrue();
        solo.Update(elapsedMilliseconds: 0);
        return (solo, solo.LocalRunControl.ShouldNotBeNull().generation);
    }

    /// <summary>A real solo readback whose survivor carries 12 money: the seeded readbacks' status scope.</summary>
    private static FoundationRunReadback BaseReadback()
    {
        (FoundationCoordinator solo, long _) = Ordinary();
        _ = Phase07SaleTests.Carry(session: Phase06PublicationTests.Session(coordinator: solo), definitionId: "IT-01",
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
    private static FoundationRunReadback GuestWalk(Phase06PublicationTests.Room room, FoundationCoordinator guest,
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
    private static Model.Closing Observe(Model model, FoundationRunReadback readback, long epoch)
    {
        _ = model.Observe(signal: Model.Read(readback: readback, epoch: epoch), epoch: epoch, connected: true);
        return model.ObserveSites(sites: Sites.InReach(readback: readback, epoch: epoch, survivor: Owner),
                cleared: false, epoch: epoch, connected: true);
    }

    /// <summary>Opens a model with a seeded signal and in-reach list, optionally with the site panel shown.</summary>
    private static Model Panel(long epoch, ImmutableArray<string> sites, bool atMainBuilding, bool show)
    {
        var model = new Model();
        _ = model.Observe(signal: new Model.Signal(epoch: epoch, atMainBuilding: atMainBuilding), epoch: epoch,
                connected: true);
        _ = model.ObserveSites(sites: sites, cleared: false, epoch: epoch, connected: true);
        if (show)
        {
            model.ShowSite(epoch: epoch).ShouldBeTrue();
        }

        return model;
    }

    private static Sites.View Build(Sites sites, FoundationCampCopy copy, FoundationRunReadback readback, long epoch,
            Model model, long now)
    {
        return sites.Build(copy: copy, readback: readback, epoch: epoch, survivor: Owner, generation: epoch,
                site: model.Site.ShouldNotBeNull(), result: model.Result(tab: Model.Tab.Main, now: now),
                inFlight: model.InFlight, now: now);
    }

    /// <summary>Checks the tracer's frame view: the paid progress, no block, and the panel kept open.</summary>
    private static void Frame(FoundationCampCopy copy, Sites sites, FoundationRunReadback readback, long epoch,
            Model model)
    {
        Sites.View frame = Build(sites: sites, copy: copy, readback: readback, epoch: epoch, model: model, now: 5000);
        Sites.Site row = Sites.Sites(world: readback.World).Single(predicate: site => Same(left: site.Id,
                right: Tower));
        (frame.StateLine, frame.TierLine, frame.HealthLine, frame.HealthFraction).ShouldBe(expected: (
                copy.Text(id: "camp.site.frame"), null, "Health 75 / 300", 0.25));
        (frame.Work.Line, frame.Work.Fraction).ShouldBe(expected: ("Paid construction · 0 / 30 worker-seconds", 0d));
        frame.Work.Workers.ShouldBe(expected: "Workers " + row.Workers + " / 3");
        (frame.Orders.IsEmpty, frame.Benefits.IsEmpty).ShouldBe(expected: (true, true));
        Sites.InReach(readback: readback, epoch: epoch, survivor: Owner).ShouldNotBeNull().ShouldContain(
                elementPredicate: id => Same(left: id, right: Tower));
        Observe(model: model, readback: readback, epoch: epoch).ShouldBe(expected: Model.Closing.None);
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

    private static Model.Terms Build(string site)
    {
        return new Model.Terms(kind: "camp-build", request: JsonSerializer.SerializeToElement(value: new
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
    /// Builds a seeded readback: a public world with the given Sites, Guards and CampEvents rows and the local actor,
    /// and a camp scope of the base status epoch with the given rows, beside the base solo status scope.
    /// </summary>
    private static FoundationRunReadback Seeded(object[] sites, object[] rows, decimal? actorX = null,
            decimal actorY = 0, object[]? guards = null, object[]? events = null, long fireside = 8)
    {
        FoundationRunReadback baseline = _base.Value;
        object[] actors = actorX is { } x ? [new { Id = Owner, X = x, Y = actorY }] : [];
        JsonElement world = JsonSerializer.SerializeToElement(value: new
        {
            Ground = 0L,
            Actors = actors,
            Sites = sites,
            Guards = guards ?? [],
            CampEvents = events ?? [],
        });
        JsonElement header = JsonSerializer.SerializeToElement(value: new
        {
            AtMainBuilding = false,
            StashMoney = 0,
            Foods = Array.Empty<object>(),
            Fireside = 1,
            FiresideLimit = fireside,
            Population = 1,
            PopulationCap = 100,
        });
        var camp = new FoundationRunView(revision: 1, epoch: BaseEpoch(), token: 0, header: header,
                rows: [.. rows.Select(selector: row => JsonSerializer.SerializeToElement(value: row))]);
        return new FoundationRunReadback(roster: baseline.Roster, world: world,
                views: baseline.Views.SetItem(key: Model.CampScope, value: camp), feedback: null);
    }

    private static FoundationRunReadback Without(FoundationRunReadback readback, string scope)
    {
        return new FoundationRunReadback(roster: readback.Roster, world: readback.World,
                views: readback.Views.Remove(key: scope), feedback: readback.Feedback);
    }
}
