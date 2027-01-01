using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using Command = KingdomZombies.Foundation.InputWorkspaceCommand;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the packaged texts of the campaign: map, rally point, clock, outcomes and activities (D-10 to D-12). It also
/// proves who owns a key while a campaign screen is open, and what the campaign views get and report.
/// </summary>
[Trait("Tier", "1")]
public sealed partial class CampaignHudTests
{
    /// <summary>A squad of one is one warrior; every other number has the plural, in both catalogs.</summary>
    [Fact]
    public void CampaignRally_SquadOut_UsesTheSingularForOne()
    {
        FoundationCampCopy english = English();
        FoundationCampCopy expanded = Expanded();
        (long Count, string Expected)[] forms =
        [
            (0, "Squad out: 0 warriors"), (1, "Squad out: 1 warrior"), (2, "Squad out: 2 warriors"),
            (8, "Squad out: 8 warriors"),
        ];
        foreach ((long count, string expected) in forms)
        {
            var squad = CampCopyArgument.Integer(name: "count", value: count);
            english.Format(id: "campaign.rally.out", arguments: [squad]).ShouldBe(expected: expected);
            string longer = expanded.Format(id: "campaign.rally.out", arguments: [squad]);
            longer.ShouldStartWith(expected: expected);
            longer.Length.ShouldBeGreaterThanOrEqualTo(expected: expected.Length * 2);
        }
    }

    /// <summary>The game requires every row of the UI contract, and each renders its approved text.</summary>
    [Fact]
    public void CampaignCopy_EveryRow_RendersTheApprovedText()
    {
        FoundationCampCopy copy = English();
        (string Id, string Expected, CampCopyArgument[] Arguments)[] contract = Contract(copy: copy);
        string[] approved = [.. contract.Select(selector: row => row.Id).Order(comparer: StringComparer.Ordinal)];
        approved.Length.ShouldBe(expected: 63);
        FoundationCampCopy.RequiredIds.Where(predicate: IsCampaign).Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: approved);
        Rows(file: "en.json").Select(selector: Id).Where(predicate: IsCampaign)
                .Order(comparer: StringComparer.Ordinal).ShouldBe(expected: approved);
        foreach ((string id, string expected, CampCopyArgument[] arguments) in contract)
        {
            copy.Format(id: id, arguments: arguments).ShouldBe(expected: expected, customMessage: id);
        }
    }

    /// <summary>Six rows have a singular of their own; the ready count reads the same for every number.</summary>
    [Fact]
    public void CampaignCopy_CountRows_SelectZeroOneAndOther()
    {
        FoundationCampCopy copy = English();
        CampCopyArgument needed = Whole(name: "needed", value: 8);
        CampCopyArgument stationed = Whole(name: "stationed", value: 3);
        CampCopyArgument melee = Whole(name: "melee", value: 1);
        CampCopyArgument unarmed = Whole(name: "unarmed", value: 1);
        (string Id, CampCopyArgument[] Others, string One, string Other)[] rows =
        [
            ("campaign.rally.counts", [stationed], "Stationed 3 · Ready #", "Stationed 3 · Ready #"),
            ("campaign.rally.squad", [melee], "Squad: 1 melee · # archer", "Squad: 1 melee · # archers"),
            ("campaign.rally.squad-unarmed", [melee, unarmed], "Squad: 1 melee · # archer · 1 unarmed",
                "Squad: 1 melee · # archers · 1 unarmed"),
            ("campaign.rally.out", [], "Squad out: # warrior", "Squad out: # warriors"),
            ("campaign.rally.returning", [], "Returning · # warrior on the way", "Returning · # warriors on the way"),
            ("campaign.rally.recalled", [], "Squad recalled. # warrior is returning.",
                "Squad recalled. # warriors are returning."),
            ("campaign.rally.blocked.ready", [needed], "Only # of 8 warriors is ready.",
                "Only # of 8 warriors are ready."),
        ];
        foreach ((string id, CampCopyArgument[] others, string one, string other) in rows)
        {
            Counted(copy: copy, id: id, others: others, count: 0).ShouldBe(expected: other.Replace(oldValue: "#",
                    newValue: "0", comparisonType: StringComparison.Ordinal));
            Counted(copy: copy, id: id, others: others, count: 1).ShouldBe(expected: one.Replace(oldValue: "#",
                    newValue: "1", comparisonType: StringComparison.Ordinal));
            Counted(copy: copy, id: id, others: others, count: 2).ShouldBe(expected: other.Replace(oldValue: "#",
                    newValue: "2", comparisonType: StringComparison.Ordinal));
            Counted(copy: copy, id: id, others: others, count: 8).ShouldBe(expected: other.Replace(oldValue: "#",
                    newValue: "8", comparisonType: StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// The same IDs and values fill the English and the longer catalog, and a player name is inserted as it is (R21).
    /// </summary>
    [Fact]
    public void Phase08_E147_EveryCampaignRow_FitsBothCatalogsAndKeepsNames()
    {
        FoundationCampCopy english = English();
        FoundationCampCopy expanded = Expanded();
        foreach ((string id, string expected, CampCopyArgument[] arguments) in Contract(copy: english))
        {
            english.Format(id: id, arguments: arguments).ShouldBe(expected: expected, customMessage: id);
            string longer = expanded.Format(id: id, arguments: arguments);
            longer.ShouldStartWith(expected: expected, customMessage: id);
            longer.ShouldEndWith(expected: expected, customMessage: id);
            longer.Length.ShouldBeGreaterThanOrEqualTo(expected: expected.Length * 2, customMessage: id);
            longer.ShouldNotContain(expected: "{", customMessage: id);
        }

        foreach (string name in new[] { "Élodie", "İpek", "P{slot}", "{reason}" })
        {
            CampCopyArgument[] player = [Whole(name: "slot", value: 4), Label(name: "name", value: name)];
            english.Format(id: "campaign.map.player", arguments: player).ShouldBe(expected: "P4 · " + name);
            expanded.Format(id: "campaign.map.player", arguments: player).ShouldStartWith(expected: "P4 · " + name
                    + " — ");
        }
    }

    /// <summary>No campaign text tells of a retaliation, a defender wave, a zombie limit or a countdown.</summary>
    [Fact]
    public void CampaignCopy_RetiredIdeas_HaveNoRow()
    {
        JsonElement[] rows = [.. Rows(file: "en.json").Where(predicate: row => IsCampaign(id: Id(row: row)))];
        rows.Length.ShouldBe(expected: 63);
        foreach (JsonElement row in rows)
        {
            string text = row.GetProperty(propertyName: "text").GetString() + "\n"
                    + (row.TryGetProperty(propertyName: "plural", value: out JsonElement forms)
                            ? forms.GetProperty(propertyName: "one").GetString() : "");
            RetiredIdea().IsMatch(input: text).ShouldBeFalse(customMessage: Id(row: row));
            row.GetProperty(propertyName: "placeholders").TryGetProperty(propertyName: "remaining", value: out _)
                    .ShouldBeFalse(customMessage: Id(row: row));
        }
    }

    /// <summary>
    /// M opens the map and closes it. While it is open, no other command reaches the panels, and M never does.
    /// </summary>
    [Fact]
    public void Map_KeyM_OpensAndCloses()
    {
        var panels = new Panels();
        CampaignWorkspace workspace = Workspace(panels: panels);
        workspace.Handle(command: Command.Map).ShouldBeTrue();
        (workspace.MapOpen, workspace.CapturesWorld).ShouldBe(expected: (true, true));
        workspace.Handle(command: Command.Interact).ShouldBeTrue();
        workspace.Handle(command: Command.Inventory).ShouldBeTrue();
        (workspace.MapOpen, panels.CapturesWorld).ShouldBe(expected: (true, false));
        workspace.Handle(command: Command.Map).ShouldBeTrue();
        (workspace.MapOpen, workspace.CapturesWorld).ShouldBe(expected: (false, false));
        _ = workspace.Handle(command: Command.Map);
        workspace.Handle(command: Command.Escape).ShouldBeTrue();
        workspace.CapturesWorld.ShouldBeFalse();
        panels.Asked.ShouldBeEmpty();
        workspace.Handle(command: Command.Inventory).ShouldBeTrue();
        workspace.CapturesWorld.ShouldBeTrue();
        workspace.Handle(command: Command.Map).ShouldBeTrue();
        workspace.MapOpen.ShouldBeFalse();
        panels.Asked.ShouldBe(expected: [Command.Inventory]);
    }

    /// <summary>
    /// M in the 0.55 s in which the bag opens stops the bag. No window follows, neither under the map nor after it
    /// closes. Without a bag that opens, the host hears nothing.
    /// </summary>
    [Fact]
    public void Map_WhileTheBagOpens_OnlyTheMapOpens()
    {
        var panels = new Panels();
        var host = new List<bool>();
        var bag = new FoundationBagWorkspace(panels: panels, halt: () => 0, submit: host.Add);
        CampaignWorkspace workspace = Workspace(panels: bag, interrupt: bag.Stop);
        Watch(bag: bag, now: 1000).ShouldBeFalse();
        workspace.Handle(command: Command.Inventory).ShouldBeTrue();
        bag.Opening.ShouldBeTrue();
        Watch(bag: bag, now: 1100).ShouldBeFalse();
        workspace.Handle(command: Command.Map).ShouldBeTrue();
        (workspace.MapOpen, bag.Opening).ShouldBe(expected: (true, false));
        host.ShouldBe(expected: [true, false]);
        for (long now = 1116; now <= 2100; now += 16)
        {
            Watch(bag: bag, now: now).ShouldBeFalse();
        }

        workspace.Handle(command: Command.Map).ShouldBeTrue();
        Watch(bag: bag, now: 3100).ShouldBeFalse();
        (workspace.CapturesWorld, panels.CapturesWorld).ShouldBe(expected: (false, false));
        panels.Asked.ShouldBeEmpty();
        workspace.Handle(command: Command.Map).ShouldBeTrue();
        host.ShouldBe(expected: [true, false]);
    }

    /// <summary>
    /// Each of the four keys has exactly one owner in each state of the UI contract. An unused Escape opens the in-run
    /// menu, so it comes back unused while nothing or only the card is open. The open in-run menu is the eighth state:
    /// its class needs the engine, so basic.headless presses all four keys there.
    /// </summary>
    [Fact]
    public void Phase08_E144_PanelsCardsAndTargets_HaveOneOwner()
    {
        (string State, Command Command, bool ToPanels, bool Used, string After)[] cells =
        [
            ("nothing", Command.Escape, true, false, "nothing"),
            ("nothing", Command.Map, false, true, "map"),
            ("nothing", Command.Interact, true, true, "panel"),
            ("nothing", Command.Inventory, true, true, "panel"),
            ("card", Command.Escape, true, false, "card"),
            ("card", Command.Map, false, true, "map+card"),
            ("card", Command.Interact, true, true, "panel+card"),
            ("card", Command.Inventory, true, true, "panel+card"),
            ("map", Command.Escape, false, true, "nothing"),
            ("map", Command.Map, false, true, "nothing"),
            ("map", Command.Interact, false, true, "map"),
            ("map", Command.Inventory, false, true, "map"),
            ("map+card", Command.Escape, false, true, "card"),
            ("map+card", Command.Map, false, true, "card"),
            ("map+card", Command.Interact, false, true, "map+card"),
            ("map+card", Command.Inventory, false, true, "map+card"),
            ("panel", Command.Escape, true, true, "nothing"),
            ("panel", Command.Map, false, true, "panel"),
            ("panel", Command.Interact, true, true, "panel"),
            ("panel", Command.Inventory, true, true, "nothing"),
            ("panel+card", Command.Escape, true, true, "card"),
            ("panel+card", Command.Map, false, true, "panel+card"),
            ("panel+card", Command.Interact, true, true, "panel+card"),
            ("panel+card", Command.Inventory, true, true, "card"),
            ("defeat", Command.Escape, false, true, "defeat"),
            ("defeat", Command.Map, false, true, "defeat"),
            ("defeat", Command.Interact, false, true, "defeat"),
            ("defeat", Command.Inventory, false, true, "defeat"),
        ];
        cells.Select(selector: cell => (cell.State, cell.Command)).Distinct().Count().ShouldBe(expected: 7 * 4);
        foreach ((string state, Command command, bool toPanels, bool used, string after) in cells)
        {
            string cell = state + " " + command;
            (CampaignWorkspace workspace, Panels panels) = InState(state: state);
            Named(workspace: workspace, panels: panels).ShouldBe(expected: state, customMessage: cell);
            workspace.CapturesWorld.ShouldBe(expected: state is not ("nothing" or "card"), customMessage: cell);
            panels.Asked.Clear();
            workspace.Handle(command: command).ShouldBe(expected: used, customMessage: cell);
            panels.Asked.ShouldBe(expected: toPanels ? [command] : [], customMessage: cell);
            Named(workspace: workspace, panels: panels).ShouldBe(expected: after, customMessage: cell);
        }
    }

    /// <summary>
    /// A rally point that uses E keeps the camp window closed and stops a bag that opens. One that declines leaves the
    /// key to the panels, and an open map or panel never asks it.
    /// </summary>
    [Fact]
    public void Interact_RallyHook_GetsTheKeyFirst()
    {
        var panels = new Panels();
        var host = new List<bool>();
        var bag = new FoundationBagWorkspace(panels: panels, halt: () => 0, submit: host.Add);
        CampaignWorkspace workspace = Workspace(panels: bag, interrupt: bag.Stop);
        bool accepts = true;
        int asked = 0;
        workspace.Interact = () =>
        {
            asked++;
            return accepts;
        };
        _ = Watch(bag: bag, now: 1000);
        workspace.Handle(command: Command.Interact).ShouldBeTrue();
        (asked, panels.Asked.Count, host.Count).ShouldBe(expected: (1, 0, 0));
        _ = workspace.Handle(command: Command.Inventory);
        workspace.Handle(command: Command.Interact).ShouldBeTrue();
        (asked, bag.Opening, panels.Asked.Count).ShouldBe(expected: (2, false, 0));
        host.ShouldBe(expected: [true, false]);
        _ = workspace.Handle(command: Command.Map);
        workspace.Handle(command: Command.Interact).ShouldBeTrue();
        asked.ShouldBe(expected: 2);
        _ = workspace.Handle(command: Command.Map);

        accepts = false;
        _ = workspace.Handle(command: Command.Inventory);
        workspace.Handle(command: Command.Interact).ShouldBeTrue();
        (asked, bag.Opening).ShouldBe(expected: (3, false));
        panels.Asked.ShouldBe(expected: [Command.Interact]);
        host.ShouldBe(expected: [true, false, true, false]);
        workspace.Handle(command: Command.Interact).ShouldBeTrue();
        asked.ShouldBe(expected: 3);
    }

    /// <summary>While the map is open, the action row names the key that closes it, in both catalogs.</summary>
    [Fact]
    public void Map_Open_TellsWhyTheInventoryIsClosed()
    {
        CampaignWorkspace workspace = Workspace(panels: new Panels());
        workspace.CaptureId.ShouldBeNull();
        _ = workspace.Handle(command: Command.Map);
        string id = workspace.CaptureId.ShouldNotBeNull();
        English().Text(id: id).ShouldBe(expected: "Close the map first (M).");
        Expanded().Text(id: id).ShouldStartWith(expected: "Close the map first (M).");
        workspace.CloseMap();
        workspace.CaptureId.ShouldBeNull();
    }

    /// <summary>Repeating a key, a frame, a close or a request changes nothing more.</summary>
    [Fact]
    public void Phase08_E150_RepeatedKeysAndFrames_ChangeNothingMore()
    {
        var panels = new Panels();
        CampaignWorkspace workspace = Workspace(panels: panels);
        int changes = 0;
        workspace.Changed = () => changes++;
        _ = workspace.Handle(command: Command.Map);
        _ = workspace.Handle(command: Command.Map);
        (workspace.MapOpen, changes).ShouldBe(expected: (false, 2));
        workspace.CloseMap();
        changes.ShouldBe(expected: 2);
        _ = workspace.Handle(command: Command.Map);
        changes.ShouldBe(expected: 3);
        for (int repeat = 0; repeat < 100; repeat++)
        {
            workspace.Observe(frame: Frame());
            workspace.MapOpen.ShouldBeTrue();
            workspace.CaptureId.ShouldNotBeNull();
        }

        changes.ShouldBe(expected: 3);
        workspace.TakeRequest().ShouldBe(expected: CampaignRequest.None);
        workspace.Ask(request: CampaignRequest.NewRun);
        workspace.Ask(request: CampaignRequest.NewRun);
        workspace.TakeRequest().ShouldBe(expected: CampaignRequest.NewRun);
        workspace.TakeRequest().ShouldBe(expected: CampaignRequest.None);

        workspace.Observe(frame: Frame(world: _lost));
        (workspace.MapOpen, changes).ShouldBe(expected: (false, 4));
        foreach (Command first in Enum.GetValues<Command>())
        {
            foreach (Command second in Enum.GetValues<Command>())
            {
                workspace.Handle(command: first).ShouldBeTrue();
                workspace.Handle(command: second).ShouldBeTrue();
                workspace.Observe(frame: Frame(world: _lost));
            }
        }

        (workspace.MapOpen, panels.CapturesWorld, changes).ShouldBe(expected: (false, false, 4));
        panels.Asked.ShouldBeEmpty();
        workspace.TakeRequest().ShouldBe(expected: CampaignRequest.None);
    }

    /// <summary>The map closes once and without a word when its player loses the control or the run.</summary>
    [Fact]
    public void Map_LostControl_ClosesSilently()
    {
        (string Cause, CampaignViewFrame Next)[] causes =
        [
            ("another survivor", Frame(survivor: "survivor-02")),
            ("another control of the same survivor", Frame(generation: 8)),
            ("no host", Frame(connected: false)),
            ("death", Frame(survivor: null, generation: 0)),
            ("defeat", Frame(world: _lost)),
        ];
        foreach ((string cause, CampaignViewFrame next) in causes)
        {
            CampaignWorkspace workspace = Workspace(panels: new Panels());
            int changes = 0;
            workspace.Changed = () => changes++;
            _ = workspace.Handle(command: Command.Map);
            workspace.Observe(frame: Frame());
            (workspace.MapOpen, changes).ShouldBe(expected: (true, 1), customMessage: cause);
            workspace.Observe(frame: next);
            workspace.Observe(frame: next);
            (workspace.MapOpen, changes).ShouldBe(expected: (false, 2), customMessage: cause);
        }

        CampaignWorkspace waiting = Workspace(panels: new Panels());
        waiting.Observe(frame: Frame(connected: false));
        waiting.Handle(command: Command.Map).ShouldBeFalse();
        waiting.MapOpen.ShouldBeFalse();
    }

    /// <summary>A spectator looks at the map as long as he wants, wherever the camera goes.</summary>
    [Fact]
    public void Map_Spectator_OpensWithoutControl()
    {
        CampaignViewFrame spectator = Frame(survivor: null, generation: 0) with { Spectator = true };
        CampaignWorkspace workspace = Workspace(panels: new Panels());
        workspace.Observe(frame: spectator);
        workspace.Handle(command: Command.Map).ShouldBeTrue();
        for (int step = 0; step < 100; step++)
        {
            workspace.Observe(frame: spectator with { Camera = step * 1000, Now = step * 16 });
        }

        (workspace.MapOpen, workspace.Covers).ShouldBe(expected: (true, true));
        workspace.Handle(command: Command.Map).ShouldBeTrue();
        workspace.Covers.ShouldBeFalse();
    }

    /// <summary>
    /// The panels lose their connection in a lost run. With it the camp window and the site panel close silently, E
    /// does not open them again, and a bag that opens shows no window.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Defeat_OpenPanels_LoseTheirConnection(bool defeated)
    {
        CampaignWorld world = defeated ? _lost : new CampaignWorld { Exists = true };
        CampaignWorkspace workspace = Workspace(panels: new Panels());
        workspace.Observe(frame: Frame(world: world));
        foreach ((bool drives, bool waits) in new[] { (false, false), (false, true), (true, true) })
        {
            workspace.PanelsConnected(canDrive: drives, waitingForHost: waits).ShouldBeFalse();
        }

        bool connected = workspace.PanelsConnected(canDrive: true, waitingForHost: false);
        connected.ShouldBe(expected: !defeated);
        CampWindowClosing expected = defeated ? CampWindowClosing.Silent : CampWindowClosing.None;

        var signal = new CampWindowSignal(epoch: 7, atMainBuilding: true);
        var window = new FoundationCampInteraction();
        _ = window.Observe(signal: signal, epoch: 7, connected: true);
        window.Show(epoch: 7);
        window.Observe(signal: signal, epoch: 7, connected: connected).ShouldBe(expected: expected);
        window.Close();
        window.Decide(command: Command.Interact, workspaceOpen: false, worldAtMainBuilding: true)
                .ShouldBe(expected: defeated ? CampWindowRoute.Delegate : CampWindowRoute.Open);

        var away = new CampWindowSignal(epoch: 7, atMainBuilding: false);
        var site = new FoundationCampInteraction();
        _ = site.Observe(signal: away, epoch: 7, connected: true);
        _ = site.SiteState.ObserveSites(sites: ["left.wall.1"], cleared: false, epoch: 7, connected: true);
        site.SiteState.ShowSite(epoch: 7).ShouldBeTrue();
        _ = site.Observe(signal: away, epoch: 7, connected: connected);
        site.SiteState.ObserveSites(sites: ["left.wall.1"], cleared: false, epoch: 7, connected: connected)
                .ShouldBe(expected: expected);
        site.SiteState.CloseSite();
        site.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: defeated
                ? CampWindowSiteRoute.None : CampWindowSiteRoute.Open);

        var panels = new Panels();
        var bag = new FoundationBagWorkspace(panels: panels, halt: () => 0, submit: _ => { });
        _ = Watch(bag: bag, now: 1000);
        _ = bag.Handle(command: Command.Inventory);
        _ = Watch(bag: bag, now: 1016, connected: connected);
        bag.Opening.ShouldBe(expected: !defeated);
        Watch(bag: bag, now: 3000, connected: connected).ShouldBe(expected: !defeated);
        panels.CapturesWorld.ShouldBe(expected: !defeated);
    }

    /// <summary>
    /// A full camp with two players gives the borders, every site and both players in the order of their numbers. A
    /// player whose survivor died is not in the list, and his name moves to no other row.
    /// </summary>
    [Fact]
    public void CampaignWorld_TodaysWorld_ReadsPlayersBordersAndSites()
    {
        FoundationSession session = CampCoherenceTests.Populated(read: CampCoherenceTests.Packaged);
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        RunPublication root = CampCoherenceTests.Root(session: session);
        CampaignWorld world = Seen(session: session, binding: guest.BindingId);
        (world.Exists, world.Elapsed, world.Origin).ShouldBe(expected: (true, root.ElapsedMilliseconds,
                root.World.Origin.X));
        world.Borders.ShouldBe(expected: (root.World.CampBorders.left, root.World.CampBorders.right));
        CampSiteRow[] sites = [.. CampSiteRecords.Rows(root: root), .. CampTerritoryRecords.ClearingRows(root: root)];
        world.Sites.Length.ShouldBeGreaterThan(expected: 10);
        world.Sites.OrderBy(keySelector: site => site.Id, comparer: StringComparer.Ordinal).ShouldBe(expected: sites
                .OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal).Select(selector: row =>
                        new CampaignSite
                        {
                            Id = row.Id,
                            Kind = row.Kind.ToString(),
                            Side = row.Side.ToString(),
                            X = row.X,
                            State = row.State.ToString(),
                        }));
        CampaignPlayer[] players = [.. root.Population.Leases.OrderBy(keySelector: lease => lease.Slot)
                .Select(selector: lease => new CampaignPlayer
                {
                    Slot = lease.Slot,
                    Name = root.Snapshot.Participants.Single(predicate: participant =>
                            StringComparer.Ordinal.Equals(x: participant.BindingId, y: lease.BindingId)).Label,
                    SurvivorId = lease.SurvivorId ?? "",
                    X = (double)root.World.Origin.X + (double)SurvivorsMeleeTests.Survivor(session: session,
                            id: lease.SurvivorId ?? "").PositionSubunitsExact,
                    Own = StringComparer.Ordinal.Equals(x: lease.BindingId, y: guest.BindingId),
                })];
        players.Length.ShouldBe(expected: 2);
        (players[0].Own, players[1].Own, players[1].Name).ShouldBe(expected: (false, true, "guest"));
        world.Players.ShouldBe(expected: players);

        CampRecruitTests.Kill(session: session, players[1].SurvivorId);
        Seen(session: session, binding: guest.BindingId).Players.Select(selector: player => player.Slot)
                .ShouldBe(expected: [players[0].Slot]);
    }

    /// <summary>No world and a world without rows give empty values. An unreadable row is left out.</summary>
    [Fact]
    public void CampaignWorld_MissingRows_GiveEmptyValues()
    {
        CampaignWorld none = Seen(json: null);
        (none.Exists, none.Elapsed, none.Borders).ShouldBe(expected: (false, 0, null));
        CampaignWorld bare = Seen(json: "{\"Elapsed\":1250,\"OriginX\":500,\"Actors\":[]}");
        (bare.Exists, bare.Elapsed, bare.Origin, bare.Borders).ShouldBe(expected: (true, 1250, 500, null));
        CampaignWorld broken = Seen(json: "{\"CampLeft\":\"x\",\"CampRight\":9,\"Sites\":[{\"Id\":\"a\"},7,"
                + "{\"Id\":\"b\",\"Kind\":\"Wall\",\"Side\":\"Left\",\"X\":-9,\"State\":\"Frame\"}],\"Actors\":{}}");
        broken.Borders.ShouldBeNull();
        broken.Sites.ShouldHaveSingleItem().Id.ShouldBe(expected: "b");
        foreach (CampaignWorld world in new[] { none, bare, broken })
        {
            world.Players.ShouldBeEmpty();
            (world.Defeated, world.VictoryShown).ShouldBe(expected: (false, false));
        }

        (none.Sites.IsEmpty, bare.Sites.IsEmpty).ShouldBe(expected: (true, true));
    }

    /// <summary>
    /// The clock shows every stage as the host sends it, also one that the packaged data does not have, and in all
    /// three texts. A header without a readable stage gives no clock.
    /// </summary>
    [Fact]
    public void Clock_StageOfTheHost_IsShownAsSent()
    {
        FoundationCampCopy copy = English();
        foreach (int stage in new[] { 0, 1, 4, 5, 12 })
        {
            string shown = " · Stage " + stage.ToString(provider: CultureInfo.InvariantCulture);
            string field = ",\"Stage\":" + stage.ToString(provider: CultureInfo.InvariantCulture);
            Shown(night: false, elapsed: 1_000, extra: field).ShouldNotBeNull().Text
                    .ShouldBe(expected: "Day 3 · Daylight" + shown);
            Shown(night: false, elapsed: 580_000, extra: field).ShouldNotBeNull().Text
                    .ShouldBe(expected: "Day 3 · Night is close" + shown);
            HudStateClockView dark = Shown(night: true, elapsed: 580_000, extra: field).ShouldNotBeNull();
            (dark.Day, dark.Night, dark.Stage, dark.Warning, dark.Text).ShouldBe(
                    expected: (3, true, stage, false, "Day 3 · Night" + shown));
        }

        foreach (string field in new[] { "", ",\"Stage\":null", ",\"Stage\":\"2\"", ",\"Stage\":1.5" })
        {
            Shown(night: false, elapsed: 1_000, extra: field).ShouldBeNull(customMessage: field);
        }

        HudStateClockView? Shown(bool night, long elapsed, string extra)
        {
            using var world = JsonDocument.Parse(json: "{\"Elapsed\":" + elapsed.ToString(
                    provider: CultureInfo.InvariantCulture) + ",\"Clock\":{\"Day\":3,\"Night\":"
                    + (night ? "true" : "false") + ",\"PhaseStartedAt\":0,\"PhaseEndsAt\":600000" + extra + "}}");
            return FoundationHudState.ReadClock(world: world.RootElement, copy: copy);
        }
    }

    /// <summary>A clock text of more lines makes the plate higher and moves the hint down by the same 24 px.</summary>
    [Fact]
    public void ClockPlate_EachLine_AddsTwentyFourPixels()
    {
        (int lines, int height, int hintTop)[] plates = [(0, 24, 36), (1, 24, 36), (2, 48, 60), (3, 72, 84)];
        foreach ((int lines, int height, int hintTop) in plates)
        {
            FoundationHudState.ClockPlate(lines: lines).ShouldBe(expected: (height, hintTop));
        }
    }

    /// <summary>
    /// Under a full screen the plate stands in the bottom row. Only a plate of three lines moves up, and then it
    /// still lies between the panels and the edge of the window.
    /// </summary>
    [Fact]
    public void ClockPlate_InTheCoveredRow_StaysBelowThePanels()
    {
        foreach ((int screen, int[] tops) in new[] { (720, new[] { 662, 662, 646 }), (1080, [1022, 1022, 1006]) })
        {
            var frames = new InventoryScreenFrames(width: 1280, height: screen, external: false);
            frames.Clock.Y.ShouldBe(expected: tops[0]);
            for (int lines = 1; lines <= 3; lines++)
            {
                int height = FoundationHudState.ClockPlate(lines: lines).height;
                int top = FoundationHudState.CoveredClockTop(rowTop: frames.Clock.Y, plateHeight: height,
                        screenHeight: screen);
                top.ShouldBe(expected: tops[lines - 1]);
                top.ShouldBeGreaterThanOrEqualTo(expected: frames.WindowLimit.Y + frames.WindowLimit.Height);
                (top + height).ShouldBeLessThanOrEqualTo(expected: screen - 2);
            }
        }
    }

    /// <summary>
    /// A living player sees every part of the HUD but the load meter of the covered layout. A spectator sees the clock.
    /// </summary>
    [Fact]
    public void Hud_Spectator_ShowsOnlyTheClock()
    {
        string[] parts = ["Health", "Stamina", "RestState", "CarriedMoney", "CarriedLoad", "LoadModifiers",
            "MovementNotice", "ClockBackplate", "Actions", "Load"];
        parts.Where(predicate: part => FoundationHudState.ShowsPart(living: true, part: part))
                .ShouldBe(expected: parts[..^1]);
        parts.Where(predicate: part => FoundationHudState.ShowsPart(living: false, part: part))
                .ShouldBe(expected: ["ClockBackplate"]);
    }

    /// <summary>Without a world, a clock or a scheduled phase there is no clock, so the plate stays empty.</summary>
    [Fact]
    public void Clock_WithoutSchedule_LeavesThePlateEmpty()
    {
        FoundationCampCopy copy = English();
        FoundationHudState.ReadClock(world: null, copy: copy).ShouldBeNull();
        const string Header = "\"Day\":1,\"Night\":false,\"PhaseStartedAt\":0,\"Stage\":0";
        foreach (string json in new[]
        {
            "{\"Elapsed\":5}", "{\"Elapsed\":5,\"Clock\":null}", "{\"Elapsed\":5,\"Clock\":{" + Header + "}}",
            "{\"Elapsed\":5,\"Clock\":{" + Header + ",\"PhaseEndsAt\":null}}",
        })
        {
            using var world = JsonDocument.Parse(json: json);
            FoundationHudState.ReadClock(world: world.RootElement, copy: copy).ShouldBeNull(customMessage: json);
        }
    }

    /// <summary>
    /// In the daylight the sun goes from the left edge over the highest place to the right edge, and never back.
    /// </summary>
    [Fact]
    public void Sky_Daylight_MovesTheSunFromLeftToRight()
    {
        (long at, double x, double y)[] places = [(0, 0, 524), (300_000, 640, 284), (599_999, 1280, 524)];
        foreach ((long at, double x, double y) in places)
        {
            SkyLook look = Daylight(elapsed: at);
            look.Body.ShouldBe(expected: "sun");
            look.X.ShouldBe(expected: x, tolerance: 1);
            look.Y.ShouldBe(expected: y, tolerance: 1);
        }

        double last = -1;
        for (long at = 0; at < 600_000; at += 1_000)
        {
            double x = Daylight(elapsed: at).X;
            x.ShouldBeGreaterThan(expected: last);
            last = x;
        }
    }

    /// <summary>Exactly one body shows at every change of the phase, and the new one starts at the left edge.</summary>
    [Fact]
    public void Sky_NightfallAndDawn_ShowExactlyOneBody()
    {
        SkyLook dusk = Daylight(elapsed: 599_999);
        SkyLook nightfall = Night(elapsed: 600_000);
        SkyLook lastNight = Night(elapsed: 899_999);
        SkyLook dawn = Sky(night: false, started: 900_000, ends: 1_500_000, elapsed: 900_000);
        new[] { dusk.Body, nightfall.Body, lastNight.Body, dawn.Body }
                .ShouldBe(expected: ["sun", "moon", "moon", "sun"]);
        (nightfall.X, dawn.X).ShouldBe(expected: (0, 0));
        lastNight.X.ShouldBe(expected: 1280, tolerance: 1);
    }

    /// <summary>The clouds pass in front of the sun and the moon, and the ground hides all of them.</summary>
    [Fact]
    public void Sky_Layers_PutTheCloudsBeforeBothBodies()
    {
        SkyCycle.Order.ShouldBe(expected: ["sun", "moon", "clouds", "hills", "middle-forest", "near-forest"]);
    }

    /// <summary>The way of a body takes the length that the host published, whatever it is.</summary>
    [Fact]
    public void Sky_ChangedLengths_UseThePublishedPhase()
    {
        foreach (bool night in new[] { false, true })
        {
            SkyLook half = Sky(night: night, started: 5_000, ends: 45_000, elapsed: 25_000);
            (half.Body, half.X).ShouldBe(expected: (night ? "moon" : "sun", 640));
            half.Y.ShouldBe(expected: 284, tolerance: 0.001);
        }
    }

    /// <summary>
    /// Without a phase, and with an empty or reversed one, the day look shows: the sun at 3/8 of its way in the light
    /// of the key "day". A time outside the phase stops at its edge.
    /// </summary>
    [Fact]
    public void Sky_MissingOrEmptyPhase_ShowsTheDayLook()
    {
        SkyKey day = _keys.Single(predicate: key => key.Time is 0.25);
        foreach (long? ends in new long?[] { null, 5_000, 4_000 })
        {
            foreach (bool night in new[] { false, true })
            {
                SkyLook look = Sky(night: night, started: 5_000, ends: ends, elapsed: 9_000);
                (look.Body, look.X).ShouldBe(expected: ("sun", 480));
                Same(left: look.Sky, right: day.Sky, tolerance: 1e-9);
                Same(left: look.Tint, right: day.Tint, tolerance: 1e-9);
            }
        }

        Daylight(elapsed: -50).X.ShouldBe(expected: 0);
        Daylight(elapsed: 700_000).X.ShouldBe(expected: 1280);
        SkyLook unread = Look(json: null);
        (unread.Body, unread.X).ShouldBe(expected: ("sun", 480));
    }

    /// <summary>
    /// The colours equal the packaged keys at their places and blend between them. The change of the body changes no
    /// colour with a jump.
    /// </summary>
    [Fact]
    public void Sky_Colours_MeetTheAuthoredKeys()
    {
        ImmutableArray<SkyKey> keys = _keys;
        keys.Select(selector: key => key.Time).ShouldBe(expected: [0, 0.25, 0.65, 0.8, 1]);
        foreach (SkyKey key in keys[..^1])
        {
            SkyLook look = AtPlace(place: key.Time);
            Same(left: look.Sky, right: key.Sky, tolerance: 1e-5);
            Same(left: look.Tint, right: key.Tint, tolerance: 1e-5);
        }

        for (int index = 1; index < keys.Length; index++)
        {
            SkyKey left = keys[index: index - 1];
            SkyKey right = keys[index: index];
            SkyLook look = AtPlace(place: (left.Time + right.Time) / 2);
            Same(left: look.Sky, right: Mean(left: left.Sky, right: right.Sky), tolerance: 1e-5);
            Same(left: look.Tint, right: Mean(left: left.Tint, right: right.Tint), tolerance: 1e-5);
        }

        (SkyLook before, SkyLook after)[] changes = [(Daylight(elapsed: 599_999), Night(elapsed: 600_000)),
            (Night(elapsed: 899_999), Daylight(elapsed: 0))];
        foreach ((SkyLook before, SkyLook after) in changes)
        {
            Same(left: before.Sky, right: after.Sky, tolerance: 0.02);
            Same(left: before.Tint, right: after.Tint, tolerance: 0.02);
        }
    }

    /// <summary>
    /// A run that jumps over three boundaries in one step has the sky of a run that saw each of them, and a reader
    /// that arrives then sees the same.
    /// </summary>
    [Fact]
    public void Sky_JumpOverBoundaries_EqualsAFreshObserver()
    {
        FoundationSession steps = SurvivorsInventoryTests.Start();
        long at = 0;
        foreach (long next in new long[] { 1_000, 600_000, 900_000, 1_500_000, 1_575_000 })
        {
            steps.Step(elapsedMilliseconds: next - at);
            at = next;
            _ = Look(world: Seen(session: steps, binding: "local"));
        }

        FoundationSession jump = SurvivorsInventoryTests.Start();
        jump.Step(elapsedMilliseconds: 1_000);
        jump.Step(elapsedMilliseconds: at - 1_000);
        SkyLook seen = Look(world: Seen(session: jump, binding: "late"));
        seen.ShouldBe(expected: Look(world: Seen(session: steps, binding: "local")));
        (seen.Body, seen.X).ShouldBe(expected: ("moon", 320));
        seen.ShouldBe(expected: Look(json: "{\"Elapsed\":1575000,\"Clock\":{\"Day\":2,\"Night\":true,"
                + "\"PhaseStartedAt\":1500000,\"PhaseEndsAt\":1800000,\"Stage\":0}}"));
    }

    /// <summary>A map without a full, rising cycle of light keys stops the start and not a frame.</summary>
    [Fact]
    public void Sky_BrokenLightKeys_AreRefused()
    {
        const string Colours = ",\"sky\":[1,1,1,1],\"tint\":[1,1,1,1]}";
        foreach (string times in new[] { "", "0", "0,0.5", "0.1,1", "0,0.6,0.4,1", "0,0.5,0.5,1" })
        {
            string keys = string.Join(separator: ",", values: times.Split(separator: ',',
                    options: StringSplitOptions.RemoveEmptyEntries).Select(selector: time => "{\"time\":" + time
                            + Colours));
            using var map = JsonDocument.Parse(json: "{\"lighting\":[" + keys + "]}");
            Should.Throw<InvalidDataException>(actual: () => SkyCycle.Keys(map: map.RootElement),
                    customMessage: times);
        }
    }

    /// <summary>
    /// At every place of the camera on the map the hills cover the view without a gap, and each forest goes on past
    /// both edges of it.
    /// </summary>
    [Fact]
    public void Backdrop_EveryCameraPlace_LeavesNoGap()
    {
        foreach (double width in new[] { 1280.0, 1707 })
        {
            foreach (SkyLayer layer in new[] { SkyCycle.Hills, SkyCycle.Middle, SkyCycle.Near })
            {
                int copies = Places(layer: layer, camera: 0, width: width).Length;
                for (double camera = -304; camera <= 304; camera += 0.5)
                {
                    ImmutableArray<double> places = Places(layer: layer, camera: camera, width: width);
                    places.Length.ShouldBe(expected: copies);
                    places[index: 0].ShouldBeLessThan(expected: -layer.Period + 1e-6);
                    (places[^1] + layer.Period).ShouldBeGreaterThan(expected: width + layer.Period - 1e-6);
                    for (int index = 1; index < places.Length; index++)
                    {
                        (places[index: index] - places[index: index - 1]).ShouldBe(expected: layer.Period,
                                tolerance: 1e-6);
                    }
                }
            }
        }
    }

    /// <summary>
    /// A step of the camera moves each row by its authored share of 40 px for each unit, in the other direction.
    /// </summary>
    [Fact]
    public void Backdrop_CameraMove_FollowsTheAuthoredFactors()
    {
        using JsonDocument map = PackagedMap();
        (SkyLayer layer, double way)[] rows = [(SkyCycle.Hills, 48), (SkyCycle.Middle, 140), (SkyCycle.Near, 280)];
        foreach ((SkyLayer layer, double way) in rows)
        {
            layer.Factor.ShouldBe(expected: map.RootElement.GetProperty(propertyName: "layers").EnumerateArray()
                    .Single(predicate: row => row.GetProperty(propertyName: "id").ValueEquals(text: layer.Id))
                    .GetProperty(propertyName: "parallax").GetDouble());
            foreach (double camera in new[] { -120.0, 0, 33.5 })
            {
                double before = Places(layer: layer, camera: camera, width: 1280)[index: 1];
                Places(layer: layer, camera: camera + 10, width: 1280).ShouldContain(elementPredicate: place =>
                        Math.Abs(value: before - way - place) < 1e-6, customMessage: layer.Id);
            }
        }
    }

    /// <summary>
    /// The light of the night falls on the ground, the camp, the characters and the effects, but not on names, the
    /// marker of the target and the flight preview of the bow.
    /// </summary>
    [Fact]
    public void Tint_NamedNodes_KeepFullBrightness()
    {
        string[] bright = ["Player", "Actor_1f", "NearbySelection", "ArrowPreview", "CampaignEffects"];
        string[] dark = ["Ground", "GroundArt", "Building", "CampWorld", "RallyBanners", "CampArchers",
            "RunAppearance", "StuckArrows", "PortalEffects"];
        bright.Concat(second: dark).Where(predicate: SkyCycle.Tinted).ShouldBe(expected: dark);
    }

    /// <summary>The frame record has exactly nine parts with their fields, also while nothing is drawn.</summary>
    [Fact]
    public void CampaignObservation_Record_HasEveryPart()
    {
        JsonElement empty = JsonSerializer.SerializeToElement(value: new CampaignObservation());
        Names(part: empty).ShouldBe(expected: ["Map", "Rally", "Targets", "Outcome", "Sky", "Portal", "Effect", "Crowd",
            "Wire"]);
        JsonElement full = JsonSerializer.SerializeToElement(value: new CampaignObservation
        {
            Map = new MapReport { Markers = [new MapMarkerReport()] },
            Rally = new RallyReport(),
            Targets = new TargetReport { Rows = [new TargetRow { Kind = TargetKind.Rally }] },
            Portal = [new PortalReport()],
        });
        (string Part, string[] Fields)[] parts =
        [
            ("Map", ["Open", "Explored", "Markers"]),
            ("Rally", ["Id", "Action", "State", "Stationed", "Ready", "Needed", "Melee", "Archers", "Unarmed", "Out",
                "OnTheWay", "Price", "Next", "Order", "Target", "Reason", "Message"]),
            ("Targets", ["Open", "Focus", "Rows", "Count", "Still", "Refused", "Steady",
                "RefusedKeys"]),
            ("Outcome", ["Card", "Screen", "Day", "Causes", "EarlierVictoryDay", "MayContinue"]),
            ("Sky", ["Body", "X", "Y"]),
            ("Effect", ["Spits", "Splashes", "Bursts", "Stains"]),
            ("Crowd", ["Built", "Animated", "Heard", "Settled", "Pooled", "Bodies", "Elapsed"]),
            ("Wire", ["Parts", "AgeMilliseconds"]),
        ];
        foreach ((string part, string[] fields) in parts)
        {
            Names(part: full.GetProperty(propertyName: part)).ShouldBe(expected: fields, customMessage: part);
        }

        Names(part: full.GetProperty(propertyName: "Map").GetProperty(propertyName: "Markers")[index: 0])
                .ShouldBe(expected: ["Kind", "Id", "X"]);
        JsonElement row = full.GetProperty(propertyName: "Targets").GetProperty(propertyName: "Rows")[index: 0];
        Names(part: row).ShouldBe(expected: ["Kind", "Id", "Text", "Enabled"]);
        row.GetProperty(propertyName: "Kind").GetString().ShouldBe(expected: "Rally");
        Names(part: full.GetProperty(propertyName: "Portal")[index: 0]).ShouldBe(expected: ["Id", "Stage",
            "Debris", "Rocks"]);
        empty.GetProperty(propertyName: "Rally").ValueKind.ShouldBe(expected: JsonValueKind.Null);
        empty.GetProperty(propertyName: "Portal").GetArrayLength().ShouldBe(expected: 0);
        foreach (string counts in new[] { "Effect", "Crowd", "Wire" })
        {
            empty.GetProperty(propertyName: counts).EnumerateObject().ShouldAllBe(elementPredicate: count =>
                    count.Value.GetInt64() == 0);
        }
    }

    private static readonly CampaignWorld _lost = new() { Exists = true, Defeated = true };

    /// <summary>The packaged light keys, read once for all tests.</summary>
    private static readonly ImmutableArray<SkyKey> _keys = Keys();

    [GeneratedRegex(pattern: @"retaliation|defender|\bcap\b", options: RegexOptions.IgnoreCase
            | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex RetiredIdea();

    private static string[] Names(JsonElement part)
    {
        return [.. part.EnumerateObject().Select(selector: member => member.Name)];
    }

    /// <summary>Reads the public world of the session as the client with the binding does.</summary>
    private static CampaignWorld Seen(FoundationSession session, string binding)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        return CampaignWorld.Read(readback: new FoundationRunReadback(roster: roster, world: world,
                views: [], feedback: null), binding: binding);
    }

    /// <summary>Reads a public world from its text, or a readback without a world.</summary>
    private static CampaignWorld Seen(string? json)
    {
        JsonElement? world = json is null ? null : JsonElement.Parse(json: json);
        FoundationSnapshot roster = SurvivorsMeleeTests.Start().ReadRunPublic().ShouldNotBeNull().roster;
        return CampaignWorld.Read(readback: new FoundationRunReadback(roster: roster, world: world, views: [],
                feedback: null), binding: "local");
    }

    private static CampaignViewFrame Frame(string? survivor = "survivor-01", long generation = 7,
            bool connected = true, CampaignWorld? world = null)
    {
        return new CampaignViewFrame
        {
            World = world ?? new CampaignWorld { Exists = true },
            Survivor = survivor,
            Generation = generation,
            Connected = connected,
        };
    }

    /// <summary>Gives the owner of the keys after one frame of a living player.</summary>
    private static CampaignWorkspace Workspace(IInputWorkspace panels, Action? interrupt = null)
    {
        var workspace = new CampaignWorkspace(panels: panels, interrupt: interrupt ?? (() => { }));
        workspace.Observe(frame: Frame());
        return workspace;
    }

    private static (CampaignWorkspace workspace, Panels panels) InState(string state)
    {
        var panels = new Panels { CapturesWorld = state is "panel" or "panel+card" };
        CampaignWorkspace workspace = Workspace(panels: panels);
        workspace.Observe(frame: Frame(world: new CampaignWorld
        {
            Exists = true,
            Defeated = state is "defeat",
            VictoryShown = state is "card" or "map+card" or "panel+card",
        }));
        if (state is "map" or "map+card")
        {
            _ = workspace.Handle(command: Command.Map);
        }

        return (workspace, panels);
    }

    private static string Named(CampaignWorkspace workspace, Panels panels)
    {
        string open = workspace.MapOpen ? "map" : panels.CapturesWorld ? "panel" : "";
        return workspace.Defeated ? "defeat" : !workspace.CardShown ? open.Length > 0 ? open : "nothing"
                : open.Length > 0 ? open + "+card" : "card";
    }

    /// <summary>Lets the bag see one frame of a driving player whose survivor row has not arrived.</summary>
    private static bool Watch(FoundationBagWorkspace bag, long now, bool connected = true)
    {
        return bag.Observe(control: (7, connected), actor: null, elapsed: 0, deeds: 0, now: now);
    }

    private static bool IsCampaign(string id)
    {
        return id.StartsWith(value: "campaign.", comparisonType: StringComparison.Ordinal)
                || id.StartsWith(value: "camp.activity.assault", comparisonType: StringComparison.Ordinal);
    }

    private static string Counted(FoundationCampCopy copy, string id, CampCopyArgument[] others, long count)
    {
        return copy.Format(id: id, arguments: [.. others, Whole(name: "count", value: count)]);
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Contract(FoundationCampCopy copy)
    {
        return [.. Clock(), .. Map(copy: copy), .. Rally(copy: copy), .. RallyRefusals(), .. Outcomes()];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Clock()
    {
        return
        [
            ("campaign.clock.night-close", "Day 3 · Night is close · Stage 1",
                [Whole(name: "day", value: 3), Whole(name: "stage", value: 1)]),
            ("campaign.hud.close-map-first", "Close the map first (M).", []),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Map(FoundationCampCopy copy)
    {
        string left = copy.Text(id: "camp.side.left");

        return
        [
            ("campaign.map.title", "Camp map", []),
            ("campaign.map.close", "Close map", []),
            ("campaign.map.loading", "Loading the map…", []),
            ("campaign.map.unavailable", "Map unavailable. Close it and press M to try again.", []),
            ("campaign.map.note", "Only explored places are shown. Zombies never appear on the map.", []),
            ("campaign.map.you", "P1 · You", [Whole(name: "slot", value: 1)]),
            ("campaign.map.player", "P2 · Survivor 3",
                [Whole(name: "slot", value: 2), Label(name: "name", value: "Survivor 3")]),
            ("campaign.map.legend.you", "You", []),
            ("campaign.map.legend.teammate", "Teammate", []),
            ("campaign.map.legend.camp", "Camp", []),
            ("campaign.map.legend.portal", "Portal", []),
            ("campaign.map.legend.ruin", "Destroyed portal", []),
            ("campaign.map.legend.wall", "Wall", []),
            ("campaign.map.legend.tower", "Tower", []),
            ("campaign.map.legend.border", "Camp border", []),
            ("campaign.map.legend.unexplored", "Unexplored", []),
            ("campaign.portal.name", "Portal 2 (left)",
                [Whole(name: "number", value: 2), Label(name: "side", value: left)]),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Rally(FoundationCampCopy copy)
    {
        string right = copy.Text(id: "camp.side.right");
        string portal = Portal(copy: copy);

        return
        [
            ("campaign.rally.name", "Rally point (right)", [Label(name: "side", value: right)]),
            ("campaign.rally.next", "Next: Portal 2 (left)", [Label(name: "portal", value: portal)]),
            ("campaign.rally.next-none", "Next: no known portal", []),
            ("campaign.rally.target", "Target: Portal 2 (left)", [Label(name: "portal", value: portal)]),
            ("campaign.rally.counts", "Stationed 12 · Ready 9",
                [Whole(name: "stationed", value: 12), Whole(name: "count", value: 9)]),
            ("campaign.rally.squad", "Squad: 4 melee · 4 archers",
                [Whole(name: "melee", value: 4), Whole(name: "count", value: 4)]),
            ("campaign.rally.squad-unarmed", "Squad: 4 melee · 2 archers · 2 unarmed",
                [Whole(name: "melee", value: 4), Whole(name: "count", value: 2), Whole(name: "unarmed", value: 2)]),
            ("campaign.rally.out", "Squad out: 8 warriors", [Whole(name: "count", value: 8)]),
            ("campaign.rally.send", "E: Send squad · 25 money", [Whole(name: "price", value: 25)]),
            ("campaign.rally.send-blocked", "Send squad · 25 money", [Whole(name: "price", value: 25)]),
            ("campaign.rally.recall", "E: Recall squad · free", []),
            ("campaign.rally.recall-wait", "Recall squad · free", []),
            ("campaign.rally.returning", "Returning · 5 warriors on the way", [Whole(name: "count", value: 5)]),
            ("campaign.rally.sending", "Sending squad…", []),
            ("campaign.rally.recalling", "Recalling squad…", []),
            ("campaign.rally.sent", "Squad sent to Portal 2 (left).", [Label(name: "portal", value: portal)]),
            ("campaign.rally.recalled", "Squad recalled. 6 warriors are returning.", [Whole(name: "count", value: 6)]),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] RallyRefusals()
    {
        return
        [
            ("campaign.rally.blocked.ready", "Only 5 of 8 warriors are ready.",
                [Whole(name: "count", value: 5), Whole(name: "needed", value: 8)]),
            ("campaign.rally.blocked.none", "No warriors are ready. A squad needs 8.",
                [Whole(name: "needed", value: 8)]),
            ("campaign.rally.blocked.target", "No known portal on this side.", []),
            ("campaign.rally.blocked.out", "A squad is already out on this side.", []),
            ("campaign.rally.blocked.returning", "The last squad is still returning.", []),
            ("campaign.rally.blocked.changed", "The offer changed.", []),
            ("campaign.rally.blocked.reach", "You are out of reach.", []),
            ("campaign.rally.blocked.unavailable", "The rally point is unavailable.", []),
            ("campaign.rally.send-failed", "Squad not sent: The offer changed. No money was spent.",
                [Label(name: "reason", value: "The offer changed")]),
            ("campaign.rally.recall-failed", "Squad not recalled: You are out of reach.",
                [Label(name: "reason", value: "You are out of reach")]),
            ("campaign.rally.recall-late", "The squad is already returning.", []),
        ];
    }

    private static (string Id, string Expected, CampCopyArgument[] Arguments)[] Outcomes()
    {
        return
        [
            ("campaign.victory.title", "Victory", []),
            ("campaign.victory.day", "All portals destroyed on day 14.", [Whole(name: "day", value: 14)]),
            ("campaign.victory.host-note", "Main menu ends the session for every player.", []),
            ("campaign.victory.guest-note", "Only the host can continue. You can keep playing.", []),
            ("campaign.defeat.title", "The camp has fallen", []),
            ("campaign.defeat.day", "Day 21", [Whole(name: "day", value: 21)]),
            ("campaign.defeat.main", "The main building was destroyed.", []),
            ("campaign.defeat.survivors", "No living survivors are left.", []),
            ("campaign.defeat.earlier-victory", "Victory on day 14 stays recorded.", [Whole(name: "day", value: 14)]),
            ("campaign.defeat.next", "Load a save, start a new run or return to the main menu.", []),
            ("campaign.defeat.host-note", "Each choice ends this session for every player.", []),
            ("campaign.defeat.guest-note", "Only the host can start a new run.", []),
            ("campaign.defeat.host-left", "The camp fell on day 21. The host ended the session.",
                [Whole(name: "day", value: 21)]),
            ("campaign.defeat.session-over", "The camp fell on day 21. The session is over.",
                [Whole(name: "day", value: 21)]),
            ("camp.activity.assaulting", "Out with the squad", []),
            ("camp.activity.assault-returning", "Returning from the assault", []),
        ];
    }

    private static string Portal(FoundationCampCopy copy)
    {
        return copy.Format(id: "campaign.portal.name", arguments: [Whole(name: "number", value: 2),
            Label(name: "side", value: copy.Text(id: "camp.side.left"))]);
    }

    private static CampCopyArgument Whole(string name, long value)
    {
        return CampCopyArgument.Integer(name: name, value: value);
    }

    private static CampCopyArgument Label(string name, string value)
    {
        return CampCopyArgument.Label(name: name, value: value);
    }

    private static JsonDocument PackagedMap()
    {
        return JsonDocument.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/world/map.json")));
    }

    private static ImmutableArray<SkyKey> Keys()
    {
        using JsonDocument map = PackagedMap();
        return SkyCycle.Keys(map: map.RootElement);
    }

    private static SkyLook Sky(bool night, long started, long? ends, long elapsed)
    {
        return SkyCycle.At(night: night, started: started, ends: ends, elapsed: elapsed, width: 1280, keys: _keys);
    }

    private static SkyLook Daylight(long elapsed)
    {
        return Sky(night: false, started: 0, ends: 600_000, elapsed: elapsed);
    }

    private static SkyLook Night(long elapsed)
    {
        return Sky(night: true, started: 600_000, ends: 900_000, elapsed: elapsed);
    }

    /// <summary>The look at a place in the cycle: the daylight takes two thirds of it and the night the rest.</summary>
    private static SkyLook AtPlace(double place)
    {
        const long Third = 3_000_000;
        long elapsed = (long)Math.Round(a: place * 3 * Third);
        return elapsed < 2 * Third ? Sky(night: false, started: 0, ends: 2 * Third, elapsed: elapsed)
                : Sky(night: true, started: 2 * Third, ends: 3 * Third, elapsed: elapsed);
    }

    private static SkyLook Look(CampaignWorld world)
    {
        return Sky(night: world.Night, started: world.PhaseStartedAt, ends: world.PhaseEndsAt,
                elapsed: world.Elapsed);
    }

    private static SkyLook Look(string? json)
    {
        return Look(world: Seen(json: json));
    }

    private static ImmutableArray<double> Places(SkyLayer layer, double camera, double width)
    {
        return SkyCycle.Repeat(camera: camera, factor: layer.Factor, period: layer.Period, width: width);
    }

    private static (double r, double g, double b) Mean((double r, double g, double b) left,
            (double r, double g, double b) right)
    {
        return ((left.r + right.r) / 2, (left.g + right.g) / 2, (left.b + right.b) / 2);
    }

    private static void Same((double r, double g, double b) left, (double r, double g, double b) right,
            double tolerance)
    {
        left.r.ShouldBe(expected: right.r, tolerance: tolerance);
        left.g.ShouldBe(expected: right.g, tolerance: tolerance);
        left.b.ShouldBe(expected: right.b, tolerance: tolerance);
    }

    private static string Id(JsonElement row)
    {
        return row.GetProperty(propertyName: "id").GetString() ?? "";
    }

    private static JsonElement[] Rows(string file)
    {
        using var document = JsonDocument.Parse(utf8Json: Packaged(file: file));
        return [.. document.RootElement.GetProperty(propertyName: "rows").EnumerateArray()
                .Select(selector: row => row.Clone())];
    }

    private static FoundationCampCopy English()
    {
        return FoundationCampCopy.Parse(catalog: Packaged(file: "en.json"), catalogId: "TXT-01");
    }

    private static FoundationCampCopy Expanded()
    {
        return FoundationCampCopy.Parse(catalog: Packaged(file: "expanded.json"), catalogId: "TXT-02");
    }

    private static byte[] Packaged(string file)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/" + file));
    }

    /// <summary>
    /// Stands in for the camp window: E and I open it while it is closed, and while it is open it uses every command
    /// it gets. A closed one does not use Escape.
    /// </summary>
    private sealed class Panels : IInputWorkspace
    {
        public bool CapturesWorld { get; internal set; }

        public bool Handle(InputWorkspaceCommand command)
        {
            Asked.Add(item: command);
            bool used = CapturesWorld || command is not InputWorkspaceCommand.Escape;
            CapturesWorld = CapturesWorld ? command is InputWorkspaceCommand.Interact : used;
            return used;
        }

        internal List<InputWorkspaceCommand> Asked { get; } = [];
    }
}
