using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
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
}
