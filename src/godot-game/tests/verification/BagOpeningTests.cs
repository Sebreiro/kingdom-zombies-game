using System.Collections.Generic;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Inventory;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves when the own inventory shows after its key, and what cancels it before that.</summary>
[Trait("Tier", "1")]
public sealed class BagOpeningTests
{
    /// <summary>The window waits until the published bag has been open for the opening time of the run clock.</summary>
    [Fact]
    public void Opening_PublishedBag_ShowsAfterTheOpeningTime()
    {
        var opening = new BagOpening();
        opening.Phase.ShouldBe(expected: BagPhase.Closed);
        opening.Begin(actor: Subject(bagAt: null, open: false), deeds: 3, now: 5000);
        opening.Phase.ShouldBe(expected: BagPhase.Opening);
        Advance(opening: opening, actor: Subject(bagAt: null, open: false), elapsed: 9990, now: 5010)
                .ShouldBe(expected: BagPhase.Opening);
        EquipmentProjectionSubject open = Subject(bagAt: 10000, open: true);
        Advance(opening: opening, actor: open, elapsed: 10549, now: 5560).ShouldBe(expected: BagPhase.Opening);
        Advance(opening: opening, actor: open, elapsed: 10550, now: 5561).ShouldBe(expected: BagPhase.Open);
    }

    /// <summary>
    /// A lost or refused request, a missing survivor row and a run clock that stands still only delay the window.
    /// </summary>
    [Fact]
    public void Opening_WithoutAnAnswer_ShowsAfterThePatience()
    {
        foreach (EquipmentProjectionSubject? actor in new[] { null, Subject(bagAt: null, open: false),
            Subject(bagAt: 100, open: false), Subject(bagAt: 700, open: true) })
        {
            var opening = new BagOpening();
            opening.Begin(actor: null, deeds: 3, now: 5000);
            Advance(opening: opening, actor: actor, elapsed: 700, now: 5899).ShouldBe(expected: BagPhase.Opening);
            Advance(opening: opening, actor: actor, elapsed: 700, now: 5900).ShouldBe(expected: BagPhase.Open);
        }
    }

    /// <summary>
    /// A guest that opens its bag again right after closing it still sees the old open bag; that one does not count.
    /// </summary>
    [Fact]
    public void Opening_OlderBag_IsNotTheNewOne()
    {
        EquipmentProjectionSubject old = Subject(bagAt: 1000, open: true);
        var opening = new BagOpening();
        opening.Begin(actor: old, deeds: 3, now: 5000);
        Advance(opening: opening, actor: old, elapsed: 9000, now: 5020).ShouldBe(expected: BagPhase.Opening);
        Advance(opening: opening, actor: Subject(bagAt: 9010, open: false), elapsed: 9020, now: 5040)
                .ShouldBe(expected: BagPhase.Opening);
        EquipmentProjectionSubject renewed = Subject(bagAt: 9030, open: true);
        Advance(opening: opening, actor: renewed, elapsed: 9579, now: 5600).ShouldBe(expected: BagPhase.Opening);
        Advance(opening: opening, actor: renewed, elapsed: 9580, now: 5601).ShouldBe(expected: BagPhase.Open);
    }

    /// <summary>The host closes the bag, or the survivor gets something else to do: the window never shows.</summary>
    [Fact]
    public void Opening_ClosedBagOrDeed_Cancels()
    {
        var closed = new BagOpening();
        closed.Begin(actor: null, deeds: 3, now: 5000);
        Advance(opening: closed, actor: Subject(bagAt: 100, open: true), elapsed: 200, now: 5100)
                .ShouldBe(expected: BagPhase.Opening);
        Advance(opening: closed, actor: Subject(bagAt: 300, open: false), elapsed: 300, now: 5200)
                .ShouldBe(expected: BagPhase.Closed);
        Advance(opening: closed, actor: Subject(bagAt: 300, open: false), elapsed: 3000, now: 9000)
                .ShouldBe(expected: BagPhase.Closed);

        var busy = new BagOpening();
        busy.Begin(actor: null, deeds: 3, now: 5000);
        Advance(opening: busy, actor: Subject(bagAt: 100, open: true), elapsed: 900, now: 5950, deeds: 4)
                .ShouldBe(expected: BagPhase.Closed);
    }

    /// <summary>
    /// The inventory key lets go of everything, opens the bag at once and shows the window later. The host closing the
    /// bag does not take an open window away; the key closes it through the panels.
    /// </summary>
    [Fact]
    public void Workspace_InventoryKey_OpensTheBagThenTheWindow()
    {
        (FoundationBagWorkspace bag, Panels panels, List<string> log) = Start();
        bag.Handle(command: InputWorkspaceCommand.Inventory).ShouldBeTrue();
        log.ShouldBe(expected: ["halt", "bag True"]);
        (bag.Opening, bag.CapturesWorld).ShouldBe(expected: (true, false));
        Observe(bag: bag, actor: Subject(bagAt: 100, open: true), elapsed: 649, now: 1649).ShouldBeFalse();
        panels.CapturesWorld.ShouldBeFalse();
        Observe(bag: bag, actor: Subject(bagAt: 100, open: true), elapsed: 650, now: 1650).ShouldBeTrue();
        (bag.Opening, bag.CapturesWorld).ShouldBe(expected: (false, true));
        log.ShouldBe(expected: ["halt", "bag True", "Inventory"]);
        Observe(bag: bag, actor: Subject(bagAt: 700, open: false), elapsed: 700, now: 1700, deeds: 9).ShouldBeFalse();
        bag.CapturesWorld.ShouldBeTrue();
        bag.Handle(command: InputWorkspaceCommand.Inventory).ShouldBeTrue();
        Observe(bag: bag, actor: null, elapsed: 800, now: 1800).ShouldBeFalse();
        Observe(bag: bag, actor: null, elapsed: 900, now: 1900).ShouldBeFalse();
        log.ShouldBe(expected: ["halt", "bag True", "Inventory", "Inventory", "bag False"]);
    }

    /// <summary>I and Escape cancel a running opening without reaching the panels.</summary>
    [Theory]
    [InlineData((int)InputWorkspaceCommand.Inventory)]
    [InlineData((int)InputWorkspaceCommand.Escape)]
    public void Workspace_KeyWhileOpening_Cancels(int command)
    {
        (FoundationBagWorkspace bag, Panels panels, List<string> log) = Start();
        _ = bag.Handle(command: InputWorkspaceCommand.Inventory);
        bag.Handle(command: (InputWorkspaceCommand)command).ShouldBeTrue();
        bag.Opening.ShouldBeFalse();
        Observe(bag: bag, actor: Subject(bagAt: 100, open: true), elapsed: 9000, now: 9000).ShouldBeFalse();
        panels.CapturesWorld.ShouldBeFalse();
        log.ShouldBe(expected: ["halt", "bag True", "bag False"]);
    }

    /// <summary>E stays immediate: it cancels a running opening and reaches the panels in the same press.</summary>
    [Fact]
    public void Workspace_Interact_StaysImmediate()
    {
        (FoundationBagWorkspace bag, Panels panels, List<string> log) = Start();
        bag.Handle(command: InputWorkspaceCommand.Interact).ShouldBeTrue();
        panels.CapturesWorld.ShouldBeTrue();
        bag.Handle(command: InputWorkspaceCommand.Inventory).ShouldBeTrue();
        log.ShouldBe(expected: ["Interact", "Inventory"]);
        log.Clear();
        _ = bag.Handle(command: InputWorkspaceCommand.Inventory);
        bag.Handle(command: InputWorkspaceCommand.Interact).ShouldBeTrue();
        log.ShouldBe(expected: ["halt", "bag True", "bag False", "Interact"]);
        (bag.Opening, bag.CapturesWorld).ShouldBe(expected: (false, true));
    }

    /// <summary>A step, a jump, a strike or a draw cancels the opening and closes the bag.</summary>
    [Fact]
    public void Workspace_Deed_Cancels()
    {
        (FoundationBagWorkspace bag, Panels _, List<string> log) = Start();
        _ = bag.Handle(command: InputWorkspaceCommand.Inventory);
        Observe(bag: bag, actor: null, elapsed: 100, now: 1100, deeds: 1).ShouldBeFalse();
        bag.Opening.ShouldBeFalse();
        Observe(bag: bag, actor: null, elapsed: 5000, now: 6000, deeds: 1).ShouldBeFalse();
        log.ShouldBe(expected: ["halt", "bag True", "bag False"]);
    }

    /// <summary>A step in the same frame before the key press is over when the opening starts.</summary>
    [Fact]
    public void Workspace_DeedBeforeTheKey_DoesNotCancel()
    {
        (FoundationBagWorkspace bag, Panels _, List<string> _) = Start(halted: 1);
        _ = bag.Handle(command: InputWorkspaceCommand.Inventory);
        Observe(bag: bag, actor: null, elapsed: 100, now: 1100, deeds: 1).ShouldBeFalse();
        bag.Opening.ShouldBeTrue();
    }

    /// <summary>
    /// Without a living control the key goes straight to the panels, and losing the control or the connection forgets
    /// a running opening.
    /// </summary>
    [Fact]
    public void Workspace_WithoutControl_LeavesTheKeyToThePanels()
    {
        (FoundationBagWorkspace bag, Panels panels, List<string> log) = Start();
        foreach ((long epoch, bool connected) in new[] { (7L, false), (0L, true), (8L, true) })
        {
            _ = Observe(bag: bag, actor: null, elapsed: 0, now: 1000);
            _ = bag.Handle(command: InputWorkspaceCommand.Inventory);
            bag.Opening.ShouldBeTrue();
            bag.Observe(control: (epoch, connected), actor: null, elapsed: 9000, deeds: 0, now: 9000).ShouldBeFalse();
            bag.Opening.ShouldBeFalse();
        }

        log.Clear();
        panels.Refuses = true;
        _ = bag.Observe(control: (0, true), actor: null, elapsed: 9000, deeds: 0, now: 9000);
        bag.Handle(command: InputWorkspaceCommand.Inventory).ShouldBeFalse();
        log.ShouldBe(expected: ["Inventory"]);
    }

    /// <summary>A window that cannot show closes the bag again instead of leaving the survivor bent over it.</summary>
    [Fact]
    public void Workspace_RefusedWindow_ClosesTheBag()
    {
        (FoundationBagWorkspace bag, Panels panels, List<string> log) = Start();
        panels.Refuses = true;
        _ = bag.Handle(command: InputWorkspaceCommand.Inventory);
        Observe(bag: bag, actor: null, elapsed: 0, now: 9000).ShouldBeFalse();
        bag.Opening.ShouldBeFalse();
        log.ShouldBe(expected: ["halt", "bag True", "Inventory", "bag False"]);
    }

    /// <summary>A survivor that lies on the ground opens no bag: the key does nothing until it stands.</summary>
    [Fact]
    public void Workspace_InventoryKeyWhileDown_OpensNothing()
    {
        (FoundationBagWorkspace bag, Panels panels, List<string> log) = Start();
        EquipmentProjectionSubject down = Subject(bagAt: null, open: false,
                fall: new EquipmentProjectionFall { At = 900, Until = 2300, Side = 1 });
        _ = Observe(bag: bag, actor: down, elapsed: 1000, now: 1000);
        bag.Handle(command: InputWorkspaceCommand.Inventory).ShouldBeTrue();
        (bag.Opening, panels.CapturesWorld).ShouldBe(expected: (false, false));
        Observe(bag: bag, actor: down, elapsed: 2000, now: 2000).ShouldBeFalse();
        log.ShouldBeEmpty();
        _ = Observe(bag: bag, actor: Subject(bagAt: null, open: false), elapsed: 2400, now: 2400);
        bag.Handle(command: InputWorkspaceCommand.Inventory).ShouldBeTrue();
        bag.Opening.ShouldBeTrue();
        log.ShouldBe(expected: ["halt", "bag True"]);
    }

    /// <summary>A survivor thrown down while its bag opens gets no window, also after the patience.</summary>
    [Fact]
    public void Workspace_ThrownDownWhileOpening_ShowsNoWindow()
    {
        (FoundationBagWorkspace bag, Panels panels, List<string> log) = Start();
        _ = bag.Handle(command: InputWorkspaceCommand.Inventory);
        EquipmentProjectionSubject down = Subject(bagAt: null, open: false,
                fall: new EquipmentProjectionFall { At = 1100, Until = 2500, Side = -1 });
        Observe(bag: bag, actor: down, elapsed: 1100, now: 1100).ShouldBeFalse();
        bag.Opening.ShouldBeFalse();
        Observe(bag: bag, actor: down, elapsed: 2000, now: 2000).ShouldBeFalse();
        panels.CapturesWorld.ShouldBeFalse();
        log.ShouldBe(expected: ["halt", "bag True", "bag False"]);
    }

    private static (FoundationBagWorkspace bag, Panels panels, List<string> log) Start(long halted = 0)
    {
        var log = new List<string>();
        var panels = new Panels(log: log);
        var bag = new FoundationBagWorkspace(panels: panels, halt: () =>
        {
            log.Add(item: "halt");
            return halted;
        }, submit: open => log.Add(item: "bag " + open));
        _ = Observe(bag: bag, actor: null, elapsed: 0, now: 1000);
        return (bag, panels, log);
    }

    private static bool Observe(FoundationBagWorkspace bag, EquipmentProjectionSubject? actor, long elapsed, long now,
            long deeds = 0)
    {
        return bag.Observe(control: (7, true), actor: actor, elapsed: elapsed, deeds: deeds, now: now);
    }

    private static BagPhase Advance(BagOpening opening, EquipmentProjectionSubject? actor, long elapsed, long now,
            long deeds = 3)
    {
        opening.Advance(actor: actor, elapsed: elapsed, deeds: deeds, now: now);
        return opening.Phase;
    }

    private static EquipmentProjectionSubject Subject(double? bagAt, bool open,
            EquipmentProjectionFall? fall = null)
    {
        return new EquipmentProjectionSubject(id: "own", body: "CH-01", at: (0, 0), facing: 1, layers: [],
                crowned: true, hostile: false, movement: "idle")
        {
            BagAt = bagAt,
            BagOpen = open,
            Fall = fall,
        };
    }

    /// <summary>Stands in for the camp window: E and I open it, and the next command closes it.</summary>
    private sealed class Panels : IInputWorkspace
    {
        public bool CapturesWorld { get; private set; }

        public bool Handle(InputWorkspaceCommand command)
        {
            _log.Add(item: command.ToString());
            CapturesWorld = !Refuses && !CapturesWorld;
            return !Refuses;
        }

        internal Panels(List<string> log)
        {
            _log = log;
        }

        internal bool Refuses { get; set; }

        private readonly List<string> _log;
    }
}
