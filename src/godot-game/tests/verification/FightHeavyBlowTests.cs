using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Works;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the heavy blow of a player: what it costs, when and on whom it lands, what cancels it and who may use it.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightHeavyBlowTests
{
    /// <summary>
    /// A heavy blow costs 2.5 times the stamina and holds its hand back for 1.5 times the interval. It hits exactly
    /// 400 ms later with 1.5 times the damage and twice the force, and the weapon wears then, as in a normal strike.
    /// </summary>
    [Theory]
    [InlineData(null, 7.5, 1050, 12, 0, HitEffect.None)]
    [InlineData("IT-03", 10, 750, 15, 0, HitEffect.None)]
    [InlineData("IT-04", 17.5, 1350, 27, 1600, HitEffect.Down)]
    [InlineData("IT-05", 20, 1125, 39, 800, HitEffect.Stagger)]
    [InlineData("IT-06", 25, 1650, 48, 2000, HitEffect.Down)]
    public void Heavy_OfEachWeapon_IsPaidFirstAndLandsLater(string? weapon, double cost, int wait, int damage, int push,
            object effect)
    {
        FoundationSession session = Facing();
        InventoryItem? held = weapon is null ? null : SurvivorsMeleeTests.Equip(session: session, id: weapon,
                slot: "right-hand");
        CombatOutcome begun = Heavy(session: session);
        (begun.Status, begun.Hits.Length).ShouldBe(expected: (CombatStatus.Accepted, 0));
        RunSurvivor winding = Body(session: session);
        (winding.Stamina, winding.LandsAt, winding.HeavyHand, winding.Strikes, winding.StrikeHand).ShouldBe(
                expected: (100 - (decimal)cost, 400, CombatHand.Right, 1, CombatHand.Right));
        winding.RightStrike.ShouldBe(expected: new HandStrike(at: 0, readyAt: wait, turn: 1, item: held?.Id,
                heavy: true));
        session.Step(elapsedMilliseconds: 399);
        Body(session: session, id: Enemy).Health.ShouldBe(expected: 100);
        Wear(session: session, item: held).ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 1);
        RunSurvivor hit = Body(session: session, id: Enemy);
        (hit.Health, hit.FlinchAt, hit.PositionSubunitsExact).ShouldBe(expected: (100 - damage, 400, -7500 + push));
        hit.LastHit.ShouldBe(expected: new BodyHit(at: 400, by: weapon ?? RunImpact.Fists, side: -1,
                effect: (HitEffect)effect, push: push, heavy: true));
        CampOrderTests.Root(session: session).World.Hostiles.Single().Contact.ShouldBe(
                expected: CampOrderTests.Root(session: session).World.ActorContact(survivor: hit));
        Wear(session: session, item: held).ShouldBe(expected: held is null ? 0 : 1);
        Body(session: session).LandsAt.ShouldBeNull();
        session.Step(elapsedMilliseconds: 2000);
        Body(session: session, id: Enemy).Health.ShouldBe(expected: 100 - damage);
    }

    /// <summary>The weight of the kind counts against twice the force of the weapon.</summary>
    [Theory]
    [InlineData("shambler", "IT-06", 2000, HitEffect.Down)]
    [InlineData("brute", "IT-06", 800, HitEffect.Stagger)]
    [InlineData("runner", null, 400, HitEffect.Stagger)]
    [InlineData("shambler", null, 0, HitEffect.None)]
    public void Heavy_OnAZombie_FollowsItsWeight(string kind, string? weapon, int push, object effect)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        string zombie = SpitAndAcidTests.Add(session: session, archetype: kind, at: 20_500);
        if (weapon is not null)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: weapon, slot: "right-hand");
        }

        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 400);
        BodyHit hit = Body(session: session, id: zombie).LastHit.ShouldNotBeNull();
        (hit.Effect, hit.Push, hit.Heavy).ShouldBe(expected: ((HitEffect)effect, push, true));
    }

    /// <summary>
    /// The place of the moment counts: the nearest enemy in front of the survivor at the landing takes the blow, also
    /// one that was not there at the beginning. One subunit out of reach it misses. A miss wears nothing and gives
    /// nothing back.
    /// </summary>
    [Theory]
    [InlineData(-7500, -6600, true)]
    [InlineData(-7500, -6599, false)]
    [InlineData(-6000, -7500, true)]
    [InlineData(-7500, -8001, false)]
    public void Landing_MeasuresThePlaceOfTheMoment(int first, int then, bool hits)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: first);
        InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        FightDriver.Change(session: session, id: Enemy, edit: row => row with { PositionSubunitsExact = then });
        session.Step(elapsedMilliseconds: 400);
        Body(session: session, id: Enemy).Health.ShouldBe(expected: hits ? 73 : 100);
        Wear(session: session, item: club).ShouldBe(expected: hits ? 1 : 0);
        RunSurvivor after = Body(session: session);
        (after.LandsAt, after.Stamina, after.RightStrike?.ReadyAt).ShouldBe(expected: (null, 82.5m, 1350));
    }

    /// <summary>
    /// The survivor turns to the aim at the beginning and stays free to walk and turn: the side of the landing counts.
    /// Of two enemies the nearer one takes the whole blow.
    /// </summary>
    [Fact]
    public void Heavy_TurnsToTheAimAndHitsTheNearestInFront()
    {
        FoundationSession session = Facing();
        SurvivorsMeleeTests.Enemy(session: session, id: "far", x: -8600);
        SurvivorsMeleeTests.Enemy(session: session, id: "near", x: -8400);
        Heavy(session: session, aim: new CombatAim(x: -20_000, y: 1000)).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Body(session: session).Facing.ShouldBe(expected: -1);
        session.Step(elapsedMilliseconds: 400);
        new[] { Enemy, "far", "near" }.Select(selector: id => Body(session: session, id: id).Health).ShouldBe(
                expected: [100, 100, 88]);

        FoundationSession turned = Facing();
        Heavy(session: turned, aim: new CombatAim(x: -20_000, y: 1000)).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        turned.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: 1, input: new LocomotionInput(
                right: true)).accepted.ShouldBeTrue();
        turned.Step(elapsedMilliseconds: 100);
        Body(session: turned).PositionSubunitsExact.ShouldBeGreaterThan(expected: -8000);
        FightDriver.Change(session: turned, id: Enemy, edit: row => row with
        {
            PositionSubunitsExact = Body(session: turned).PositionSubunitsExact + 1200,
        });
        turned.Step(elapsedMilliseconds: 300);
        Body(session: turned, id: Enemy).Health.ShouldBe(expected: 88);
    }

    /// <summary>
    /// A heavy blow lands only with what its hand held at the press. A hand that holds another thing, or nothing any
    /// more, ends it without a strike: it hits nobody and wears nothing, and the paid stamina and the wait stay.
    /// </summary>
    [Theory]
    [InlineData(null, "IT-06")]
    [InlineData("IT-04", "IT-06")]
    [InlineData("IT-04", "IT-04")]
    [InlineData("IT-04", null)]
    [InlineData("IT-04", "IT-05")]
    [InlineData("IT-04", "IT-02")]
    public void Landing_WithAnotherThingInTheHand_IsNoStrike(string? pressed, string? then)
    {
        FoundationSession session = Facing();
        InventoryItem? first = pressed is null ? null : SurvivorsMeleeTests.Equip(session: session, id: pressed,
                slot: "right-hand");
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        RunSurvivor begun = Body(session: session);
        if (first is not null)
        {
            session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.RemoveAll(
                    match: item => item.Id == first.Id), nextItemId: inventory.NextItemId)).ShouldBeTrue();
        }

        InventoryItem? spare = then is null ? null : SurvivorsMeleeTests.Equip(session: session, id: then,
                slot: "right-hand");
        RunInventory held = session.Inventory;
        session.Step(elapsedMilliseconds: 400);
        RunSurvivor target = Body(session: session, id: Enemy);
        (target.Health, target.LastHit, target.FlinchAt).ShouldBe(expected: (100, null, null));
        session.Inventory.Items.ShouldBe(expected: held.Items);
        RunSurvivor after = Body(session: session);
        (after.LandsAt, after.Stamina, after.RightStrike).ShouldBe(expected: (null, begun.Stamina,
                begun.RightStrike));
        session.Step(elapsedMilliseconds: 2000);
        Body(session: session, id: Enemy).Health.ShouldBe(expected: 100);
    }

    /// <summary>
    /// The weapon of the press still lands its blow when it was away in between and is back in its hand. In the other
    /// hand it does not, and a weapon that broke before the landing does not either.
    /// </summary>
    [Theory]
    [InlineData("kept", 73)]
    [InlineData("back", 73)]
    [InlineData("other hand", 100)]
    [InlineData("broken", 100)]
    public void Landing_NeedsTheWeaponOfThePress(string change, int health)
    {
        FoundationSession session = Facing();
        InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        if (change is "back" or "other hand")
        {
            Take(session: session, item: club, slot: "left-hand");
        }

        if (change is "back")
        {
            session.Step(elapsedMilliseconds: 100);
            Take(session: session, item: club, slot: "right-hand");
        }
        else if (change is "broken")
        {
            session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: inventory.Items.Replace(
                    oldValue: club, newValue: club with { Condition = 0 }))).ShouldBeTrue();
        }

        session.Step(elapsedMilliseconds: change is "back" ? 300 : 400);
        Body(session: session, id: Enemy).Health.ShouldBe(expected: health);
        session.Inventory.Find(itemId: club.Id).ShouldNotBeNull().Condition.ShouldBe(expected: change is "broken" ? 0
                : club.Condition - (health < 100 ? 1 : 0));
        Body(session: session).LandsAt.ShouldBeNull();
    }

    /// <summary>
    /// A weapon that struck with one hand does not strike again inside its own interval as the heavy fist of the other
    /// one.
    /// </summary>
    [Fact]
    public void Landing_WeaponOfTheOtherHand_KeepsItsInterval()
    {
        FoundationSession session = Facing();
        InventoryItem machete = SurvivorsMeleeTests.Equip(session: session, id: "IT-05", slot: "left-hand");
        Strike(session: session, sequence: 1, hand: CombatHand.Left).Hits.Single().Raw.ShouldBe(expected: 26);
        Heavy(session: session, sequence: 2).Status.ShouldBe(expected: CombatStatus.Accepted);
        Take(session: session, item: machete, slot: "right-hand");
        session.Step(elapsedMilliseconds: 400);
        Body(session: session, id: Enemy).Health.ShouldBe(expected: 74);
        Wear(session: session, item: machete).ShouldBe(expected: 1);
    }

    /// <summary>A portal takes no blow of a changed hand either.</summary>
    [Fact]
    public void Landing_BesideAPortal_NeedsTheHandOfThePress()
    {
        FoundationSession session = AtPortal();
        InventoryItem bat = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "left-hand");
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        Take(session: session, item: bat, slot: "right-hand");
        session.Step(elapsedMilliseconds: 400);
        NearestPortal(session: session).Health.ShouldBe(expected: 2500);
        Wear(session: session, item: bat).ShouldBe(expected: 0);
    }

    /// <summary>A heavy blow hurts a portal when no body is in reach, and the weapon wears.</summary>
    [Theory]
    [InlineData(null, 2488)]
    [InlineData("IT-04", 2473)]
    public void Heavy_BesideAPortal_DamagesIt(string? weapon, int health)
    {
        FoundationSession session = AtPortal();
        InventoryItem? held = weapon is null ? null : SurvivorsMeleeTests.Equip(session: session, id: weapon,
                slot: "right-hand");
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        NearestPortal(session: session).Health.ShouldBe(expected: 2500);
        session.Step(elapsedMilliseconds: 400);
        NearestPortal(session: session).Health.ShouldBe(expected: health);
        Wear(session: session, item: held).ShouldBe(expected: held is null ? 0 : 1);
    }

    /// <summary>
    /// While the blow of one hand is in the air, the other hand strikes as usual, and the two never count as one blow
    /// of both hands. The hand of the blow, a second heavy blow and an attack of the whole body have to wait.
    /// </summary>
    [Fact]
    public void Heavy_InTheAir_LeavesTheOtherHandFree()
    {
        FoundationSession session = Facing();
        InventoryItem knife = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand");
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 16);
        FoundationSnapshot before = session.Snapshot;
        Heavy(session: session, sequence: 2, hand: CombatHand.Left).Status.ShouldBe(expected: CombatStatus.Cooldown);
        Strike(session: session, sequence: 3, hand: CombatHand.Right).Status.ShouldBe(
                expected: CombatStatus.Cooldown);
        Strike(session: session, sequence: 4, hand: null).Status.ShouldBe(expected: CombatStatus.Cooldown);
        session.Snapshot.ShouldBeSameAs(expected: before);
        Strike(session: session, sequence: 5, hand: CombatHand.Left).Hits.Single().Raw.ShouldBe(expected: 10);
        RunSurvivor both = Body(session: session);
        (both.LandsAt, both.HeavyHand, both.StrikeHand, both.StrikeAt).ShouldBe(expected: (400, CombatHand.Right,
                CombatHand.Left, 16));
        both.LeftStrike.ShouldBe(expected: new HandStrike(at: 16, readyAt: 516, turn: 1, item: knife.Id));
        session.Step(elapsedMilliseconds: 384);
        Body(session: session, id: Enemy).Health.ShouldBe(expected: 63);
        session.Step(elapsedMilliseconds: 116);
        Heavy(session: session, sequence: 6, hand: CombatHand.Left).Status.ShouldBe(expected: CombatStatus.Accepted,
                customMessage: "the first blow has landed, although its hand still waits");
        Body(session: session).LandsAt.ShouldBe(expected: 916);
    }

    /// <summary>
    /// A normal strike of one hand just before a heavy blow of the other is no blow of both hands either.
    /// </summary>
    [Fact]
    public void Heavy_AfterAStrikeOfTheOtherHand_IsABlowOfItsOwn()
    {
        FoundationSession session = Facing();
        Strike(session: session, sequence: 1, hand: CombatHand.Left).Status.ShouldBe(expected: CombatStatus.Accepted);
        Heavy(session: session, sequence: 2).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session).StrikeHand.ShouldBe(expected: CombatHand.Right);
    }

    /// <summary>
    /// A run is saved just after the start of a heavy blow. After the load the blow is still known as a heavy one, so a
    /// strike of the other hand does not join it.
    /// </summary>
    [Fact]
    public void Heavy_SavedAndLoaded_StaysABlowOfItsOwn()
    {
        FoundationSession session = Facing();
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.TryRestoreRunSnapshot(data: session.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        Body(session: session).RightStrike.ShouldNotBeNull().Heavy.ShouldBeTrue();
        Strike(session: session, sequence: 2, hand: CombatHand.Left).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session).StrikeHand.ShouldBe(expected: CombatHand.Left);
    }

    /// <summary>
    /// A stagger, a fall, death and a lost connection take the blow back at once. It hits nobody, and
    /// what it cost stays paid.
    /// </summary>
    [Theory]
    [InlineData("nothing")]
    [InlineData("stagger")]
    [InlineData("down")]
    [InlineData("death")]
    [InlineData("rest")]
    public void Heavy_Interrupted_NeverLands(string reason)
    {
        FoundationSession session = Facing();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand", owner: Enemy);
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        RunSurvivor begun = Body(session: session);
        if (reason is "rest")
        {
            session.StopHeldMovement(bindingId: "local");
        }
        else if (reason is not "nothing")
        {
            FightDriver.Change(session: session, id: Person, edit: row => row with
            {
                Health = reason is "death" ? 1 : 100,
                Stamina = reason is "down" ? 5 : row.Stamina,
            });
            session.AttackUncontrolled(survivorId: Enemy, sequence: 1).Hits.ShouldHaveSingleItem();
        }

        RunSurvivor after = Body(session: session);
        (after.Health <= 0, after.IsDown(now: 0), after.StaggerUntil.HasValue).ShouldBe(expected: (reason is "death",
                reason is "down", reason is "stagger"));
        after.LandsAt.ShouldBe(expected: reason is "nothing" ? 400 : null);
        after.RightStrike.ShouldBe(expected: begun.RightStrike);
        session.Step(elapsedMilliseconds: 400);
        Body(session: session, id: Enemy).Health.ShouldBe(expected: reason is "nothing" ? 88 : 100);
    }

    /// <summary>
    /// A survivor whose player leaves, and one that passes to a waiting player in the same moment, loses the blow. The
    /// new player does not strike with it.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Heavy_OfASurvivorThatChangesItsPlayer_NeverLands(bool waiting)
    {
        FoundationSession session = CampDefeatTests.Away();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        string freed = session.Population.FindLivingControl(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        if (waiting)
        {
            Wait(session: session, freed: freed);
        }

        session.Attack(controller: guest, sequence: 1, hand: CombatHand.Right, heavy: true).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Body(session: session, id: freed).LandsAt.ShouldNotBeNull();
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        session.Population.Leased(survivorId: freed).ShouldBe(expected: waiting);
        RunSurvivor passed = Body(session: session, id: freed);
        (passed.LandsAt, passed.RightStrike?.Heavy).ShouldBe(expected: (null, true));
    }

    /// <summary>
    /// The landing itself asks once more: a blow of a survivor that is inside, dead or without a player hits nobody.
    /// </summary>
    [Theory]
    [InlineData("none", true)]
    [InlineData("inside", false)]
    [InlineData("dead", false)]
    [InlineData("free", false)]
    public void Landing_AsksForTheSurvivorOnceMore(string change, bool hits)
    {
        FoundationSession session = Facing();
        RunPublication root = CampOrderTests.Root(session: session);
        RunSurvivor row = Body(session: session);
        RunPopulation due = root.Population.Replace(previous: row, current: row with
        {
            LandsAt = 0,
            HeavyHand = CombatHand.Right,
            InsideId = change is "inside" ? "main" : null,
            Health = change is "dead" ? 0 : 100,
        });
        if (change is "free")
        {
            due = new RunPopulation(survivors: due.Survivors, leases: [], issuedBindings: due.IssuedBindings,
                    lastControlGeneration: due.LastControlGeneration);
        }

        RunPublication landed = RunHeavyBlow.LandAll(frame: Edited(root: root, population: due));
        CampSafetyTests.Find(root: landed, id: Enemy).Health.ShouldBe(expected: hits ? 88 : 100);
        CampSafetyTests.Find(root: landed, id: Person).LandsAt.ShouldBeNull();
        RunHeavyBlow.LandAll(frame: root).ShouldBeSameAs(expected: root);
    }

    /// <summary>The rule that puts somebody into a building takes the blow in the air away. Outside it stays.</summary>
    [Fact]
    public void Blow_OfOneThatGoesInside_IsCancelled()
    {
        const string Sleeper = "survivor-02";
        FoundationSession session = CampNights.Asleep();
        CampNights.Sleep(session: session, ids: Sleeper);
        RunPublication root = CampOrderTests.Root(session: session);
        RunPopulation population = root.Population;
        foreach (string id in new[] { Person, Sleeper })
        {
            RunSurvivor row = CampSafetyTests.Find(root: root, id: id);
            population = population.Replace(previous: row, current: row with
            {
                InsideId = null,
                LandsAt = 1_000_000,
                HeavyHand = CombatHand.Left,
            });
        }

        RunPopulation settled = CampShelter.Settle(population: population, camp: root.Camp,
                inventory: root.Inventory, world: root.World, definitions: root.Definitions);
        settled.Survivors.Where(predicate: row => row.Id is Person or Sleeper)
                .Select(selector: row => (row.InsideId is null, row.LandsAt)).ShouldBe(
                        expected: [(true, 1_000_000), (false, null)]);
    }

    /// <summary>
    /// A hand that would not strike answers as for a normal press, and so does a tired or a held survivor. Nothing of
    /// that costs or changes anything.
    /// </summary>
    [Theory]
    [InlineData("IT-02", CombatStatus.HandsBusy)]
    [InlineData("IT-07", CombatStatus.EmptyAmmo)]
    [InlineData("broken", CombatStatus.BrokenWeapon)]
    [InlineData("tired", CombatStatus.InsufficientStamina)]
    [InlineData("stagger", CombatStatus.Cooldown)]
    [InlineData("down", CombatStatus.Rejected)]
    public void Heavy_ThatCannotBegin_AnswersLikeAStrike(string reason, object status)
    {
        FoundationSession session = Facing();
        if (reason is "tired")
        {
            FightDriver.Change(session: session, id: Person, edit: row => row with { Stamina = 7.4m });
        }
        else if (reason is "stagger")
        {
            FightDriver.Stagger(session: session, id: Person, milliseconds: 100);
        }
        else if (reason is "down")
        {
            FightDriver.Throw(session: session, id: Person);
        }
        else
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: reason is "broken" ? "IT-04" : reason,
                    slot: "right-hand", condition: reason is "broken" ? 0 : null);
        }

        FoundationSnapshot before = session.Snapshot;
        Heavy(session: session).Status.ShouldBe(expected: (CombatStatus)status);
        if (reason is not "tired")
        {
            Strike(session: session, sequence: 2, hand: CombatHand.Right).Status.ShouldBe(
                    expected: (CombatStatus)status);
        }

        session.Snapshot.ShouldBeSameAs(expected: before);
    }

    /// <summary>With exactly the stamina of the blow the survivor can begin it.</summary>
    [Fact]
    public void Heavy_WithExactlyItsStamina_Begins()
    {
        FoundationSession session = Facing();
        FightDriver.Change(session: session, id: Person, edit: row => row with { Stamina = 7.5m });
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        Body(session: session).Stamina.ShouldBe(expected: 0);
    }

    /// <summary>
    /// The bow shoots a normal arrow when its hand is asked for a heavy blow, and nothing is in the air of the hand.
    /// </summary>
    [Fact]
    public void Heavy_OfTheBowHand_IsANormalShot()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", quantity: 3);
        Heavy(session: session, aim: new CombatAim(x: 10_000, y: SurvivorsMeleeTests.LevelAim)).ArrowId.ShouldBe(
                expected: 1);
        RunSurvivor shooter = Body(session: session);
        (shooter.LandsAt, shooter.RightStrike?.ReadyAt, shooter.RightStrike?.Heavy).ShouldBe(expected: (null, 1200,
                false));
    }

    /// <summary>
    /// Only the survivor of a player strikes heavily, and only with a named hand. A person of the camp, a hostile and
    /// a survivor inside a building are refused.
    /// </summary>
    [Fact]
    public void Heavy_WithoutAPlayerOrAHand_IsRejected()
    {
        FoundationSession session = Facing();
        RunPublication root = CampOrderTests.Root(session: session);
        foreach (RunSurvivor row in new[] { Body(session: session, id: "survivor-02"),
            Body(session: session, id: Enemy),
            Body(session: session) with { InsideId = "main" } })
        {
            RunCombat.Prepare(current: root, attacker: row, aim: null, hand: CombatHand.Right, heavy: true).ShouldBe(
                    expected: (CombatStatus.Rejected, null), customMessage: row.Id);
        }

        Heavy(session: session, sequence: 1, hand: null).Status.ShouldBe(expected: CombatStatus.Rejected);
        Heavy(session: session, sequence: 2, hand: CombatHand.Both).Status.ShouldBe(expected: CombatStatus.Rejected);
        Body(session: session).Stamina.ShouldBe(expected: 100);
    }

    /// <summary>
    /// People of the camp and zombies fight for ten seconds, and none of them ever strikes heavily or shoves.
    /// </summary>
    [Fact]
    public void Fight_WithoutAPlayer_HasNoHeavyBlowAndNoShove()
    {
        FoundationSession session = CampaignRootTests.Authored();
        const string Warrior = "survivor-02";
        CampReservesTests.Place(session: session, survivorId: Warrior, x: CampOrderTests.Relative(session: session,
                x: 20_000), role: "melee-warrior");
        string zombie = ZombieArchetypeTests.Zombie(session: session, archetype: "brute", x: CampOrderTests.Relative(
                session: session, x: 21_000));
        for (int index = 0; index < 100; index++)
        {
            session.Step(elapsedMilliseconds: 100);
            session.Population.Survivors.Where(predicate: row => row.HeavyHand.HasValue || row.ShoveAt.HasValue
                    || row.LastHit is { Heavy: true } or { By: RunImpact.Kick }).ShouldBeEmpty();
        }

        Body(session: session, id: Warrior).Strikes.ShouldBeGreaterThan(expected: 0);
        session.Population.Survivors.Any(predicate: row => !row.Hostile && row.LastHit is not null).ShouldBeTrue(
                customMessage: zombie);
    }

    /// <summary>A heavy blow that kills leaves a corpse in the step of its landing.</summary>
    [Fact]
    public void Heavy_ThatKills_CountsInItsStep()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500, health: 12);
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 400);
        Body(session: session, id: Enemy).Health.ShouldBe(expected: 0);
        RunPublication root = CampOrderTests.Root(session: session);
        root.World.Hostiles.ShouldBeEmpty();
        DamageHit fatal = root.Combat.FatalHits.ShouldHaveSingleItem();
        (fatal.SourceId, fatal.TargetId, fatal.Raw, fatal.At).ShouldBe(expected: (Person, Enemy, 12, 400));
    }

    /// <summary>
    /// The request carries the wish beside the hand. Without a hand it is invalid. The same request again gets the
    /// same answer and begins nothing.
    /// </summary>
    [Fact]
    public void Request_Heavy_NeedsItsHand()
    {
        FoundationSession session = Facing();
        foreach (object invalid in new object[] { new { AimX = 0, AimY = 0, Heavy = true },
            new { AimX = 0, AimY = 0, Hand = "right", Heavy = 1 } })
        {
            SurvivorsFacingTests.Submit(session: session, sequence: 1, kind: "attack", request: invalid).ShouldBe(
                    expected: "InvalidAction");
        }

        Body(session: session).StrikeAt.ShouldBeNull();
        foreach (int _ in new[] { 1, 2 })
        {
            SurvivorsFacingTests.Submit(session: session, sequence: 2, kind: "attack", request: new
            {
                AimX = 0,
                AimY = 0,
                Hand = "left",
                Heavy = true,
            }).ShouldBe(expected: "Accepted");
        }

        RunSurvivor begun = Body(session: session);
        (begun.HeavyHand, begun.LandsAt, begun.Strikes).ShouldBe(expected: (CombatHand.Left, 400, 1));
    }

    /// <summary>
    /// The heavy blow of a player in the air is not saved, because nobody holds the button any more after a load: the
    /// file is that of the same run without it, and in the loaded run nobody is hit. The paid stamina and the wait
    /// stay.
    /// </summary>
    [Fact]
    public void Save_BlowInTheAir_IsNotInTheFile()
    {
        FoundationSession session = Facing();
        FightDriver.Change(session: session, id: Enemy, edit: row => row with { Facing = 1 });
        Heavy(session: session).Status.ShouldBe(expected: CombatStatus.Accepted);
        byte[] saved = session.CaptureRunSnapshot();
        FoundationSession loaded = SurvivorsMeleeTests.Start();
        loaded.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        RunSurvivor row = Body(session: loaded);
        (row.LandsAt, row.HeavyHand, row.StrikeAt, row.AttackAvailableAt).ShouldBe(expected: (null, null, 0, 1050));
        FightDriver.Change(session: session, id: Person, edit: body => body with { LandsAt = null, HeavyHand = null });
        FightImpactTests.WithoutRevision(saved: session.CaptureRunSnapshot()).ShouldBe(
                expected: FightImpactTests.WithoutRevision(saved: saved));
        loaded.Step(elapsedMilliseconds: 400);
        Body(session: loaded, id: Enemy).Health.ShouldBe(expected: 100);
    }

    private const string Person = SurvivorsMeleeTests.Owner;
    private const string Enemy = "enemy";

    /// <summary>Gives a run with one enemy 0.5 u in front of the player.</summary>
    private static FoundationSession Facing()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: Enemy, x: -7500);
        return session;
    }

    /// <summary>Gives a run with the player in reach of the nearest right portal and with its look to it.</summary>
    private static FoundationSession AtPortal()
    {
        FoundationSession session = CampaignRootTests.Authored();
        FightDriver.Change(session: session, id: Person, edit: row => row with
        {
            PositionSubunitsExact = CampOrderTests.Relative(session: session, x: 99_000),
            Facing = 1,
        });
        return session;
    }

    /// <summary>Moves an item into a free hand of the player.</summary>
    private static void Take(FoundationSession session, InventoryItem item, string slot)
    {
        session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.Move(inventory: inventory,
                expected: inventory.PathTo(itemId: item.Id).ShouldNotBeNull(), destination: new Equipment(
                        survivorId: Person, slot: slot))).ShouldBeTrue();
    }

    private static CombatOutcome Heavy(FoundationSession session, long sequence = 1, CombatAim? aim = null,
            CombatHand? hand = CombatHand.Right)
    {
        return session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence, aim: aim, hand: hand,
                heavy: true);
    }

    private static CombatOutcome Strike(FoundationSession session, long sequence, CombatHand? hand)
    {
        return session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence, hand: hand);
    }

    private static RunSurvivor Body(FoundationSession session, string id = Person)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: id);
    }

    /// <summary>Gets how much an item lost since it came into the hand.</summary>
    private static decimal? Wear(FoundationSession session, InventoryItem? item)
    {
        return item is null ? 0 : item.Condition - session.Inventory.Find(itemId: item.Id)?.Condition;
    }

    private static CampaignPortal NearestPortal(FoundationSession session)
    {
        ImmutableArray<CampaignPortal> portals = CampOrderTests.Root(session: session).Campaign.Portals;
        return portals.Single(predicate: portal => StringComparer.Ordinal.Equals(x: portal.Id,
                y: "right.portal.1"));
    }

    private static RunPublication Edited(RunPublication root, RunPopulation population)
    {
        return new RunPublication(snapshot: root.Snapshot, world: root.World,
                elapsedMilliseconds: root.ElapsedMilliseconds, definitions: root.Definitions, population: population,
                inventory: root.Inventory, combat: root.Combat, loot: root.Loot, succession: root.Succession,
                camp: root.Camp, campaign: root.Campaign);
    }

    /// <summary>Lets a third player wait for the only survivor that would be free without the guest.</summary>
    private static void Wait(FoundationSession session, string freed)
    {
        _ = SurvivorsDeathTests.Join(session: session, binding: "third");
        CampDefeatTests.Slay(session: session, victims: [.. CampDefeatTests.People(session: session).Where(
                predicate: id => id is not Person && !StringComparer.Ordinal.Equals(x: id, y: freed))]);
        session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
        long death = session.ReadSuccession(bindingId: "third").ShouldNotBeNull().DeathGeneration
                .GetValueOrDefault();
        session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: "third",
                deathGeneration: death, sequence: 1)]).Single().Status.ShouldBe(expected: SuccessionStatus.Waiting);
    }
}
