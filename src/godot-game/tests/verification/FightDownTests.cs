using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what a body cannot do in a fight: one that staggers starts no attack, and one that is down does nothing until
/// it stands again. That holds for a player, for the people of the camp and for zombies.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightDownTests
{
    /// <summary>
    /// A player that staggers cannot strike, and a refused strike costs nothing. It can still walk and jump. When the
    /// stagger ends, it strikes.
    /// </summary>
    [Fact]
    public void Player_Staggers_WalksButDoesNotStrike()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        FightDriver.Stagger(session: session, id: Owner, milliseconds: 300);
        Attack(session: session, sequence: 1).ShouldBe(expected: CombatStatus.Cooldown);
        Body(session: session).Stamina.ShouldBe(expected: 100);
        Move(session: session, sequence: 1, input: new LocomotionInput(right: true)).accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 299);
        Body(session: session).PositionSubunitsExact.ShouldBeGreaterThan(expected: -8000);
        Attack(session: session, sequence: 2).ShouldBe(expected: CombatStatus.Cooldown);
        Move(session: session, sequence: 2, input: new LocomotionInput(jump: true)).accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1);
        Attack(session: session, sequence: 3).ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>A staggered player cannot release an arrow, and the arrow stays in the hand.</summary>
    [Fact]
    public void Player_Staggers_DoesNotShoot()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        InventoryItem arrows = Bow(session: session);
        FightDriver.Stagger(session: session, id: Owner, milliseconds: 300);
        Attack(session: session, sequence: 1, aim: _aim).ShouldBe(expected: CombatStatus.Cooldown);
        session.Inventory.Find(itemId: arrows.Id).ShouldBe(expected: arrows);
        CampOrderTests.Root(session: session).Combat.Arrows.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 300);
        Attack(session: session, sequence: 2, aim: _aim).ShouldBe(expected: CombatStatus.Accepted);
    }

    /// <summary>
    /// A player that is down neither walks nor jumps, although the key is held. The state covers whole steps, so a step
    /// that begins in it moves nobody. The next one does, with the key still held.
    /// </summary>
    [Theory]
    [InlineData(100, 14)]
    [InlineData(1400, 1)]
    [InlineData(2000, 1)]
    public void Player_Down_DoesNotMove(int step, int count)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Move(session: session, sequence: 1, input: new LocomotionInput(right: true)).accepted.ShouldBeTrue();
        FightDriver.Throw(session: session, id: Owner);
        Move(session: session, sequence: 2, input: new LocomotionInput(right: true, jump: true)).reason.ShouldBe(
                expected: LocomotionBlock.Airborne);
        for (int index = 0; index < count; index++)
        {
            session.Step(elapsedMilliseconds: step);
            Body(session: session).PositionSubunitsExact.ShouldBe(expected: -8000);
            Body(session: session).HeightSubunits.ShouldBe(expected: 0);
        }

        _ = Move(session: session, sequence: 3, input: new LocomotionInput(right: true));
        session.Step(elapsedMilliseconds: 100);
        Body(session: session).PositionSubunitsExact.ShouldBeGreaterThan(expected: -8000);
    }

    /// <summary>
    /// A player that is down does not strike, shoot, draw a bow, raise a shield, eat, open its bag or act in the camp.
    /// Nothing of that costs or changes anything. After 1.4 s it can do all of it again.
    /// </summary>
    [Fact]
    public void Player_Down_DoesNothing()
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        FightDriver.Throw(session: session, id: Owner);
        Acts(session: session, sequence: 1).ShouldBe(expected: ["Rejected", "Rejected", "Rejected", "False",
            "Rejected", "Rejected"]);
        CampOrderTests.Root(session: session).Combat.Arrows.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 1399);
        Acts(session: session, sequence: 11).ShouldBe(expected: ["Rejected", "Rejected", "Rejected", "False",
            "Rejected", "Rejected"]);
        session.Step(elapsedMilliseconds: 1);
        Acts(session: session, sequence: 21).ShouldBe(expected: ["Accepted", "Accepted", "Accepted", "True",
            "Consumed", "Accepted"]);
    }

    /// <summary>
    /// The fall lets the string down, lowers the shields and closes the bag. The things stay in the hands.
    /// </summary>
    [Theory]
    [InlineData("draw")]
    [InlineData("shield")]
    [InlineData("bag")]
    public void Player_ThrownDown_LetsGo(string posture)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500);
        if (posture is "draw")
        {
            _ = Bow(session: session);
            Draw(session: session, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        }
        else if (posture is "shield")
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
            Guard(session: session, sequence: 1).ShouldBe(expected: CombatStatus.Accepted);
        }
        else
        {
            session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: true).ShouldBeTrue();
        }

        RunSurvivor before = Body(session: session);
        (before.Draw is not null || before.ShieldUp || before.BagOpen).ShouldBeTrue();
        int items = session.Inventory.Items.Length;
        FightDriver.Change(session: session, id: Owner, edit: row => row with { Stamina = 0 });
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand", owner: "enemy");
        session.AttackUncontrolled(survivorId: "enemy", sequence: 1).Hits.ShouldHaveSingleItem();
        RunSurvivor after = Body(session: session);
        after.IsDown(now: 0).ShouldBeTrue();
        (after.Draw, after.ShieldUp, after.BagOpen).ShouldBe(expected: (null, false, false));
        session.Inventory.Items.Length.ShouldBe(expected: items + 1);
    }

    /// <summary>
    /// Nobody but a player raises a shield by an own command, so the core lowers that of a fallen person.
    /// </summary>
    [Fact]
    public void Shield_OfAFallenPerson_IsDown()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "enemy", x: -7500);
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand", owner: Other);
        Raised(session: session, shield: shield, now: 0).ShouldBeTrue();
        FightDriver.Throw(session: session, id: Other);
        Raised(session: session, shield: shield, now: 1399).ShouldBeFalse();
        Raised(session: session, shield: shield, now: 1400).ShouldBeTrue();
    }

    /// <summary>
    /// A worker that is down adds no work to its order and keeps its record. A step counts by its beginning. When the
    /// worker stands again, the work goes on.
    /// </summary>
    [Fact]
    public void Worker_Down_DoesNoWork()
    {
        FoundationSession session = CampSafetyTests.Steady(threat: null);
        session.Step(elapsedMilliseconds: 100);
        decimal before = Work(session: session);
        CampActivity record = CampSafetyTests.Activity(session: session);
        FightDriver.Throw(session: session, id: CampSafetyTests.Worker);
        for (int index = 0; index < 14; index++)
        {
            session.Step(elapsedMilliseconds: 100);
            Work(session: session).ShouldBe(expected: before);
        }

        CampSafetyTests.Activity(session: session).Kind.ShouldBe(expected: record.Kind);
        session.Step(elapsedMilliseconds: 100);
        Work(session: session).ShouldBeGreaterThan(expected: before);
    }

    /// <summary>
    /// A person of the camp that is down does not flee, strike or eat, and a loaded copy of the same moment, where
    /// nobody is down, does.
    /// </summary>
    [Fact]
    public void Civilian_Down_DoesNotFlee()
    {
        FoundationSession session = CampSafetyTests.Gatherer(threat: 40_000);
        decimal start = CampSafetyTests.Position(session: session, id: CampSafetyTests.Worker);
        byte[] saved = session.CaptureRunSnapshot();
        FightDriver.Throw(session: session, id: CampSafetyTests.Worker);
        for (int index = 0; index < 13; index++)
        {
            session.Step(elapsedMilliseconds: 100);
        }

        CampSafetyTests.Position(session: session, id: CampSafetyTests.Worker).ShouldBe(expected: start);
        CampSafetyTests.Activity(session: session).Kind.ShouldBe(expected: CampActivityKind.Gathering);
        session.Step(elapsedMilliseconds: 100);
        session.Step(elapsedMilliseconds: 100);
        CampSafetyTests.Activity(session: session).Kind.ShouldBe(expected: CampActivityKind.Fleeing);
        CampSafetyTests.Position(session: session, id: CampSafetyTests.Worker).ShouldNotBe(expected: start);
        session.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        session.Step(elapsedMilliseconds: 100);
        CampSafetyTests.Activity(session: session).Kind.ShouldBe(expected: CampActivityKind.Fleeing);
    }

    /// <summary>
    /// A zombie that staggers or is down does not strike the person beside it, and its blow begins in the first step
    /// that ends after the state. In reach it does not walk either way.
    /// </summary>
    [Theory]
    [InlineData(true, 1400)]
    [InlineData(false, 300)]
    public void Zombie_HeldByAState_DoesNotStrike(bool down, int length)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        string zombie = SpitAndAcidTests.Add(session: session, archetype: "shambler", at: 20_500);
        Hold(session: session, id: zombie, down: down, length: length);
        for (int at = 0; at < length; at += 100)
        {
            SurvivorsMeleeTests.Survivor(session: session, id: zombie).Strikes.ShouldBe(expected: 0);
            session.Step(elapsedMilliseconds: 100);
        }

        SurvivorsMeleeTests.Survivor(session: session, id: zombie).StrikeAt.ShouldBe(expected: length);
        Body(session: session).Health.ShouldBe(expected: 100);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Body(session: session).Health.ShouldBe(expected: 92);
    }

    /// <summary>A zombie that is down does not walk to its target. One that staggers does.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Zombie_HeldByAState_WalksOnlyWhenItStands(bool down)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        string zombie = SpitAndAcidTests.Add(session: session, archetype: "shambler", at: 26_000);
        session.Step(elapsedMilliseconds: 0);
        Hold(session: session, id: zombie, down: down, length: 1400);
        session.Step(elapsedMilliseconds: 700);
        session.Step(elapsedMilliseconds: 700);
        decimal place = SpitAndAcidTests.Standing(session: session, id: zombie);
        (place == 26_000).ShouldBe(expected: down);
        session.Step(elapsedMilliseconds: 100);
        SpitAndAcidTests.Standing(session: session, id: zombie).ShouldBeLessThan(expected: place);
    }

    /// <summary>
    /// A spitter that staggers or is down releases no spit, and the core refuses the spit itself with the answer of the
    /// one gate.
    /// </summary>
    [Theory]
    [InlineData(true, "Rejected")]
    [InlineData(false, "Cooldown")]
    public void Spitter_HeldByAState_DoesNotSpit(bool down, string answer)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        string zombie = SpitAndAcidTests.Add(session: session, archetype: "spitter", at: 30_000);
        session.Step(elapsedMilliseconds: 0);
        Hold(session: session, id: zombie, down: down, length: 1400);
        RunPublication root = CampOrderTests.Root(session: session);
        RunCombat.PrepareSpit(current: root, attacker: CampSafetyTests.Find(root: root, id: zombie),
                aim: new CombatAim(x: 20_000, y: 1000)).status.ToString().ShouldBe(expected: answer);
        RunWindUp.Begin(current: root, attacker: CampSafetyTests.Find(root: root, id: zombie), targetId: Owner)
                .status.ToString().ShouldBe(expected: answer);
        session.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Root(session: session).Combat.Arrows.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 400);
        session.Step(elapsedMilliseconds: 16);
        CampOrderTests.Root(session: session).Combat.Arrows.ShouldHaveSingleItem();
    }

    /// <summary>The gate has one answer for each state and none for a body that is free.</summary>
    [Fact]
    public void Refusal_NamesTheState()
    {
        RunSurvivor free = Body(session: SurvivorsMeleeTests.Start());
        RunImpact.Refusal(survivor: free, now: 0).ShouldBeNull();
        RunSurvivor staggered = free with { StaggerUntil = 100 };
        RunImpact.Refusal(survivor: staggered, now: 99.9m).ShouldBe(expected: CombatStatus.Cooldown);
        RunImpact.Refusal(survivor: staggered, now: 100).ShouldBeNull();
        RunSurvivor down = staggered with { DownAt = 0, ActsAt = 100 };
        RunImpact.Refusal(survivor: down, now: 99.9m).ShouldBe(expected: CombatStatus.Rejected);
        RunImpact.Refusal(survivor: down, now: 100).ShouldBeNull();
    }

    private const string Owner = SpitAndAcidTests.Person;
    private const string Other = "survivor-02";
    private const string Shield = "IT-31";

    private static readonly CombatAim _aim = new(x: 40_000, y: SurvivorsMeleeTests.LevelAim);

    private static RunSurvivor Body(FoundationSession session)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: Owner);
    }

    private static void Hold(FoundationSession session, string id, bool down, int length)
    {
        if (down)
        {
            FightDriver.Throw(session: session, id: id);
        }
        else
        {
            FightDriver.Stagger(session: session, id: id, milliseconds: length);
        }
    }

    private static CombatStatus Attack(FoundationSession session, long sequence, CombatAim? aim = null)
    {
        return session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence, aim: aim).Status;
    }

    private static (bool accepted, LocomotionBlock reason) Move(FoundationSession session, long sequence,
            LocomotionInput input)
    {
        return session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: sequence, input: input);
    }

    private static CombatStatus Draw(FoundationSession session, long sequence)
    {
        return session.Postures.Draw(controller: SurvivorsMeleeTests.Control(), sequence: sequence, drawn: true,
                aim: _aim);
    }

    private static CombatStatus Guard(FoundationSession session, long sequence)
    {
        return session.Postures.Guard(controller: SurvivorsMeleeTests.Control(), sequence: sequence,
                hand: CombatHand.Left, raised: true);
    }

    /// <summary>Puts a bow and arrows into the hands of the player and gives the arrows.</summary>
    private static InventoryItem Bow(FoundationSession session)
    {
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand");
        return SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", quantity: 5);
    }

    private static bool Raised(FoundationSession session, InventoryItem shield, decimal now)
    {
        return RunShields.Raised(population: session.Population, rules: session.Definitions.Combat,
                survivor: SurvivorsMeleeTests.Survivor(session: session, id: Other), left: shield, right: null,
                now: now).left;
    }

    private static decimal Work(FoundationSession session)
    {
        return CampOrderTests.Root(session: session).Camp.Territory.Clearings.Single(predicate: row =>
                row.Id is "right.clearing.1").Order.ShouldNotBeNull().WorkDone;
    }

    /// <summary>
    /// Tries everything that a player can start, one after the other, and gives the answers: strike or shot, bow,
    /// shield, bag, food and an action of the camp.
    /// </summary>
    private static List<string> Acts(FoundationSession session, long sequence)
    {
        ItemActionController host = SurvivorsMeleeTests.Control();
        var answers = new List<string>();
        InventoryItem arrows = Bow(session: session);
        answers.Add(item: Draw(session: session, sequence: sequence).ToString());
        answers.Add(item: Attack(session: session, sequence: sequence, aim: _aim).ToString());
        long[] held = [arrows.Id, session.Inventory.Equipped(survivorId: Owner, slot: "right-hand").ShouldNotBeNull()
                .Id];
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.RemoveAll(
                match: item => held.Contains(value: item.Id)), nextItemId: inventory.NextItemId)).ShouldBeTrue();
        InventoryItem shield = SurvivorsMeleeTests.Equip(session: session, id: Shield, slot: "left-hand");
        answers.Add(item: Guard(session: session, sequence: sequence + 1).ToString());
        _ = session.Postures.Bag(controller: host, open: true);
        answers.Add(item: Body(session: session).BagOpen.ToString());
        long food = CampReservesTests.Carry(session: session, survivorId: Owner, definitionId: "IT-08", quantity: 1);
        answers.Add(item: session.ConsumeFood(controller: host, sequence: sequence, request: new FoodRequest(
                expected: session.Inventory.PathTo(itemId: food).ShouldNotBeNull())).Status.ToString());
        answers.Add(item: session.ApplyCampAction(controller: host, sequence: sequence + 1, kind: "camp-build",
                prepare: (current, _) => new PreparedCampAction(status: CampActionStatus.Accepted,
                        candidate: new CampCandidate(camp: current.Camp))).status.ToString());
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.RemoveAll(
                match: item => item.Id == shield.Id || item.Id == food), nextItemId: inventory.NextItemId))
                .ShouldBeTrue();
        return answers;
    }
}
