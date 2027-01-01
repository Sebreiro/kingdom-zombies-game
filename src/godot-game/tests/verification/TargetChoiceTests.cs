using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.TargetWorld;
using Command = KingdomZombies.Foundation.InputWorkspaceCommand;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what an interaction finds, in which order the list shows it, and that one press never does more than the
/// player sees (R21, E-46 to E-48).
/// </summary>
[Trait("Tier", "1")]
public sealed class TargetChoiceTests
{
    /// <summary>A rally and a tower are two targets, whichever is nearer.</summary>
    [Theory]
    [InlineData(-9000)]
    [InlineData(-10_000)]
    [InlineData(-9500)]
    public void Find_RallyAndTower_GivesBoth(long actor)
    {
        Ids(world: Beside(actor: actor)).ShouldBe(expected: ["Rally left.rally 1", "Site left.tower.1 1"]);
    }

    /// <summary>With two targets one press opens the list and does nothing else.</summary>
    [Fact]
    public void Press_TwoTargets_OnlyOpens()
    {
        var panels = new TargetRecording();
        CampaignWorkspace workspace = Workspace(panels: panels, world: Beside(), send: Never);
        workspace.Handle(command: Command.Interact).ShouldBeTrue();
        panels.Seen.ShouldBeEmpty();
        workspace.CapturesWorld.ShouldBeFalse(customMessage: "the survivor can go on walking");
        (workspace.Choice.Open, workspace.Choice.Focus).ShouldBe(expected: (true, 0));
        Texts(choice: workspace.Choice).ShouldBe(expected: ["Send squad · 25 money", "Tower 1 (left)"]);
    }

    /// <summary>A rally alone sends at once and no window opens.</summary>
    [Fact]
    public void Press_OneRallyRow_SendsAsToday()
    {
        int sent = 0;
        var panels = new TargetRecording();
        CampaignWorkspace workspace = Workspace(panels: panels, world: Build(rally: -9000), send: () => ++sent > 0);
        workspace.Handle(command: Command.Interact).ShouldBeTrue();
        (sent, workspace.Choice.Open, panels.Seen.Count).ShouldBe(expected: (1, false, 0));
    }

    /// <summary>A site alone gets the key without a list and without an aim.</summary>
    [Fact]
    public void Press_OneSite_OpensAsToday()
    {
        var panels = new TargetRecording();
        FoundationRunReadback world = Build(sites: [("left.tower.1", -10_000)]);
        CampaignWorkspace workspace = Workspace(panels: panels, world: world, send: Never);
        _ = workspace.Handle(command: Command.Interact);
        panels.Seen.ShouldBe(expected: [(Command.Interact, null)]);
        Model model = Camp(world: world);
        model.DecideSite(command: Command.Interact, workspaceOpen: false).ShouldBe(expected: CampWindowSiteRoute.Open);
        model.SiteState.ShowSite(epoch: Epoch).ShouldBeTrue();
        model.Site.ShouldBe(expected: "left.tower.1");
    }

    /// <summary>The rally row sends the offer that the row showed, once, and a second press finds no list.</summary>
    [Fact]
    public void Choose_Rally_SendsTheShownOffer()
    {
        var sent = new List<string>();
        var panels = new TargetRecording();
        RallyPrompt prompt = Prompt(offer: Offer(price: 25));
        CampaignWorkspace workspace = Workspace(panels: panels, world: Beside(), send: () =>
        {
            sent.Add(item: prompt.Press(now: 0).ShouldNotBeNull().Request.GetRawText());
            return true;
        });
        _ = workspace.Handle(command: Command.Interact);
        _ = workspace.Handle(command: Command.Interact);
        sent.ShouldBe(expected: ["""{"Rally":"left.rally","Price":25,"Target":"left.portal.1"}"""]);
        workspace.Choice.Open.ShouldBeFalse();
        panels.Seen.ShouldBeEmpty();
    }

    /// <summary>The third row opens the second tower and not the nearest one.</summary>
    [Fact]
    public void Choose_Site_OpensThatSite()
    {
        FoundationRunReadback world = Build(main: true, sites: [("left.tower.2", -9000), ("left.tower.1", -10_000)]);
        Model model = Camp(world: world);
        var panels = new TargetRecording { Seer = aim => model.Aim = aim, Site = model };
        CampaignWorkspace workspace = Workspace(panels: panels, world: world, send: Never);
        _ = workspace.Handle(command: Command.Interact);
        Ids(world: world).ShouldBe(expected: ["Camp main 1", "Site left.tower.1 1", "Site left.tower.2 1"]);
        workspace.Choice.Move(step: 1);
        workspace.Choice.Move(step: 1);
        _ = workspace.Handle(command: Command.Interact);
        model.Site.ShouldBe(expected: "left.tower.2", customMessage: "also at the main building");
        model.Aim.ShouldBeNull();
    }

    /// <summary>A chosen target decides at the main building, where the window would open else.</summary>
    [Theory]
    [InlineData("Camp", "None", "Open")]
    [InlineData("Site", "Open", "Delegate")]
    [InlineData("Nearby", "None", "Delegate")]
    public void Aim_AtTheMainBuilding_DecidesTheRoute(string kind, string site, string window)
    {
        Model model = Camp(world: Build(main: true, sites: [("left.tower.1", -10_000)]));
        model.Aim = new TargetRow { Kind = Enum.Parse<TargetKind>(value: kind), Id = "left.tower.1" };
        model.DecideSite(command: Command.Interact, workspaceOpen: false).ToString().ShouldBe(expected: site);
        model.Decide(command: Command.Interact, workspaceOpen: false).ToString().ShouldBe(expected: window);
    }

    /// <summary>The bag lies between the list and the panels. It hands the aim on, also while it opens.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Aim_PassesTheBag(bool opening)
    {
        var panels = new TargetRecording();
        var bag = new FoundationBagWorkspace(panels: panels, halt: () => 0, submit: _ => { });
        _ = bag.Observe(control: (Epoch, true), actor: null, elapsed: 0, deeds: 0, now: 0);
        if (opening)
        {
            _ = bag.Handle(command: Command.Inventory);
            bag.Opening.ShouldBeTrue();
        }

        var workspace = new CampaignWorkspace(panels: bag, interrupt: bag.Stop);
        var row = new TargetRow { Kind = TargetKind.Nearby, Id = TargetRow.NearbyId, Enabled = true };
        workspace.Use(row: row);
        panels.Seen.ShouldBe(expected: [(Command.Interact, row)]);
        (panels.Aim, bag.Aim, bag.Opening).ShouldBe(expected: (null, null, false));
    }

    /// <summary>Opening and closing end every held button once; between them the world has its input.</summary>
    [Fact]
    public void OpenAndClose_EachEndsTheHeldButtons()
    {
        var captured = new List<bool>();
        CampaignWorkspace workspace = Workspace(panels: new TargetRecording(), world: Beside(), send: Never);
        workspace.Changed = () => captured.Add(item: workspace.CapturesWorld);
        _ = workspace.Handle(command: Command.Interact);
        captured.ShouldBe(expected: [true, false]);
        _ = workspace.Handle(command: Command.Escape);
        captured.ShouldBe(expected: [true, false, true, false]);
    }

    /// <summary>E-46: the distance has no part in the order, and neither has the order of the source.</summary>
    [Fact]
    public void Phase09_E046_SameDistance_BothInFixedOrder()
    {
        foreach (bool reversed in new[] { false, true })
        {
            Ids(world: Build(rally: -9000, sites: [("left.tower.1", -10_000)], reversed: reversed))
                    .ShouldBe(expected: ["Rally left.rally 1", "Site left.tower.1 1"]);
            Ids(world: Build(sites: [("b.tower", -10_000), ("a.tower", -10_000)], reversed: reversed))
                    .ShouldBe(expected: ["Site a.tower 1", "Site b.tower 1"]);
        }
    }

    /// <summary>E-47: with nothing open Escape is left to the in-run menu; an open list takes it and only closes.
    /// </summary>
    [Fact]
    public void Phase09_E047_EscapeWithNothingOpen_OpensTheRunMenu()
    {
        CampaignWorkspace workspace = Workspace(panels: new TargetRecording(), world: Beside(), send: Never);
        workspace.Handle(command: Command.Escape).ShouldBeFalse();
        _ = workspace.Handle(command: Command.Interact);
        workspace.Handle(command: Command.Escape).ShouldBeTrue();
        workspace.Choice.Open.ShouldBeFalse();
        workspace.Handle(command: Command.Escape).ShouldBeFalse(customMessage: "the next one opens the menu");
    }

    /// <summary>E-48: the rows stay while the player walks from one target to the other.</summary>
    [Fact]
    public void Phase09_E048_SameTargets_KeepTheOrder()
    {
        (string id, long x)[] sites = [("left.tower.1", -10_000), ("left.wall.1", -9400), ("a.tower", -9400)];
        ImmutableArray<TargetRow> first = Rows(world: Build(rally: -9000, sites: sites));
        first.Select(selector: row => row.Id).ShouldBe(expected: ["left.rally", "left.tower.1", "a.tower",
            "left.wall.1"]);
        for (int step = 0; step < 200; step++)
        {
            (string id, long x)[] shuffled = [.. sites.Skip(count: step % 3), .. sites.Take(count: step % 3)];
            Rows(world: Build(actor: -10_000 + (step * 5), rally: -9000, sites: shuffled, reversed: step % 2 == 0))
                    .ShouldBe(expected: first, customMessage: "step " + step);
        }
    }

    /// <summary>The stash belongs to the main building and is no target of its own.</summary>
    [Fact]
    public void Count_MainWithOneSurvivor_IsTwo()
    {
        Ids(world: Build(main: true, nearby: [_stash, ("Survivor", "survivor-02")]))
                .ShouldBe(expected: ["Camp main 1", "Nearby nearby 1"]);
        Ids(world: Build(main: true, nearby: [_stash])).ShouldBe(expected: ["Camp main 1"]);
        Ids(world: Build(main: true, nearby: [("Pile", "41")], total: 33, page: 2))
                .ShouldBe(expected: ["Camp main 1", "Nearby nearby 32"], customMessage: "the stash is on page 1");
    }

    /// <summary>Bodies alone are one target, so the delivered list opens at once.</summary>
    [Fact]
    public void Count_OnlyPeopleAndItems_IsOneTarget()
    {
        FoundationRunReadback bodies = Build(nearby: [("Corpse", "1"), ("Corpse", "2"), ("Corpse", "3")]);
        Ids(world: bodies).ShouldBe(expected: ["Nearby nearby 3"]);
        var panels = new TargetRecording();
        CampaignWorkspace workspace = Workspace(panels: panels, world: bodies, send: Never);
        _ = workspace.Handle(command: Command.Interact);
        (workspace.Choice.Open, panels.Seen.Single()).ShouldBe(expected: (false, (Command.Interact, null)));
    }

    /// <summary>The row counts all pages and not the rows of the first one.</summary>
    [Fact]
    public void Count_Of70_ShowsAll()
    {
        FoundationRunReadback world = Build(main: true, nearby: [_stash, ("Corpse", "1")], total: 71);
        Rows(world: world)[index: 1].Text.ShouldBe(expected: "People and items nearby (70)");
    }

    /// <summary>
    /// The host still holds the stash, because the last window closed before its answer came. The window for people and
    /// items opens the only body all the same. What the window offers itself stays open.
    /// </summary>
    [Fact]
    public void Opening_HostHoldsWhatIsNotOffered_OpensTheOnlyOne()
    {
        (string, string) body = ("Corpse", "7");
        InventoryInputRules.Opening(offered: [body], count: 1, held: _stash).ShouldBe(expected: body);
        InventoryInputRules.Opening(offered: [body], count: 1, held: null).ShouldBe(expected: body);
        InventoryInputRules.Opening(offered: [body], count: 1, held: body).ShouldBeNull();
        InventoryInputRules.Opening(offered: [body], count: 2, held: null).ShouldBeNull();
        InventoryInputRules.Opening(offered: [], count: 0, held: _stash).ShouldBeNull();
    }

    /// <summary>
    /// The window for people and items never has the stash, neither in its list nor in its number, so one body opens at
    /// once. Every other window has what it had.
    /// </summary>
    [Fact]
    public void People_OneBodyAtTheMainBuilding_OpensTheBody()
    {
        (string, string)[] one = [_stash, ("Corpse", "7")];
        (string, string)[] two = [_stash, ("Corpse", "7"), ("Corpse", "8")];
        InventoryInputRules.Offered(loot: false, nearby: one, people: true).ShouldBe(expected: [("Corpse", "7")]);
        InventoryInputRules.Count(loot: false, people: true, nearby: one, total: 2).ShouldBe(expected: 1);
        InventoryInputRules.Offered(loot: false, nearby: two, people: true)
                .ShouldBe(expected: [("Corpse", "7"), ("Corpse", "8")]);
        InventoryInputRules.Count(loot: false, people: true, nearby: two, total: 3).ShouldBe(expected: 2);
        InventoryInputRules.Offered(loot: false, nearby: one).ShouldBe(expected: one);
        InventoryInputRules.Count(loot: false, people: false, nearby: one, total: 2).ShouldBe(expected: 2);
        InventoryInputRules.Offered(loot: true, nearby: one).ShouldBe(expected: [("Corpse", "7")]);
        InventoryInputRules.Count(loot: true, people: false, nearby: one, total: 2).ShouldBe(expected: 1);
    }

    /// <summary>
    /// N-02: a guest reads names, offers and numbers and nothing else. The rows come from the views of the host.
    /// </summary>
    [Fact]
    public void Rows_OfAGuest_HaveNamesOffersAndNumbersOnly()
    {
        Rows(world: Build(main: true, rally: -9000, sites: [("left.tower.1", -10_000), ("left.tower.2", -9000)],
                nearby: [_stash, ("Survivor", "survivor-02"), ("Pile", "run.pile.4")]))
                .Select(selector: row => row.Text).ShouldBe(expected: ["Main building", "Send squad · 25 money",
                    "Tower 2 (left)", "Tower 1 (left)", "People and items nearby (2)"]);
    }

    /// <summary>When the focused row goes, the row in its place gets the focus.</summary>
    [Theory]
    [InlineData("a b c", 1, "a c", "c")]
    [InlineData("a b c", 2, "a b", "b")]
    [InlineData("a b c", 1, "a", "a")]
    [InlineData("a b", 1, "n a b", "b")]
    [InlineData("a b c", 0, "b c", "b")]
    public void Row_Goes_FocusTakesItsPlace(string before, int focus, string after, string focused)
    {
        var choice = new TargetChoice();
        choice.Show(rows: Named(ids: before));
        choice.Point(kind: default, id: before.Split(separator: ' ')[focus]).ShouldBeTrue();
        choice.Show(rows: Named(ids: after));
        choice.Rows[index: choice.Focus].Id.ShouldBe(expected: focused);
    }

    /// <summary>Without a row the list closes.</summary>
    [Fact]
    public void Rows_AllGone_ClosesSilently()
    {
        FoundationRunReadback world = Beside();
        CampaignWorkspace workspace = Workspace(panels: new TargetRecording(), world: world, send: Never);
        _ = workspace.Handle(command: Command.Interact);
        workspace.Choice.Observe(frame: Frame(), rows: []);
        workspace.Choice.Open.ShouldBeFalse();
    }

    /// <summary>One row that is left is not chosen by itself.</summary>
    [Fact]
    public void Rows_OneLeft_Stays()
    {
        CampaignWorkspace workspace = Workspace(panels: new TargetRecording(), world: Beside(), send: Never);
        _ = workspace.Handle(command: Command.Interact);
        workspace.Choice.Observe(frame: Frame(), rows: Rows(world: Build(rally: -9000)));
        (workspace.Choice.Open, workspace.Choice.Rows.Length).ShouldBe(expected: (true, 1));
    }

    /// <summary>Everything that takes the control or the screen closes the list.</summary>
    [Theory]
    [InlineData("nothing", true)]
    [InlineData("death", false)]
    [InlineData("another survivor", false)]
    [InlineData("silent host", false)]
    [InlineData("defeat", false)]
    [InlineData("panel", false)]
    [InlineData("map", false)]
    [InlineData("spectator", false)]
    public void Closes_WhenControlIsLost(string cause, bool open)
    {
        CampaignWorkspace workspace = Workspace(panels: new TargetRecording(), world: Beside(), send: Never);
        _ = workspace.Handle(command: Command.Interact);
        CampaignViewFrame frame = Frame();
        workspace.Choice.Observe(frame: cause switch
        {
            "death" => frame with { Survivor = null, Generation = 0 },
            "another survivor" => frame with { Survivor = "survivor-02", Generation = Epoch + 1 },
            "silent host" => frame with { Connected = false },
            "defeat" => frame with { World = frame.World with { Defeated = true } },
            "panel" => frame with { PanelOpen = true },
            "map" => frame with { MapOpen = true },
            "spectator" => frame with { Spectator = true },
            _ => frame,
        }, rows: workspace.Choice.Rows);
        workspace.Choice.Open.ShouldBe(expected: open);
    }

    /// <summary>A changed offer shows at once and can be used after a second.</summary>
    [Fact]
    public void RallyRow_ChangedOffer_WaitsOneSecond()
    {
        RallyPrompt prompt = Prompt(offer: Offer(price: 25));
        RallyOfferView before = Offer(price: 25);
        prompt.Observe(offer: before with
        {
            Recall = "Accepted",
            Row = before.Row with { State = "Out", Order = "assault.left.1", Target = "left.portal.1", Out = 8 },
        }, control: Epoch, now: 5000);
        foreach ((long now, bool usable) in new[] { (5999L, false), (6000L, true) })
        {
            TargetRow row = Rows(world: Beside(), offer: prompt.Show(now: now, several: true))[index: 0];
            (row.Text, row.Enabled).ShouldBe(expected: ("Recall squad · free", usable));
        }
    }

    /// <summary>An offer that cannot be used says why, and the other rows work.</summary>
    [Fact]
    public void RallyRow_Blocked_ShowsTheReason()
    {
        RallyView? blocked = Prompt(offer: Offer(price: 25, money: 24)).Show(now: 0, several: true);
        var choice = new TargetChoice();
        choice.Show(rows: Rows(world: Beside(), offer: blocked));
        (choice.Focus, choice.Rows[index: 0].Enabled, choice.Rows[index: 0].Text).ShouldBe(expected: (0, false,
                "Send squad · 25 money\nNeed 25 carried money; you carry 24."));
        choice.Take(find: () => throw new InvalidOperationException(), copy: English, send: Never,
                use: _ => Never()).ShouldBeNull();
        choice.Open.ShouldBeTrue();
        choice.Move(step: 1);
        choice.Choose().ShouldNotBeNull().Id.ShouldBe(expected: "left.tower.1", customMessage: "the others work");
    }

    /// <summary>A target that has just gone gives its text and nothing is done.</summary>
    [Theory]
    [InlineData(0, "Camp")]
    [InlineData(1, "Rally")]
    [InlineData(2, "Site")]
    [InlineData(3, "Nearby")]
    public void Choose_TargetJustGone_ShowsTheDeliveredText(int row, string kind)
    {
        string? notice = kind switch
        {
            "Camp" => "Main building out of reach. Move closer and press E to reopen the camp.",
            "Rally" => "You are out of reach.",
            "Site" => "Tower 1 (left) is out of reach. Move closer to reopen.",
            _ => null,
        };
        FoundationRunReadback world = Build(main: true, rally: -9000, sites: [("left.tower.1", -10_000)],
                nearby: [_stash, ("Corpse", "7")]);
        var used = new List<TargetKind>();
        var choice = new TargetChoice();
        choice.Show(rows: Rows(world: world));
        choice.Point(kind: choice.Rows[index: row].Kind, id: choice.Rows[index: row].Id).ShouldBeTrue();
        choice.Rows[index: row].Kind.ToString().ShouldBe(expected: kind);
        choice.Take(find: () => [], copy: English, send: Never, use: target => used.Add(item: target.Kind))
                .ShouldBe(expected: notice);
        used.ShouldBe(expected: notice is null ? [TargetKind.Nearby] : []);
        choice.Open.ShouldBeFalse();
    }

    /// <summary>The focus goes from each end to the other.</summary>
    [Fact]
    public void Focus_Wraps()
    {
        var choice = new TargetChoice();
        choice.Move(step: 1);
        choice.Focus.ShouldBe(expected: 0, customMessage: "a closed list has no focus to move");
        choice.Show(rows: Named(ids: "a b c"));
        choice.Move(step: -1);
        choice.Focus.ShouldBe(expected: 2);
        choice.Move(step: 1);
        choice.Focus.ShouldBe(expected: 0);
    }

    /// <summary>Building places stand in the order of their places.</summary>
    [Fact]
    public void Sites_FromLeftToRight()
    {
        Ids(world: Build(sites: [("a", -8000), ("b", -10_000), ("c", -9000)])).ShouldBe(expected: ["Site b 1",
            "Site c 1", "Site a 1"]);
    }

    /// <summary>The list changes its side at two different places, so it does not jump.</summary>
    [Theory]
    [InlineData(567, 200, 656)]
    [InlineData(568, 200, 200)]
    [InlineData(607, 656, 656)]
    [InlineData(608, 656, 200)]
    [InlineData(607, 200, 200)]
    [InlineData(567, 656, 656)]
    public void Place_KeepsItsSide(int screen, int present, int expected)
    {
        TargetChoice.Place(screenX: screen, present: present).ShouldBe(expected: expected);
    }

    /// <summary>The camera stops at the ends of the world, so the figure leaves the middle there.</summary>
    [Fact]
    public void Place_AtBothEndsOfTheWorld_KeepsTheSurvivorVisible()
    {
        const double End = FoundationSpectator.TravelLimitSubunits;
        double limit = FoundationSpectator.CameraLimitPixels * 1000 / FoundationSpectator.PixelsPerUnit;
        foreach ((double at, int left) in new[] { (-End, 656), (0, 200), (End, 200) })
        {
            double screen = TargetChoice.Screen(at: at, camera: Math.Clamp(value: at, min: -limit, max: limit),
                    width: 1280);
            InventoryModelRect frame = TargetLayout.Frame(left: TargetChoice.Place(screenX: screen, present: 200),
                    shown: 220, viewWidth: 1280);
            (frame.X, frame.Y + frame.Height).ShouldBe(expected: (left, 596));
            (screen + 48 <= frame.X || screen - 48 >= frame.X + frame.Width).ShouldBeTrue(customMessage: "at " + at);
        }
    }

    /// <summary>
    /// The victory card stays below a list of any length, on both sides. A rally prompt that reaches into the list
    /// gives way, and the one with our texts does not reach it.
    /// </summary>
    [Fact]
    public void OpenList_NeverHidesTheVictoryCard()
    {
        InventoryModelRect card = OutcomeLayout.Card(lines: [1, 2, 2], buttons: [100, 100], width: 432, top: 160,
                spectator: false).Frame;
        InventoryModelRect list = TargetLayout.Frame(left: TargetLayout.Left, shown: 220, viewWidth: 1280);
        foreach (int left in new[] { TargetLayout.Left, TargetLayout.Right })
        {
            foreach (int rows in new[] { 2, 4, 5 })
            {
                InventoryModelRect open = TargetLayout.Frame(left: left, shown: TargetLayout.Row(lines: 1) * rows,
                        viewWidth: 1280);
                TargetLayout.Hides(panel: "OutcomeCard", at: card, list: open).ShouldBeFalse(customMessage: rows
                        + " rows at " + left);
            }
        }

        card.Intersects(other: list).ShouldBeTrue(customMessage: "five rows do reach the card");
        TargetLayout.Hides(panel: "RallyPanel", at: new InventoryModelRect(x: 320, y: 140, width: 640, height: 96),
                list: list).ShouldBeFalse(customMessage: "the prompt with our texts");
        TargetLayout.Hides(panel: "RallyPanel", at: new InventoryModelRect(x: 320, y: 140, width: 640, height: 260),
                list: list).ShouldBeTrue(customMessage: "a prompt with much longer texts");
    }

    /// <summary>Five rows show, and the row with the focus is always one of them.</summary>
    [Fact]
    public void SevenTargets_Scroll()
    {
        ImmutableArray<int> rows = [.. Enumerable.Repeat(element: TargetLayout.Row(lines: 1), count: 7)];
        TargetLayout.Shown(rows: rows).ShouldBe(expected: 220);
        var choice = new TargetChoice();
        choice.Show(rows: Named(ids: "a b c d e f g"));
        int scroll = 0;
        int[] steps = [1, 1, 1, 1, 1, 1, 1, -1];
        int[] places = [.. steps.Select(selector: step =>
        {
            choice.Move(step: step);
            return scroll = TargetLayout.Scroll(present: scroll, rows: rows, focus: choice.Focus);
        })];
        places.ShouldBe(expected: [0, 0, 0, 0, 44, 88, 0, 88]);
        TargetLayout.At(y: 219, scroll: scroll, rows: rows).ShouldBe(expected: 6);
        TargetLayout.At(y: 0, scroll: scroll, rows: rows).ShouldBe(expected: 2);
        TargetLayout.At(y: 220, scroll: scroll, rows: rows).ShouldBeNull();
        TargetLayout.Shown(rows: [44, 68, 44]).ShouldBe(expected: 156, customMessage: "a wrapped text needs more");
        TargetLayout.Shown(rows: [124, 124, 44, 44, 44, 124]).ShouldBe(expected: 388, customMessage: "below the HUD");
    }

    /// <summary>With several targets the hint counts them and names the key in use; with one it is the hint of it.
    /// </summary>
    [Fact]
    public void Hint_TwoTargets_ShowsTheCount()
    {
        Model tower = Camp(world: Build(sites: [("left.tower.1", -10_000)]));
        tower.ReachId.ShouldBe(expected: "camp.hint.site");
        Camp(world: Build(main: true)).ReachId.ShouldBe(expected: "camp.hint.main");
        Camp(world: Build(rally: -9000)).ReachId.ShouldBeNull(customMessage: "the prompt speaks");
        Model two = Camp(world: Beside());
        Model three = Camp(world: Build(main: true, rally: -9000, sites: [("left.tower.1", -10_000)]));
        foreach ((Model model, string text) in new[] { (two, "2 things in reach (F)."),
            (three, "3 things in reach (F).") })
        {
            model.ReachId.ShouldBe(expected: "target.hint");
            ControlBindingsTests.Words.Current(text: TargetText.Hint(copy: English,
                    count: model.Current.ShouldNotBeNull().Targets),
                    interact: "F", inventory: "I").ShouldBe(expected: text);
        }

        three.Show(epoch: Epoch);
        three.ReachId.ShouldBeNull(customMessage: "an open window has no hint");
    }

    /// <summary>A rally alone keeps the key in its line.</summary>
    [Fact]
    public void Prompt_Alone_HasTheKey()
    {
        RallyView view = Prompt(offer: Offer(price: 25)).Show(now: 0).ShouldNotBeNull();
        (view.Action, view.CanPress).ShouldBe(expected: ("E: Send squad · 25 money", true));
    }

    /// <summary>Beside another target the line has no key. The offer can be used at the same time as without one.
    /// </summary>
    [Fact]
    public void Prompt_WithAnotherTarget_HasNoKey()
    {
        RallyPrompt prompt = Prompt(offer: Offer(price: 25));
        RallyView view = prompt.Show(now: 0, several: true).ShouldNotBeNull();
        (view.Action, view.CanPress).ShouldBe(expected: ("Send squad · 25 money", true));
        RallyOfferView before = Offer(price: 25);
        prompt.Observe(offer: before with
        {
            Recall = "Accepted",
            Row = before.Row with { State = "Out", Order = "assault.left.1", Target = "left.portal.1", Out = 8 },
        }, control: Epoch, now: 5000);
        foreach (long now in new[] { 5000L, 5999, 6000 })
        {
            RallyView alone = prompt.Show(now: now).ShouldNotBeNull();
            RallyView beside = prompt.Show(now: now, several: true).ShouldNotBeNull();
            (alone.CanPress, beside.CanPress).ShouldBe(expected: (now == 6000, now == 6000));
            (alone.Action, beside.Action).ShouldBe(expected: (now == 6000 ? "E: Recall squad · free"
                    : "Recall squad · free", "Recall squad · free"));
            beside.ShouldBe(expected: alone with { Action = beside.Action });
        }
    }

    /// <summary>In 60 worlds the hint, the prompt and the key agree whether there is a choice.</summary>
    [Fact]
    public void Same_RuleForHintPromptAndKey()
    {
        (string id, long x)[] towers = [("left.tower.1", -10_000), ("left.tower.2", -9000)];
        int worlds = 0;
        foreach (bool main in new[] { false, true })
        {
            foreach (bool rally in new[] { false, true })
            {
                for (int mix = 0; mix < 15; mix++, worlds++)
                {
                    (string, string)[] people = [.. Enumerable.Range(start: 1, count: mix / 3).Select(
                            selector: index => ("Corpse", index.ToString(provider: null)))];
                    FoundationRunReadback world = Build(main: main, rally: rally ? -9000 : null,
                            sites: towers[..(mix % 3)], nearby: main ? [_stash, .. people] : people);
                    int count = (main ? 1 : 0) + (rally ? 1 : 0) + (mix % 3) + (mix / 3 > 0 ? 1 : 0);
                    CampaignViewFrame frame = Frame() with
                    {
                        Targets = TargetChoice.Find(readback: world, epoch: Epoch, survivor: Owner),
                    };
                    Model model = Camp(world: world);
                    model.Current.ShouldNotBeNull().Targets.ShouldBe(expected: count);
                    CampaignWorkspace workspace = Workspace(panels: new TargetRecording(), world: world,
                            send: () => true);
                    _ = workspace.Handle(command: Command.Interact);
                    bool keyless = Prompt(offer: Offer(price: 25)).Show(now: 0, several: frame.Several)?.Action
                            is "Send squad · 25 money";
                    (model.ReachId is "target.hint", keyless, workspace.Choice.Open).ShouldBe(
                            expected: (count > 1, count > 1, count > 1), customMessage: "world " + worlds);
                }
            }
        }

        worlds.ShouldBe(expected: 60);
    }

    /// <summary>The nearby row of the stash, which the host sends first.</summary>
    private static readonly (string kind, string id) _stash = ("Stash", "foundation.stash");

    private static ImmutableArray<TargetRow> Named(string ids)
    {
        return [.. ids.Split(separator: ' ').Select(selector: id => new TargetRow { Id = id, Enabled = true })];
    }
}
