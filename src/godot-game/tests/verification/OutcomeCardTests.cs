using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what the victory card and the defeat screen say to each role, where they stand, who owns a point and a key
/// while they show, and what their buttons lead to (AC-44, AC-46, AC-48, AC-49, AC-53, E148, E149, E151).
/// </summary>
[Trait("Tier", "1")]
public sealed class OutcomeCardTests
{
    /// <summary>
    /// Tracer: in a real solo run a blow destroys the sixth portal. The next world shows the card with its day, the
    /// warning and both buttons. Continue removes it and changes nothing else, and the clock goes on.
    /// </summary>
    [Fact]
    public void OutcomeTracer_LastPortal_ShowsTheCardUntilContinue()
    {
        FoundationCoordinator solo = Solo();
        Shown(coordinator: solo).ShouldBe(expected: new OutcomeView());
        FoundationSession session = SurvivorsPublicationTests.Session(coordinator: solo);
        CampVictoryTests.Destroy(session: session);
        OutcomeView card = Shown(coordinator: solo);
        (card.Card, card.Screen, card.Title, card.Note, card.Day).ShouldBe(expected: (true, false, "Victory", null, 1));
        card.Lines.ShouldBe(expected: ["All portals destroyed on day 1.", Warning]);
        card.Buttons.ShouldBe(expected: [OutcomeButton.Continue, OutcomeButton.MainMenu]);

        RunPublication before = CampSeamTests.Root(session: session);
        solo.DismissVictory().ShouldBeTrue();
        Shown(coordinator: solo).ShouldBe(expected: new OutcomeView());
        solo.DismissVictory().ShouldBeFalse();
        RunPublication after = CampSeamTests.Root(session: session);
        (after.Population, after.Inventory, after.ElapsedMilliseconds).ShouldBe(
                expected: (before.Population, before.Inventory, before.ElapsedMilliseconds));
        solo.Update(elapsedMilliseconds: 1000);
        CampSeamTests.Root(session: session).ElapsedMilliseconds.ShouldBe(expected: before.ElapsedMilliseconds + 1000);
        Shown(coordinator: solo).ShouldBe(expected: new OutcomeView());
    }

    /// <summary>
    /// The card takes every click on it, so an item menu that is open below it must not be drawn over it. The menu
    /// still lies over the bag windows.
    /// </summary>
    [Fact]
    public void Card_OpenItemMenu_LiesOverIt()
    {
        InventoryLayers.ItemMenu.ShouldBeGreaterThan(expected: InventoryLayers.BagWindow);
        (InventoryLayers.Workspace + InventoryLayers.ItemMenu).ShouldBeLessThan(expected: OutcomeLayout.CardLayer);
    }

    /// <summary>
    /// Nothing of the inventory is drawn over the card: not the details of a focused item, and not the outline of a
    /// dragged item. Both still lie over what is around them.
    /// </summary>
    [Fact]
    public void Card_DetailsAndPreview_LieUnderIt()
    {
        const int Below = OutcomeLayout.CardLayer - InventoryLayers.Workspace;
        InventoryLayers.FocusDetails.ShouldBeInRange(from: InventoryLayers.ItemMenu + 1, to: Below - 1);
        InventoryLayers.PlacementPreview.ShouldBeInRange(from: InventoryLayers.BagWindow + 1, to: Below - 1);
    }

    /// <summary>Everybody reads the same victory. Only a guest has no Continue, and its note says why.</summary>
    [Fact]
    public void Card_EachRole_HasItsButtonsAndNote()
    {
        const string Host = "Main menu ends the session for every player.";
        const string Guest = "Only the host can continue. You can keep playing.";
        (string role, CampaignViewFrame frame, string? note, bool mayContinue)[] roles =
        [
            ("solo", Solo(world: _won), null, true),
            ("host", Lan(world: _won, hosting: true), Host, true),
            ("guest", Lan(world: _won, hosting: false), Guest, false),
            ("watching host", Watching(frame: Lan(world: _won, hosting: true)), Host, true),
            ("watching guest", Watching(frame: Lan(world: _won, hosting: false)), Guest, false),
        ];
        foreach ((string role, CampaignViewFrame frame, string? note, bool mayContinue) in roles)
        {
            OutcomeView card = OutcomeState.Of(frame: frame, copy: _english);
            (card.Card, card.Title, card.Note).ShouldBe(expected: (true, "Victory", note), customMessage: role);
            card.Lines.ShouldBe(expected: ["All portals destroyed on day 9.", Warning], customMessage: role);
            card.Buttons.ShouldBe(expected: mayContinue ? [OutcomeButton.Continue, OutcomeButton.MainMenu]
                    : [OutcomeButton.MainMenu], customMessage: role);
        }
    }

    /// <summary>
    /// The same world gives the same card however often it comes. A closed card never comes back, neither with a later
    /// world nor after a restore, and a restored open one shows again.
    /// </summary>
    [Fact]
    public void Card_RepeatedAndRestoredWorld_StaysTheSame()
    {
        CampaignViewFrame[] frames = [.. Enumerable.Range(start: 0, count: 20).Select(selector: step =>
                Solo(world: _won with { Elapsed = step }) with { Now = step * 16 })];
        frames.Select(selector: frame => OutcomeState.Of(frame: frame, copy: _english)).Distinct()
                .ShouldHaveSingleItem().Card.ShouldBeTrue();
        FoundationSession session = CampVictoryTests.Ready();
        CampVictoryTests.Destroy(session: session);
        OutcomeView open = Seen(session: session);
        open.Card.ShouldBeTrue();
        Seen(session: PortalDefenseTests.Restored(session: session)).ShouldBe(expected: open);
        session.DismissVictory(bindingId: "local").ShouldBeTrue();
        Seen(session: session).ShouldBe(expected: new OutcomeView());
        FoundationSession restored = PortalDefenseTests.Restored(session: session);
        Seen(session: restored).ShouldBe(expected: new OutcomeView());
        restored.Step(elapsedMilliseconds: 1000);
        Seen(session: restored).ShouldBe(expected: new OutcomeView());
    }

    /// <summary>The frame record says exactly what the card shows.</summary>
    [Fact]
    public void Report_Card_EqualsTheView()
    {
        foreach (bool hosting in new[] { true, false })
        {
            OutcomeReport report = OutcomeState.Of(frame: Lan(world: _won, hosting: hosting), copy: _english).Report;
            (report.Card, report.Screen, report.Day, report.EarlierVictoryDay, report.MayContinue).ShouldBe(
                    expected: (true, false, 9, null, hosting));
            report.Causes.ShouldBeEmpty();
        }

        OutcomeReport none = OutcomeState.Of(frame: Solo(world: new CampaignWorld { Exists = true }), copy: _english)
                .Report;
        (none.Card, none.Screen, none.Day, none.MayContinue).ShouldBe(expected: (false, false, null, false));
    }

    /// <summary>With the usual texts the card has the rectangle of the contract for each role.</summary>
    [Fact]
    public void Layout_EachRole_MeetsTheContractRectangle()
    {
        (int lines, int buttons, bool spectator, InventoryModelRect frame)[] roles =
        [
            (3, 2, false, new InventoryModelRect(x: 424, y: 160, width: 432, height: 192)),
            (4, 2, false, new InventoryModelRect(x: 424, y: 160, width: 432, height: 216)),
            (4, 1, false, new InventoryModelRect(x: 424, y: 160, width: 432, height: 216)),
            (4, 2, true, new InventoryModelRect(x: 512, y: 160, width: 416, height: 216)),
            (4, 1, true, new InventoryModelRect(x: 512, y: 160, width: 416, height: 216)),
        ];
        foreach ((int lines, int buttons, bool spectator, InventoryModelRect frame) in roles)
        {
            OutcomeLayout card = Card(widths: [.. _widths.Take(count: lines)], lines: [.. _lines.Take(count: lines)],
                    buttons: [.. Enumerable.Repeat(element: 104.0, count: buttons)], spectator: spectator);
            card.Frame.ShouldBe(expected: frame);
            card.Tops.ShouldBe(expected: [.. _tops.Take(count: lines)]);
            int half = spectator ? 184 : 192;
            card.Buttons.ShouldBe(expected: [.. Enumerable.Range(start: 0, count: buttons).Select(selector: index =>
                    new InventoryModelRect(x: 16 + (index * (half + 16)), y: frame.Height - 64, width: half,
                            height: 48))]);
        }
    }

    /// <summary>
    /// Longer texts first widen the card, around the middle or for a spectator to the right, and then make it higher.
    /// Buttons that do not fit side by side stack. A higher hint or a roster over the card moves it down.
    /// </summary>
    [Fact]
    public void Layout_LongText_GrowsAndStacks()
    {
        ImmutableArray<double> widths = [190, 440.5, 460, 330];
        Card(widths: widths, lines: _lines, buttons: [104, 104], spectator: false).Frame.ShouldBe(
                expected: new InventoryModelRect(x: 404, y: 160, width: 473, height: 216));
        ImmutableArray<double> buttons = [390, 410];
        OutcomeLayout wide = Card(widths: [500, 900, 1300, 1000], lines: [1, 2, 3, 2], buttons: buttons,
                spectator: false);
        wide.Frame.ShouldBe(expected: new InventoryModelRect(x: 360, y: 160, width: 560, height: 352));
        wide.Tops.ShouldBe(expected: [16, 48, 96, 168]);
        wide.Buttons.ShouldBe(expected: [new InventoryModelRect(x: 16, y: 224, width: 528, height: 48),
            new InventoryModelRect(x: 16, y: 288, width: 528, height: 48)]);
        OutcomeLayout watched = Card(widths: [500, 900, 1300, 1000], lines: [2, 2, 3, 2], buttons: buttons,
                spectator: true);
        watched.Frame.ShouldBe(expected: new InventoryModelRect(x: 512, y: 160, width: 560, height: 384));
        Card(widths: _widths, lines: _lines, buttons: [193, 104], spectator: false).Frame.Width.ShouldBe(expected: 434);
        OutcomeLayout.CardTop(right: 856, hint: 133, notice: null, roster: null).ShouldBe(expected: 160);
        OutcomeLayout.CardTop(right: 856, hint: 157, notice: null, roster: null).ShouldBe(expected: 165);
        OutcomeLayout.CardTop(right: 1072, hint: null, notice: null, roster: (932, 172)).ShouldBe(expected: 180);
        OutcomeLayout.CardTop(right: 928, hint: null, notice: null, roster: (932, 172)).ShouldBe(expected: 160);
    }

    /// <summary>While the notice of a transferred control shows, the card starts 8 px below it and then goes back.
    /// </summary>
    [Fact]
    public void Layout_TransferNotice_StaysReadable()
    {
        OutcomeLayout.CardTop(right: 856, hint: 133, notice: 183, roster: null).ShouldBe(expected: 191);
        OutcomeLayout.CardTop(right: 856, hint: 133, notice: null, roster: null).ShouldBe(expected: 160);
        OutcomeLayout.CardTop(right: 856, hint: 157, notice: 207, roster: null).ShouldBe(expected: 215);
        OutcomeLayout.CardTop(right: 856, hint: null, notice: 183, roster: null).ShouldBe(expected: 191);
    }

    /// <summary>E149: each pixel at the edge of the card has one owner, and a hidden card has none.</summary>
    [Fact]
    public void Phase08_E149_CardEdge_BelongsToOneOwner()
    {
        InventoryModelRect card = Card(widths: [.. _widths.Take(count: 3)], lines: [.. _lines.Take(count: 3)],
                buttons: [104, 104], spectator: false).Frame;
        (double x, double y, bool covered)[] points =
        [
            (424, 160, true), (855, 351, true), (855.9, 351.9, true), (640, 250, true),
            (423, 160, false), (424, 159, false), (856, 160, false), (424, 352, false), (423.9, 200, false),
        ];
        foreach ((double x, double y, bool covered) in points)
        {
            OutcomePointer.Covers(card: card, x: x, y: y).ShouldBe(expected: covered, customMessage: x + "," + y);
        }

        OutcomePointer.Covers(card: default, x: 0, y: 0).ShouldBeFalse(customMessage: "no card");
    }

    /// <summary>
    /// Everything that marks a target asks for the pointer as the inventory may use it: over the card there is none, so
    /// a new drawing or a confirmed amount marks no slot either.
    /// </summary>
    [Fact]
    public void Pointer_OverTheCard_MarksNothing()
    {
        (double x, double y) free = OutcomePointer.Allowed(covered: false, x: 640, y: 250);
        free.ShouldBe(expected: (640, 250));
        OutcomePointer.Marks(x: free.x, y: free.y).ShouldBeTrue();
        (double x, double y) covered = OutcomePointer.Allowed(covered: true, x: 640, y: 250);
        OutcomePointer.Marks(x: covered.x, y: covered.y).ShouldBeFalse();
        covered.x.ShouldBeLessThan(expected: 0);
        covered.y.ShouldBeLessThan(expected: 0);
    }

    /// <summary>
    /// Over the card a moved bag window holds its place, nothing is marked and a release has no target. The real drag
    /// ends without a request and leaves the item alone.
    /// </summary>
    [Fact]
    public void Pointer_DragOverTheCard_KeepsTheItem()
    {
        (bool covered, bool release, bool bag, bool hold, bool outside)[] cases =
        [
            (false, false, false, false, false), (false, false, true, false, false), (false, true, false, false, false),
            (false, true, true, false, false), (true, false, false, false, true), (true, false, true, true, false),
            (true, true, false, false, true), (true, true, true, false, true),
        ];
        foreach ((bool covered, bool release, bool bag, bool hold, bool outside) in cases)
        {
            OutcomePointer.Decide(covered: covered, release: release, bag: bag).ShouldBe(expected: (hold, outside),
                    customMessage: covered + " " + release + " " + bag);
        }

        (FoundationSession session, FoundationInventoryInteraction inventory) = Dragging();
        RunInventory before = session.Inventory;
        inventory.Release(placement: new InventoryModelPlacement(reason: "Outside")).ShouldBeNull();
        inventory.Drag.ShouldBeNull();
        session.Inventory.ShouldBeSameAs(expected: before);
    }

    /// <summary>
    /// E151: a victory, an open panel, a drag and the refusal of a squad come in one frame. The card shows, and the
    /// panel, the drag and the message of the rally stay as they are.
    /// </summary>
    [Fact]
    public void VictoryDuringADrag_ChangesNothingElse()
    {
        (_, FoundationInventoryInteraction inventory) = Dragging();
        InventoryModelPreview drag = inventory.Drag.ShouldNotBeNull();
        var panels = new Panels { CapturesWorld = true };
        var workspace = new CampaignWorkspace(panels: panels, interrupt: () => { });
        var prompt = new RallyPrompt(copy: _english);
        workspace.Observe(frame: Solo(world: _open));
        prompt.Observe(offer: _offer, control: 7, now: 0);
        prompt.Track(terms: prompt.Press(now: 0).ShouldNotBeNull(), receipt: (5, "Pending"), now: 0);

        CampaignViewFrame frame = Solo(world: _won) with { Now = 16, PanelOpen = true };
        workspace.Observe(frame: frame);
        prompt.Observe(offer: _offer, control: 7, now: 16);
        prompt.Resolve(feedback: (5, "InsufficientMoney", false), now: 16);
        OutcomeState.Of(frame: frame, copy: _english).Card.ShouldBeTrue();
        (workspace.CardShown, workspace.Covers, workspace.MapOpen, panels.CapturesWorld).ShouldBe(
                expected: (true, false, false, true));
        workspace.PanelsConnected(canDrive: true, waitingForHost: false).ShouldBeTrue();
        inventory.Drag.ShouldBeSameAs(expected: drag);
        inventory.Open.ShouldBeTrue();
        RallyView rally = prompt.Show(now: 16).ShouldNotBeNull();
        rally.Refused.ShouldBeTrue();
        rally.Message.ShouldNotBeNull().ShouldStartWith(expected: "Squad not sent: ");
    }

    /// <summary>
    /// A press on the card gives no attack and no draw, also when the pointer leaves the card with the button down. A
    /// press beside the card belongs to the world until its release, also while the pointer crosses the card.
    /// </summary>
    [Fact]
    public void Press_OnTheCard_NeverFights()
    {
        foreach (string weapon in new[] { "IT-07", "IT-03" })
        {
            var input = new FoundationInput();
            var attack = new FoundationAttackInput();
            Press(input: input, x: 500, y: 200);
            input.TakeClick(world: true).ShouldBeFalse(customMessage: weapon);
            for (int frame = 0; frame < 30; frame++)
            {
                attack.Hold(held: input.AttackHeld, aim: (frame, 0), actor: Fighter(weapon: weapon),
                        elapsed: frame * 16, now: frame * 16).ShouldBeNull(customMessage: weapon);
            }

            input.Mouse(pressed: false);
            attack.Hold(held: input.AttackHeld, aim: (1, 2), actor: Fighter(weapon: weapon), elapsed: 500, now: 500)
                    .ShouldBeNull(customMessage: weapon);
            Press(input: input, x: 900, y: 200);
            input.TakeClick(world: true).ShouldBeTrue(customMessage: weapon);
            input.AttackHeld.ShouldBeTrue(customMessage: weapon);
        }

        var blade = new FoundationAttackInput();
        blade.Press(aim: (1, 2), actor: Fighter(weapon: "IT-03"), now: 0).kind.ShouldBe(expected: "attack");
        blade.Hold(held: true, aim: (3, 4), actor: Fighter(weapon: "IT-03", strike: (0, 600)), elapsed: 100, now: 100)
                .ShouldBeNull();
        blade.Hold(held: true, aim: (3, 4), actor: Fighter(weapon: "IT-03"), elapsed: 600, now: 600)
                .ShouldBe(expected: ("attack", (3, 4)));
        var bow = new FoundationAttackInput();
        bow.Press(aim: (1, 2), actor: Fighter(weapon: "IT-07"), now: 0).kind.ShouldBe(expected: "draw");
        bow.Hold(held: false, aim: (3, 4), actor: Fighter(weapon: "IT-07"), elapsed: 600, now: 600)
                .ShouldBe(expected: ("attack", (3, 4)));
    }

    /// <summary>Each true cause has its line, the main building first, and the day is the day of the defeat.</summary>
    [Fact]
    public void Defeat_EachCause_HasItsLine()
    {
        const string Main = "The main building was destroyed.";
        const string People = "No living survivors are left.";
        (bool main, bool people, string[] lines, string[] names)[] causes =
        [
            (true, false, [Main], ["MainDestroyed"]),
            (false, true, [People], ["NoSurvivors"]),
            (true, true, [Main, People], ["MainDestroyed", "NoSurvivors"]),
        ];
        foreach ((bool main, bool people, string[] lines, string[] names) in causes)
        {
            OutcomeView screen = OutcomeState.Of(frame: Solo(world: Lost(main: main, people: people)), copy: _english);
            (screen.Screen, screen.Card, screen.Title, screen.Note, screen.Day, screen.EarlierVictoryDay).ShouldBe(
                    expected: (true, false, "The camp has fallen", null, 12, null));
            screen.Lines.ShouldBe(expected: ["Day 12", .. lines, Next]);
            screen.Report.Causes.ShouldBe(expected: names);
            (screen.Report.Screen, screen.Report.Day, screen.Report.MayContinue).ShouldBe(expected: (true, 12, false));
        }
    }

    /// <summary>A victory before the defeat keeps its line with its own day; without one there is no such line.
    /// </summary>
    [Fact]
    public void Defeat_EarlierVictory_IsNamed()
    {
        OutcomeView screen = OutcomeState.Of(frame: Solo(world: Lost(main: true, people: false, victory: 9)),
                copy: _english);
        screen.Lines.ShouldBe(expected: ["Day 12", "The main building was destroyed.",
            "Victory on day 9 stays recorded.", Next]);
        (screen.Report.Day, screen.Report.EarlierVictoryDay).ShouldBe(expected: (12, 9));
        OutcomeState.Of(frame: Solo(world: Lost(main: true, people: false)), copy: _english).Lines.ShouldBe(
                expected: ["Day 12", "The main building was destroyed.", Next]);
    }

    /// <summary>
    /// E148: in each state every role gets exactly one surface with its own buttons. Continue and New run are only for
    /// the player who owns the session, and a panel or the map changes nothing on the card.
    /// </summary>
    [Fact]
    public void Phase08_E148_EachRoleAndState_HasItsActions()
    {
        (string role, bool owner, Func<CampaignWorld, CampaignViewFrame> frame)[] roles =
        [
            ("solo", true, Solo),
            ("host", true, world => Lan(world: world, hosting: true)),
            ("guest", false, world => Lan(world: world, hosting: false)),
            ("watching host", true, world => Watching(frame: Lan(world: world, hosting: true))),
            ("watching guest", false, world => Watching(frame: Lan(world: world, hosting: false))),
        ];
        foreach ((string role, bool owner, Func<CampaignWorld, CampaignViewFrame> frame) in roles)
        {
            foreach (string state in new[] { "card", "card and panel", "card and map" })
            {
                CampaignWorkspace workspace = Workspace(panel: state is "card and panel");
                workspace.Observe(frame: frame(arg: _open));
                workspace.Observe(frame: frame(arg: _open));
                bool map = state is "card and map" && workspace.Handle(command: InputWorkspaceCommand.Map);
                CampaignViewFrame won = frame(arg: _won) with { MapOpen = map, PanelOpen = state is "card and panel" };
                workspace.Observe(frame: won);
                OutcomeView card = OutcomeState.Of(frame: won, copy: _english);
                (card.Card, card.Screen, workspace.CardShown, workspace.MapOpen).ShouldBe(
                        expected: (true, false, true, state is "card and map"), customMessage: role + ", " + state);
                card.Buttons.ShouldBe(expected: owner ? [OutcomeButton.Continue, OutcomeButton.MainMenu]
                        : [OutcomeButton.MainMenu], customMessage: role + ", " + state);
                workspace.Observe(frame: frame(arg: Lost(main: true, people: false, victory: 9)));
                (workspace.CardShown, workspace.MapOpen, workspace.Covers).ShouldBe(expected: (false, false, true),
                        customMessage: role + ", " + state);
            }

            OutcomeView lost = OutcomeState.Of(frame: frame(arg: Lost(main: true, people: false)), copy: _english);
            (lost.Card, lost.Screen).ShouldBe(expected: (false, true), customMessage: role);
            lost.Buttons.ShouldBe(expected: owner
                    ? [OutcomeButton.NewRun, OutcomeButton.LoadSave, OutcomeButton.MainMenu]
                    : [OutcomeButton.MainMenu], customMessage: role);
            lost.Note.ShouldBe(expected: role is "solo" ? null : owner
                    ? "Each choice ends this session for every player." : "Only the host can start a new run.",
                    customMessage: role);
            lost.Lines.Contains(value: Next, comparer: StringComparer.Ordinal).ShouldBe(expected: owner,
                    customMessage: role);
        }
    }

    /// <summary>
    /// E151: a defeat wins over a victory, whether the card is open, closed, or closed too late. In a real run the
    /// late Continue is refused and only the defeat shows, also after a restore.
    /// </summary>
    [Fact]
    public void Phase08_E151_DefeatWithVictoryOrContinue_ShowsOnlyTheDefeat()
    {
        foreach (bool dismissed in new[] { true, false })
        {
            CampaignWorld world = Lost(main: true, people: true, victory: 9, dismissed: dismissed);
            OutcomeView both = OutcomeState.Of(frame: Solo(world: world with { VictoryShown = true }), copy: _english);
            (both.Card, both.Screen, both.Day).ShouldBe(expected: (false, true, 12));
        }

        FoundationSession session = CampVictoryTests.Ready();
        CampVictoryTests.Destroy(session: session);
        Seen(session: session).Card.ShouldBeTrue();
        CampDefeatTests.Batter(session: session, health: 0);
        session.Step(elapsedMilliseconds: 50);
        session.DismissVictory(bindingId: "local").ShouldBeFalse();
        OutcomeView lost = Seen(session: session);
        (lost.Card, lost.Screen, lost.EarlierVictoryDay).ShouldBe(expected: (false, true, 1));
        lost.Causes.ShouldBe(expected: ["MainDestroyed"]);
        Seen(session: PortalDefenseTests.Restored(session: session)).ShouldBe(expected: lost);
    }

    /// <summary>
    /// The buttons of the defeat open 500 ms after this client first saw it, and the first one gets the focus in that
    /// frame only. Later worlds do not start the wait again; an empty start value, as after a reset, does.
    /// </summary>
    [Fact]
    public void Defeat_Guard_OpensAfterHalfASecond()
    {
        OutcomeView screen = OutcomeState.Of(frame: Solo(world: Lost(main: true, people: false)), copy: _english);
        OutcomeState.Guard(before: default, screen: false, now: 9000).ShouldBe(expected: (null, false, false));
        (long? seen, bool open, bool focus) guard = OutcomeState.Guard(before: default, screen: true, now: 1000);
        guard.ShouldBe(expected: (1000, false, false));
        guard = OutcomeState.Guard(before: (guard.seen, guard.open), screen: true, now: 1499);
        guard.ShouldBe(expected: (1000, false, false));
        OutcomeState.Request(view: screen, button: OutcomeButton.NewRun, open: guard.open).ShouldBe(
                expected: CampaignRequest.None);
        guard = OutcomeState.Guard(before: (guard.seen, guard.open), screen: true, now: 1500);
        guard.ShouldBe(expected: (1000, true, true));
        OutcomeState.Request(view: screen, button: OutcomeButton.NewRun, open: guard.open).ShouldBe(
                expected: CampaignRequest.NewRun);
        OutcomeState.Request(view: screen, button: OutcomeButton.LoadSave, open: guard.open).ShouldBe(
                expected: CampaignRequest.LoadSave);
        OutcomeState.Request(view: screen, button: OutcomeButton.LoadSave, open: false).ShouldBe(
                expected: CampaignRequest.None);
        OutcomeState.Request(view: screen, button: OutcomeButton.MainMenu, open: guard.open).ShouldBe(
                expected: CampaignRequest.MainMenu);
        OutcomeState.Request(view: screen, button: OutcomeButton.Continue, open: guard.open).ShouldBe(
                expected: CampaignRequest.None);
        OutcomeState.Guard(before: (guard.seen, guard.open), screen: true, now: 1516).ShouldBe(
                expected: (1000, true, false));
        OutcomeState.Guard(before: default, screen: true, now: 1516).ShouldBe(expected: (1516, false, false));
    }

    /// <summary>
    /// The defeat stays in the middle of the screen. A guest has one wide button; two buttons share the width and stack
    /// when one of them needs more.
    /// </summary>
    [Fact]
    public void Layout_Defeat_StaysCentred()
    {
        var tallest = OutcomeLayout.Defeat(lines: [1, 1, 1, 1, 1, 1, 1], causes: 2, buttons: [104, 104]);
        tallest.Frame.ShouldBe(expected: new InventoryModelRect(x: 344, y: 204, width: 592, height: 312));
        tallest.Tops.ShouldBe(expected: [24, 72, 96, 120, 152, 176, 200]);
        tallest.Buttons.ShouldBe(expected: [new InventoryModelRect(x: 24, y: 240, width: 264, height: 48),
            new InventoryModelRect(x: 304, y: 240, width: 264, height: 48)]);
        var guest = OutcomeLayout.Defeat(lines: [1, 1, 1, 1], causes: 1, buttons: [104]);
        guest.Frame.ShouldBe(expected: new InventoryModelRect(x: 344, y: 240, width: 592, height: 240));
        guest.Tops.ShouldBe(expected: [24, 72, 96, 128]);
        guest.Buttons.ShouldBe(expected: [new InventoryModelRect(x: 24, y: 168, width: 544, height: 48)]);
        var stacked = OutcomeLayout.Defeat(lines: [2, 1, 2, 2, 2, 2, 2], causes: 2, buttons: [265, 104]);
        stacked.Frame.ShouldBe(expected: new InventoryModelRect(x: 344, y: 92, width: 592, height: 536));
        stacked.Buttons.ShouldBe(expected: [new InventoryModelRect(x: 24, y: 400, width: 544, height: 48),
            new InventoryModelRect(x: 24, y: 464, width: 544, height: 48)]);
    }

    /// <summary>
    /// The three buttons of an owner stand side by side with 168 px each. When one text needs more, all three stack at
    /// the full width.
    /// </summary>
    [Fact]
    public void Layout_DefeatWithThreeButtons_StandsInOneRow()
    {
        var beside = OutcomeLayout.Defeat(lines: [1, 1, 1, 1, 1, 1, 1], causes: 2, buttons: [104, 168, 120]);
        beside.Frame.ShouldBe(expected: new InventoryModelRect(x: 344, y: 204, width: 592, height: 312));
        beside.Buttons.ShouldBe(expected: [new InventoryModelRect(x: 24, y: 240, width: 168, height: 48),
            new InventoryModelRect(x: 208, y: 240, width: 168, height: 48),
            new InventoryModelRect(x: 392, y: 240, width: 168, height: 48)]);
        var stacked = OutcomeLayout.Defeat(lines: [1, 1, 1, 1], causes: 1, buttons: [104, 168.5, 120]);
        stacked.Buttons.ShouldBe(expected: [new InventoryModelRect(x: 24, y: 168, width: 544, height: 48),
            new InventoryModelRect(x: 24, y: 232, width: 544, height: 48),
            new InventoryModelRect(x: 24, y: 296, width: 544, height: 48)]);
        OutcomeState.TextId(button: OutcomeButton.LoadSave).ShouldBe(expected: "outcome.load");
    }

    /// <summary>
    /// New run leaves in the frame of the request and starts nothing in it. It starts once, in the same mode, when the
    /// old session is closed, and never when the player began something else in between.
    /// </summary>
    [Fact]
    public void Request_NewRun_StartsInTheSameModeAfterTheOldRunClosed()
    {
        foreach (bool hosting in new[] { false, true })
        {
            int left = 0;
            List<bool> started = [];
            var choice = new OutcomeChoice(leave: () => left++, start: started.Add,
                    load: () => throw new InvalidOperationException(message: "the Load screen"));
            choice.Step(request: CampaignRequest.NewRun, hosting: hosting, closed: true, busy: true);
            (left, started.Count).ShouldBe(expected: (1, 0));
            for (int frame = 0; frame < 5; frame++)
            {
                choice.Step(request: CampaignRequest.None, hosting: !hosting, closed: false, busy: false);
            }

            started.ShouldBeEmpty();
            for (int frame = 0; frame < 5; frame++)
            {
                choice.Step(request: CampaignRequest.None, hosting: !hosting, closed: true, busy: false);
            }

            (left, started.ShouldHaveSingleItem()).ShouldBe(expected: (1, hosting));
            choice.Step(request: CampaignRequest.NewRun, hosting: hosting, closed: true, busy: true);
            choice.Step(request: CampaignRequest.None, hosting: hosting, closed: false, busy: false);
            choice.Step(request: CampaignRequest.None, hosting: hosting, closed: true, busy: true);
            choice.Step(request: CampaignRequest.None, hosting: hosting, closed: true, busy: false);
            (left, started.Count).ShouldBe(expected: (2, 1));
        }
    }

    /// <summary>
    /// Load save waits like New run until the old session is closed. Then the Load screen opens once, and never after
    /// the player began something else.
    /// </summary>
    [Fact]
    public void Request_LoadSave_OpensTheListAfterTheOldRunClosed()
    {
        (int left, int loaded) = (0, 0);
        var choice = new OutcomeChoice(leave: () => left++, load: () => loaded++,
                start: _ => throw new InvalidOperationException(message: "a new run"));
        choice.Step(request: CampaignRequest.LoadSave, hosting: true, closed: true, busy: true);
        (left, loaded, choice.Waits).ShouldBe(expected: (1, 0, true));
        choice.Step(request: CampaignRequest.None, hosting: false, closed: false, busy: false);
        (loaded, choice.Waits).ShouldBe(expected: (0, true));
        choice.Step(request: CampaignRequest.None, hosting: false, closed: true, busy: false);
        choice.Step(request: CampaignRequest.None, hosting: false, closed: true, busy: false);
        (left, loaded, choice.Waits).ShouldBe(expected: (1, 1, false));
        choice.Step(request: CampaignRequest.LoadSave, hosting: false, closed: true, busy: true);
        choice.Step(request: CampaignRequest.None, hosting: false, closed: true, busy: true);
        choice.Step(request: CampaignRequest.None, hosting: false, closed: true, busy: false);
        (left, loaded, choice.Waits).ShouldBe(expected: (2, 1, false));
    }

    /// <summary>
    /// The place of New run on the defeat screen crosses a button of the start menu, and the start menu shows while the
    /// old session closes. So a second click would press that button and the new run would never start (U-94). Until
    /// the new run starts, the choice says that it waits, and the scene root lets no click and no key through.
    /// </summary>
    [Fact]
    public void Request_NewRun_WaitsWithoutInput()
    {
        var defeat = OutcomeLayout.Defeat(lines: [1, 1, 1, 1], causes: 1, buttons: [104, 104, 104]);
        InventoryModelRect place = defeat.Buttons[index: 0];
        InventoryModelRect newRun = place with { X = place.X + defeat.Frame.X, Y = place.Y + defeat.Frame.Y };
        MenuButton(name: "Settings").Intersects(other: newRun).ShouldBeTrue();

        var choice = new OutcomeChoice(leave: () => { }, start: _ => { }, load: () => { });
        choice.Waits.ShouldBeFalse();
        choice.Step(request: CampaignRequest.NewRun, hosting: true, closed: true, busy: true);
        choice.Waits.ShouldBeTrue();
        choice.Step(request: CampaignRequest.None, hosting: true, closed: false, busy: false);
        choice.Waits.ShouldBeTrue();
        choice.Step(request: CampaignRequest.None, hosting: true, closed: true, busy: false);
        choice.Waits.ShouldBeFalse();
        choice.Step(request: CampaignRequest.MainMenu, hosting: true, closed: true, busy: true);
        choice.Waits.ShouldBeFalse(customMessage: "the menu itself takes input at once");
    }

    /// <summary>Main menu leaves once and never starts a run; without a request nothing happens.</summary>
    [Fact]
    public void Request_MainMenu_LeavesOnceAndStartsNothing()
    {
        int left = 0;
        int started = 0;
        var choice = new OutcomeChoice(leave: () => left++, start: _ => started++, load: () => started++);
        choice.Step(request: CampaignRequest.None, hosting: true, closed: true, busy: true);
        choice.Step(request: CampaignRequest.None, hosting: true, closed: true, busy: false);
        (left, started).ShouldBe(expected: (0, 0));
        choice.Step(request: CampaignRequest.MainMenu, hosting: true, closed: true, busy: true);
        for (int frame = 0; frame < 100; frame++)
        {
            choice.Step(request: CampaignRequest.None, hosting: true, closed: true, busy: false);
        }

        (left, started).ShouldBe(expected: (1, 0));
    }

    /// <summary>Main menu on the card asks first, because play goes on. After a defeat nothing asks.</summary>
    [Fact]
    public void Request_MainMenu_AsksOnlyBeforeADefeat()
    {
        OutcomeChoice.AsksFirst(request: CampaignRequest.MainMenu, defeated: false).ShouldBeTrue();
        OutcomeChoice.AsksFirst(request: CampaignRequest.MainMenu, defeated: true).ShouldBeFalse();
        foreach (bool defeated in new[] { true, false })
        {
            OutcomeChoice.AsksFirst(request: CampaignRequest.NewRun, defeated: defeated).ShouldBeFalse();
            OutcomeChoice.AsksFirst(request: CampaignRequest.LoadSave, defeated: defeated).ShouldBeFalse();
            OutcomeChoice.AsksFirst(request: CampaignRequest.None, defeated: defeated).ShouldBeFalse();
        }
    }

    /// <summary>A guest whose host leaves first after a defeat reads in the menu when the camp fell.</summary>
    [Fact]
    public void HostLeft_AfterADefeat_NamesTheDay()
    {
        OutcomeState.Farewell(reason: HostEnded, defeatDay: 7, copy: _english).ShouldBe(
                expected: "The camp fell on day 7. The host ended the session.");
        CampVictoryTests.Ready().ShouldSatisfyAllConditions(session =>
        {
            CampDefeatTests.Batter(session: session, health: 0);
            session.Step(elapsedMilliseconds: 50);
            FoundationRunReadback lost = Public(session: session);
            OutcomeState.DefeatDay(readback: lost, before: null).ShouldBe(expected: 1);
            OutcomeState.DefeatDay(readback: null, before: 1).ShouldBe(expected: 1, customMessage: "host gone");
        });
    }

    /// <summary>Without a defeat the delivered text stays, and so does the text of every other reason.</summary>
    [Fact]
    public void HostLeft_WithoutADefeat_KeepsTheDeliveredText()
    {
        OutcomeState.Farewell(reason: HostEnded, defeatDay: null, copy: null).ShouldBe(
                expected: "The host ended the session.");
        foreach (string reason in new[] { "Connection lost.", "Join timed out.", "Full: no place.", "Something else" })
        {
            OutcomeState.Farewell(reason: reason, defeatDay: 7, copy: _english).ShouldBe(
                    expected: FoundationCopy.Error(reason: reason));
        }
    }

    /// <summary>The world of the next run has no defeat, so it empties the remembered day.</summary>
    [Fact]
    public void HostLeft_NewSession_ForgetsTheOldDay()
    {
        int? day = OutcomeState.DefeatDay(readback: Public(session: CampVictoryTests.Ready()), before: 7);
        day.ShouldBeNull();
        OutcomeState.Farewell(reason: HostEnded, defeatDay: day, copy: _english).ShouldBe(
                expected: FoundationCopy.Error(reason: HostEnded));
        using var broken = JsonDocument.Parse(json: """{"Outcome":{"DefeatDay":"7"}}""");
        OutcomeState.DefeatDay(readback: new FoundationRunReadback(roster: Public(session: CampVictoryTests.Ready())
                .Roster, world: broken.RootElement, views: [], feedback: null), before: 7).ShouldBeNull();
    }

    /// <summary>
    /// A guest that loses its connection after the defeat has no world, but the defeat stays known, so the defeat
    /// screen stays until the host is given up. The next run starts without it.
    /// </summary>
    [Fact]
    public void AfterDefeat_ConnectionDrops_KeepsTheDefeat()
    {
        var room = new SurvivorsPublicationTests.Room(read: CampCoherenceTests.Packaged);
        FoundationCoordinator guest = room.Join(sender: 2);
        var workspace = new CampaignWorkspace(panels: new Panels(), interrupt: () => { });
        Known(workspace: workspace, guest: guest).Defeated.ShouldBeFalse();
        CampDefeatTests.Batter(session: room.Host.Session.ShouldNotBeNull(), health: 0);
        for (int pulse = 0; pulse < 8; pulse++)
        {
            room.Exchange(sender: 2, guest: guest, elapsed: 250);
        }

        CampaignWorld shown = Known(workspace: workspace, guest: guest);
        shown.Defeated.ShouldBeTrue();
        guest.Link.Connection.ShouldNotBeNull().Close();
        guest.Update(elapsedMilliseconds: 250);
        guest.Error.ShouldBeEmpty();
        guest.ReadRunRender().ShouldBeNull();
        CampaignWorld kept = Known(workspace: workspace, guest: guest);
        kept.Defeated.ShouldBeTrue();
        kept.Outcome.ShouldBe(expected: shown.Outcome);
        kept.Exists.ShouldBeFalse();
        workspace.Reset();
        Known(workspace: workspace, guest: guest).Defeated.ShouldBeFalse();
    }

    /// <summary>The reason a guest gets when its host closes the session.</summary>
    private const string HostEnded = "The host ended the session. Host or join another session.";
    private const string Next = "Load a save, start a new run or return to the main menu.";
    private const string Warning = "Victory recorded. Living zombies can still threaten the camp.";

    /// <summary>The packaged English texts, read once for all tests.</summary>
    private static readonly FoundationCampCopy _english = FoundationCampCopy.Parse(catalog: File.ReadAllBytes(
            path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game/content/text/en.json")),
            catalogId: "TXT-01");

    /// <summary>The widths of the usual card texts and their lines: title, day, warning and note.</summary>
    private static readonly ImmutableArray<double> _widths = [82, 262, 454, 356];
    private static readonly ImmutableArray<int> _lines = [1, 1, 2, 1];
    private static readonly ImmutableArray<int> _tops = [16, 48, 72, 120];

    private static readonly CampaignWorld _open = new() { Exists = true };

    /// <summary>A squad that can leave now for 25 money.</summary>
    private static readonly RallyOfferView _offer = new()
    {
        Row = new RallyRow
        {
            Id = "left.rally",
            Side = "Left",
            X = -9000,
            Stationed = 8,
            Ready = 8,
            Needed = 8,
            Melee = 8,
            Next = "left.portal.1",
            State = "None",
        },
        Price = 25,
        Send = "Accepted",
        Recall = "SquadReturning",
        Money = 25,
    };

    /// <summary>A run that was won on day 9 and goes on.</summary>
    private static readonly CampaignWorld _won = World(outcome: new OutcomeRow
    {
        VictoryAt = 7_000_000,
        VictoryDay = 9,
    });

    /// <summary>Gives a world with an outcome and the two flags that the reader derives from it.</summary>
    private static CampaignWorld World(OutcomeRow outcome)
    {
        return new CampaignWorld
        {
            Exists = true,
            Outcome = outcome,
            Defeated = outcome.DefeatAt is not null,
            VictoryShown = outcome is { VictoryAt: not null, Dismissed: false, DefeatAt: null },
        };
    }

    /// <summary>Gives a run that was lost on day 12, with a victory on an earlier day if one is given.</summary>
    private static CampaignWorld Lost(bool main, bool people, int? victory = null, bool dismissed = false)
    {
        return World(outcome: new OutcomeRow
        {
            VictoryAt = victory is null ? null : 7_000_000,
            VictoryDay = victory,
            Dismissed = dismissed,
            DefeatAt = 9_000_000,
            DefeatDay = 12,
            MainDestroyed = main,
            NoSurvivors = people,
        });
    }

    private static CampaignWorkspace Workspace(bool panel)
    {
        return new CampaignWorkspace(panels: new Panels { CapturesWorld = panel }, interrupt: () => { });
    }

    /// <summary>Gets the place of a button of the start menu at 16:9, from the scene file.</summary>
    private static InventoryModelRect MenuButton(string name)
    {
        string[] lines = File.ReadAllLines(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/foundation/Foundation.tscn"));
        int left = 640 + Offset(lines: lines, node: "\"Menu\"", side: "left");
        int top = Offset(lines: lines, node: "\"Menu\"", side: "top");
        string node = "\"" + name + "\" type=\"Button\" parent=\"Menu\"";
        int x = Offset(lines: lines, node: node, side: "left");
        int y = Offset(lines: lines, node: node, side: "top");
        int right = Offset(lines: lines, node: node, side: "right");
        int bottom = Offset(lines: lines, node: node, side: "bottom");
        return new InventoryModelRect(x: left + x, y: top + y, width: right - x, height: bottom - y);
    }

    private static int Offset(string[] lines, string node, string side)
    {
        string key = "offset_" + side + " = ";
        IEnumerable<string> rows = lines.SkipWhile(predicate: line => !line.StartsWith(value: "[node name=" + node,
                comparisonType: StringComparison.Ordinal));
        return (int)double.Parse(s: rows.First(predicate: line => line.StartsWith(value: key,
                comparisonType: StringComparison.Ordinal))[key.Length..], provider: CultureInfo.InvariantCulture);
    }

    /// <summary>Lays the card out as the view does, without anything above it.</summary>
    private static OutcomeLayout Card(ImmutableArray<double> widths, ImmutableArray<int> lines,
            ImmutableArray<double> buttons, bool spectator)
    {
        int width = OutcomeLayout.CardWidth(texts: widths, buttons: buttons, spectator: spectator);
        return OutcomeLayout.Card(lines: lines, buttons: buttons, width: width, top: OutcomeLayout.CardTop(right: 0,
                hint: 133, notice: null, roster: null), spectator: spectator);
    }

    /// <summary>Starts to drag an equipped knife in the open inventory of a real run.</summary>
    private static (FoundationSession session, FoundationInventoryInteraction inventory) Dragging()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem knife = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        var inventory = new FoundationInventoryInteraction();
        inventory.Show(external: false);
        inventory.Begin(item: SurvivorsInventoryInteractionTests.Read(session: session, id: knife.Id), external: false,
                token: 0, split: false).ShouldBeTrue();
        return (session, inventory);
    }

    /// <summary>Presses the button at a point as the scene root does while the solo card shows.</summary>
    private static void Press(FoundationInput input, double x, double y)
    {
        input.Mouse(pressed: !OutcomePointer.Covers(card: new InventoryModelRect(x: 424, y: 160, width: 432,
                height: 192), x: x, y: y));
    }

    private static EquipmentProjectionSubject Fighter(string weapon, (double start, double end)? strike = null)
    {
        return new EquipmentProjectionSubject(id: "survivor-01", body: "CH-01", at: (0, 0), facing: 1,
                layers: [new EquipmentProjectionLayer(slot: "left", item: weapon, broken: false)], crowned: false,
                hostile: false, movement: "idle", strikeAt: strike?.start, strikeUntil: strike?.end,
                arrowReady: weapon is "IT-07");
    }

    private static CampaignViewFrame Solo(CampaignWorld world)
    {
        return new CampaignViewFrame
        {
            World = world,
            Survivor = "survivor-01",
            Generation = 7,
            Hosting = true,
            Connected = true,
        };
    }

    private static CampaignViewFrame Lan(CampaignWorld world, bool hosting)
    {
        return Solo(world: world) with { Hosting = hosting, Lan = true };
    }

    private static CampaignViewFrame Watching(CampaignViewFrame frame)
    {
        return frame with { Survivor = null, Generation = 0, Spectator = true };
    }

    /// <summary>Starts a real solo run in which only the last portal stands.</summary>
    private static FoundationCoordinator Solo()
    {
        var solo = new FoundationCoordinator(playerId: "p1", label: "Host");
        solo.Start(host: false, read: SurvivorsLoadTests.Resource);
        solo.Update(elapsedMilliseconds: 0);
        CampOrderTests.Seed(session: SurvivorsPublicationTests.Session(coordinator: solo), edit: root =>
        {
            foreach (string id in CampVictoryTests.Five)
            {
                Fall(rows: CampaignRootTests.Rows(root: root, name: "Portals"), id: id, change: row =>
                {
                    row["Health"] = 0;
                    row["DestroyedAt"] = 0;
                });
                Fall(rows: CampSeamTests.Rows(root: root, section: "Territory", name: "Portals"), id: id,
                        change: row => row["Active"] = false);
            }
        });
        return solo;
    }

    private static void Fall(JsonArray rows, string id, Action<JsonNode> change)
    {
        change(obj: rows.Single(predicate: row => StringComparer.Ordinal.Equals(x: row?["Id"]?.GetValue<string>(),
                y: id)).ShouldNotBeNull());
    }

    /// <summary>Gives what the player of a coordinator sees now.</summary>
    private static OutcomeView Shown(FoundationCoordinator coordinator)
    {
        return OutcomeState.Of(frame: Solo(world: CampaignWorld.Read(readback: coordinator.ReadRunRender(),
                binding: coordinator.BindingId)), copy: _english);
    }

    /// <summary>Gives the world that the campaign views of a guest may use now.</summary>
    private static CampaignWorld Known(CampaignWorkspace workspace, FoundationCoordinator guest)
    {
        return workspace.Known(world: CampaignWorld.Read(readback: guest.ReadRunRender(), binding: guest.BindingId));
    }

    /// <summary>Gives the public world of a session as its solo player reads it.</summary>
    private static FoundationRunReadback Public(FoundationSession session)
    {
        (Core.Snapshot.FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        return new FoundationRunReadback(roster: roster, world: world, views: [], feedback: null);
    }

    /// <summary>Gives what a solo player of a session sees now.</summary>
    private static OutcomeView Seen(FoundationSession session)
    {
        return OutcomeState.Of(frame: Solo(world: CampaignWorld.Read(readback: Public(session: session),
                binding: "local")), copy: _english);
    }

    /// <summary>Stands in for the inventory: it only says whether it is open.</summary>
    private sealed class Panels : IInputWorkspace
    {
        public bool CapturesWorld { get; internal init; }

        public bool Handle(InputWorkspaceCommand command)
        {
            return CapturesWorld;
        }
    }
}
