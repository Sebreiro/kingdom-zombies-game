using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the drawn bow, the open bag and the side of an attack on the production host.</summary>
[Trait("Tier", "1")]
public sealed class SurvivorsDrawTests
{
    /// <summary>An aim turns the attacker before a melee strike picks its targets; no aim strikes ahead.</summary>
    [Fact]
    public void Attack_AimBehind_StrikesTheSideOfTheAim()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "ahead", x: -7000);
        SurvivorsMeleeTests.Enemy(session: session, id: "behind", x: -9000);
        Attack(session: session, sequence: 1, x: -9500).Hits.Single().TargetId.ShouldBe(expected: "behind");
        Owner(session: session).Facing.ShouldBe(expected: -1);
        session.Step(elapsedMilliseconds: 2000);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 2).Hits.Single().TargetId
                .ShouldBe(expected: "behind");
        session.Step(elapsedMilliseconds: 2000);
        Attack(session: session, sequence: 3, x: -8000).Hits.Single().TargetId.ShouldBe(expected: "behind");
        session.Step(elapsedMilliseconds: 2000);
        Attack(session: session, sequence: 4, x: 20000).Hits.Single().TargetId.ShouldBe(expected: "ahead");
        Owner(session: session).Facing.ShouldBe(expected: 1);
    }

    /// <summary>An attack also turns the held look, so the next step does not turn the attacker away again.</summary>
    [Fact]
    public void Attack_WhileMoving_KeepsTheNewSide()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Hold(session: session, sequence: 1, input: new LocomotionInput(right: true, look: 1));
        session.Step(elapsedMilliseconds: 100);
        Attack(session: session, sequence: 1, x: -20000).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 100);
        Owner(session: session).Facing.ShouldBe(expected: -1);
        Owner(session: session).MovementPose.ShouldBe(expected: "back");
        Hold(session: session, sequence: 2, input: new LocomotionInput(right: true));
        Attack(session: session, sequence: 2, x: 20000).Status.ShouldBe(expected: CombatStatus.Cooldown);
        session.Step(elapsedMilliseconds: 100);
        Owner(session: session).Facing.ShouldBe(expected: 1);
    }

    /// <summary>A draw keeps its start while later requests move its aim and the side of the archer.</summary>
    [Fact]
    public void Draw_RepeatedRequests_MoveOnlyTheAim()
    {
        FoundationSession session = Archer();
        session.Step(elapsedMilliseconds: 40);
        Draw(session: session, x: 0).ShouldBe(expected: CombatStatus.Accepted);
        Owner(session: session).Draw.ShouldNotBeNull().StartedAt.ShouldBe(expected: 40);
        long revision = session.Snapshot.Revision;
        Draw(session: session, x: 0).ShouldBe(expected: CombatStatus.Accepted);
        session.Snapshot.Revision.ShouldBe(expected: revision);
        session.Step(elapsedMilliseconds: 300);
        Draw(session: session, x: -20000).ShouldBe(expected: CombatStatus.Accepted);
        BowDraw moved = Owner(session: session).Draw.ShouldNotBeNull();
        (moved.StartedAt, moved.Aim.X, Owner(session: session).Facing).ShouldBe(expected: (40m, -20000d, -1));
        Combat(session: session).Arrows.ShouldBeEmpty();
        Owner(session: session).Stamina.ShouldBe(expected: 100);
    }

    /// <summary>The launch speed follows the time of the draw: 30 % at once and all of it after 0.8 s.</summary>
    [Theory]
    [InlineData(0, 7.5)]
    [InlineData(400, 16.25)]
    [InlineData(799, 24.978125)]
    [InlineData(800, 25)]
    [InlineData(5000, 25)]
    public void Release_DrawnTime_DecidesTheLaunchSpeed(long held, double speed)
    {
        FoundationSession session = Archer();
        Draw(session: session, x: 0).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: held);
        Attack(session: session, sequence: 2, x: 0).Status.ShouldBe(expected: CombatStatus.Accepted);
        ProjectileArrow arrow = Combat(session: session).Arrows.Single();
        arrow.Velocity.ShouldBe(expected: ((decimal)speed, 0));
        arrow.Damage.ShouldBe(expected: 22);
        Owner(session: session).Draw.ShouldBeNull();
        Owner(session: session).StrikeAt.ShouldBe(expected: held);
    }

    /// <summary>A shot without a draw leaves with 30 % of the speed and does the same damage.</summary>
    [Fact]
    public void Release_WithoutADraw_HasTheMinimumSpeed()
    {
        FoundationSession session = Archer();
        Attack(session: session, sequence: 1, x: 0).Status.ShouldBe(expected: CombatStatus.Accepted);
        ProjectileArrow arrow = Combat(session: session).Arrows.Single();
        (arrow.Velocity, arrow.Damage).ShouldBe(expected: ((7.5m, 0m), 22m));
    }

    /// <summary>The next draw waits for half of the 1.2 s interval; an earlier request starts at that moment.</summary>
    [Fact]
    public void Draw_AfterAShot_StartsWhenHalfTheIntervalPassed()
    {
        FoundationSession session = Archer();
        Attack(session: session, sequence: 1, x: 0).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 100);
        Draw(session: session, sequence: 2, x: 0).ShouldBe(expected: CombatStatus.Accepted);
        Owner(session: session).Draw.ShouldNotBeNull().StartedAt.ShouldBe(expected: 600);
        session.Step(elapsedMilliseconds: 1100);
        Attack(session: session, sequence: 3, x: 0).Status.ShouldBe(expected: CombatStatus.Accepted);
        Combat(session: session).Arrows.Single().Velocity.x.ShouldBe(expected: 25 * (0.3m + 0.7m * 600 / 800));
        session.Step(elapsedMilliseconds: 900);
        Draw(session: session, sequence: 4, x: 0).ShouldBe(expected: CombatStatus.Accepted);
        Owner(session: session).Draw.ShouldNotBeNull().StartedAt.ShouldBe(expected: 2100);
    }

    /// <summary>Only a living controller with a whole bow, arrows and a real aim can draw.</summary>
    [Fact]
    public void Draw_WithoutBowArrowsOrAim_NamesTheReason()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        Draw(session: session, x: 0).ShouldBe(expected: CombatStatus.IncompatibleHands);
        InventoryItem bow = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand");
        Draw(session: session, x: 0).ShouldBe(expected: CombatStatus.EmptyAmmo);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", quantity: 3);
        Draw(session: session, x: double.NaN).ShouldBe(expected: CombatStatus.InvalidAim);
        session.Postures.Draw(controller: SurvivorsMeleeTests.Control(), sequence: 1, drawn: true, aim: null)
                .ShouldBe(expected: CombatStatus.InvalidAim);
        Draw(session: session, x: 0, sequence: 0).ShouldBe(expected: CombatStatus.StaleRequest);
        session.Postures.Draw(controller: new ItemActionController(sessionId: "combat", bindingId: "local",
                generation: 7), sequence: 1, drawn: true, aim: Aim(x: 0)).ShouldBe(expected: CombatStatus.AccessLost);
        Owner(session: session).Draw.ShouldBeNull();
        Attack(session: session, sequence: 5, x: 0).Status.ShouldBe(expected: CombatStatus.Accepted);
        Draw(session: session, x: 0, sequence: 5).ShouldBe(expected: CombatStatus.StaleRequest);
        Draw(session: session, x: 0, sequence: 6).ShouldBe(expected: CombatStatus.Accepted);
        FoundationSession broken = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: broken, id: "IT-07", slot: "left-hand", condition: 0);
        _ = SurvivorsMeleeTests.Equip(session: broken, id: "IT-02", slot: "right-hand");
        Draw(session: broken, x: 0).ShouldBe(expected: CombatStatus.BrokenWeapon);
        bow.Condition.ShouldBe(expected: 160);
    }

    /// <summary>Every way to stop holding the bow lets the string down without a shot.</summary>
    [Theory]
    [InlineData("let down")]
    [InlineData("bag")]
    [InlineData("hands")]
    [InlineData("silence")]
    [InlineData("death")]
    [InlineData("tired release")]
    public void Draw_Interrupted_EndsWithoutAShot(string cause)
    {
        FoundationSession session = Archer();
        Draw(session: session, x: 0).ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 500);
        Owner(session: session).Draw.ShouldNotBeNull();
        Interrupt(session: session, cause: cause);
        Owner(session: session).Draw.ShouldBeNull();
        Combat(session: session).Arrows.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 500);
        Owner(session: session).Draw.ShouldBeNull();
        if (cause is not ("hands" or "death" or "tired release"))
        {
            Draw(session: session, x: 0, sequence: 9).ShouldBe(expected: CombatStatus.Accepted);
            Owner(session: session).Draw.ShouldNotBeNull().StartedAt.ShouldBe(expected: 1000);
        }
    }

    /// <summary>A player who leaves drops neither a draw nor an open bag on the survivor.</summary>
    [Fact]
    public void Postures_DepartedPlayer_End()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        string survivor = session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: survivor);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: survivor);
        session.Postures.Draw(controller: guest, sequence: 1, drawn: true, aim: Aim(x: 0))
                .ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 700);
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        SurvivorsMeleeTests.Survivor(session: session, id: survivor).Draw.ShouldBeNull();
        ItemActionController again = SurvivorsDeathTests.Join(session: session, binding: "second");
        string next = session.Population.FindLease(bindingId: "second").ShouldNotBeNull().SurvivorId;
        session.Postures.Bag(controller: again, open: true).ShouldBeTrue();
        SurvivorsMeleeTests.Survivor(session: session, id: next).BagOpen.ShouldBeTrue();
        session.RemoveParticipant(bindingId: "second").ShouldBeTrue();
        SurvivorsMeleeTests.Survivor(session: session, id: next).BagOpen.ShouldBeFalse();
    }

    /// <summary>
    /// A survivor that passes to a waiting player in the moment its own player leaves comes with its string let down
    /// and its bag closed: the new player holds nothing that it never began.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Posture_OfASurvivorThatGoesToAWaitingPlayer_Ends(bool bag)
    {
        FoundationSession session = CampDefeatTests.Away();
        ItemActionController guest = SurvivorsDeathTests.Join(session: session);
        _ = SurvivorsDeathTests.Join(session: session, binding: "third");
        string freed = session.Population.FindLivingControl(bindingId: "guest").ShouldNotBeNull().SurvivorId;
        CampDefeatTests.Slay(session: session, victims: [.. CampDefeatTests.People(session: session).Where(
                predicate: id => id is not SurvivorsMeleeTests.Owner && !StringComparer.Ordinal.Equals(x: id,
                        y: freed))]);
        session.Step(elapsedMilliseconds: (long)session.Definitions.RespawnDelay);
        long death = session.ReadSuccession(bindingId: "third").ShouldNotBeNull().DeathGeneration
                .GetValueOrDefault();
        session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "combat", bindingId: "third",
                deathGeneration: death, sequence: 1)]).Single().Status.ShouldBe(expected: SuccessionStatus.Waiting);
        if (bag)
        {
            session.Postures.Bag(controller: guest, open: true).ShouldBeTrue();
        }
        else
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: freed);
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: freed,
                    quantity: 9);
            session.Postures.Draw(controller: guest, sequence: 1, drawn: true, aim: new CombatAim(x: 10_000,
                    y: SurvivorsMeleeTests.LevelAim)).ShouldBe(expected: CombatStatus.Accepted);
        }

        RunSurvivor held = SurvivorsMeleeTests.Survivor(session: session, id: freed);
        (held.BagOpen, held.Draw is not null).ShouldBe(expected: (bag, !bag));
        session.RemoveParticipant(bindingId: "guest").ShouldBeTrue();
        session.Population.FindLivingControl(bindingId: "third").ShouldNotBeNull().SurvivorId.ShouldBe(
                expected: freed);
        RunSurvivor passed = SurvivorsMeleeTests.Survivor(session: session, id: freed);
        (passed.BagOpen, passed.Draw).ShouldBe(expected: (false, null));
    }

    /// <summary>The bag remembers when it opened and closed; travel, a jump, a draw and an attack close it.</summary>
    [Theory]
    [InlineData("close")]
    [InlineData("walk")]
    [InlineData("jump")]
    [InlineData("draw")]
    [InlineData("attack")]
    [InlineData("silence")]
    public void Bag_OpenedAndClosed_KeepsTheTimeOfTheChange(string cause)
    {
        FoundationSession session = Archer();
        Owner(session: session).BagAt.ShouldBeNull();
        session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: false).ShouldBeTrue();
        Owner(session: session).BagAt.ShouldBeNull();
        session.Step(elapsedMilliseconds: 100);
        session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: true).ShouldBeTrue();
        session.Step(elapsedMilliseconds: 100);
        session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: true).ShouldBeTrue();
        Hold(session: session, sequence: 1, input: new LocomotionInput(look: -1));
        session.Step(elapsedMilliseconds: 100);
        RunSurvivor open = Owner(session: session);
        (open.BagOpen, open.BagAt, open.Facing).ShouldBe(expected: (true, 100m, -1));
        Close(session: session, cause: cause);
        RunSurvivor closed = Owner(session: session);
        (closed.BagOpen, closed.BagAt).ShouldBe(expected: (false, 300m));
    }

    /// <summary>A dead survivor holds no bag open, and a wrong controller opens none.</summary>
    [Fact]
    public void Bag_DeadOrForeignController_StaysClosed()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.Postures.Bag(controller: new ItemActionController(sessionId: "combat", bindingId: "local",
                generation: 7), open: true).ShouldBeFalse();
        session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: true).ShouldBeTrue();
        Kill(session: session);
        Owner(session: session).BagOpen.ShouldBeFalse();
        session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: true).ShouldBeFalse();
    }

    /// <summary>
    /// A survivor without a player shoots at full draw along the low arc, so it hits a man near and far, and its
    /// strike points along the launch direction. The same aim held by a player falls short.
    /// </summary>
    [Theory]
    [InlineData(1500)]
    [InlineData(8000)]
    [InlineData(20000)]
    [InlineData(40000)]
    public void UncontrolledArcher_AnyRange_HitsAlongTheArc(long distance)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        long position = -8000 + distance;
        SurvivorsMeleeTests.Enemy(session: session, id: "archer", x: position);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: "archer");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: "archer");
        var aim = new CombatAim(x: -8000, y: 1000);
        session.AttackUncontrolled(survivorId: "archer", sequence: 1, aim: aim).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        ProjectileArrow arrow = Combat(session: session).Arrows.Single();
        RunSurvivor archer = SurvivorsMeleeTests.Survivor(session: session, id: "archer");
        (decimal x, decimal y) = arrow.Velocity;
        (x * x + y * y).ShouldBe(expected: 625, tolerance: 0.000001m);
        CombatAim sight = archer.StrikeAim.ShouldNotBeNull();
        (((decimal)sight.Y - arrow.Position.y) * x).ShouldBe(expected: ((decimal)sight.X - arrow.Position.x) * y,
                tolerance: 0.001m);
        Math.Sign(value: (decimal)sight.X - arrow.Position.x).ShouldBe(expected: -1);
        archer.Facing.ShouldBe(expected: -1);
        session.Step(elapsedMilliseconds: 2500);
        ProjectileImpact impact = Combat(session: session).Impacts.Single();
        (impact.TargetId, impact.Damage).ShouldBe(expected: (SurvivorsMeleeTests.Owner, 22m));
    }

    /// <summary>The published arrow carries its velocity at the published moment, so it tilts along its path.</summary>
    [Fact]
    public void PublishedArrow_InFlight_TiltsAlongItsPath()
    {
        FoundationSession session = Archer();
        BowShots.Loose(session: session, aim: Aim(x: 0)).Status.ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: 250);
        JsonElement row = session.ReadRunPublic().ShouldNotBeNull().world
                .GetProperty(propertyName: "Arrows").EnumerateArray().Single();
        row.GetProperty(propertyName: "X").GetDecimal().ShouldBe(expected: -8000 + 25 * 250);
        row.GetProperty(propertyName: "Y").GetDecimal().ShouldBe(expected: 1600 - 0.0056m * 250 * 250);
        row.GetProperty(propertyName: "VelocityX").GetDecimal().ShouldBe(expected: 25);
        row.GetProperty(propertyName: "VelocityY").GetDecimal().ShouldBe(expected: -0.0112m * 250);
    }

    private static FoundationSession Archer()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", quantity: 5);
        return session;
    }

    private static void Interrupt(FoundationSession session, string cause)
    {
        switch (cause)
        {
            case "let down":
                session.Postures.Draw(controller: SurvivorsMeleeTests.Control(), sequence: 2, drawn: false, aim: null)
                        .ShouldBe(expected: CombatStatus.Accepted);
                break;
            case "bag":
                session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: true).ShouldBeTrue();
                break;
            case "hands":
                long arrows = session.Inventory.Equipped(survivorId: SurvivorsMeleeTests.Owner, slot: "right-hand")
                        .ShouldNotBeNull().Id;
                session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.RemoveOne(inventory: inventory,
                        expected: inventory.PathTo(itemId: arrows))).ShouldBeTrue();
                Owner(session: session).Draw.ShouldNotBeNull();
                for (int left = 0; left < 4; left++)
                {
                    session.TryEditInventory(edit: (inventory, _, _) => RunItemTransfer.RemoveOne(
                            inventory: inventory, expected: inventory.PathTo(itemId: arrows))).ShouldBeTrue();
                }

                break;
            case "silence":
                session.StopHeldMovement(bindingId: "local");
                break;
            case "death":
                Kill(session: session);
                break;
            default:
                session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 100, stamina: 0)
                        .ShouldBeTrue();
                Attack(session: session, sequence: 2, x: 0).Status
                        .ShouldBe(expected: CombatStatus.InsufficientStamina);
                break;
        }
    }

    private static void Close(FoundationSession session, string cause)
    {
        switch (cause)
        {
            case "walk":
                Hold(session: session, sequence: 2, input: new LocomotionInput(right: true));
                break;
            case "jump":
                Hold(session: session, sequence: 2, input: new LocomotionInput(jump: true));
                break;
            case "draw":
                Draw(session: session, x: 0).ShouldBe(expected: CombatStatus.Accepted);
                break;
            case "attack":
                Attack(session: session, sequence: 1, x: 0).Status.ShouldBe(expected: CombatStatus.Accepted);
                break;
            case "silence":
                session.StopHeldMovement(bindingId: "local");
                break;
            default:
                session.Postures.Bag(controller: SurvivorsMeleeTests.Control(), open: false).ShouldBeTrue();
                break;
        }
    }

    private static void Kill(FoundationSession session)
    {
        SurvivorsMeleeTests.Enemy(session: session, id: "killer", x: -7500);
        session.TryUpdateVitals(survivorId: SurvivorsMeleeTests.Owner, health: 1, stamina: 100).ShouldBeTrue();
        session.AttackUncontrolled(survivorId: "killer", sequence: 1).Hits.Single().Lethal.ShouldBeTrue();
    }

    private static CombatStatus Draw(FoundationSession session, double x, long sequence = 1)
    {
        return session.Postures.Draw(controller: SurvivorsMeleeTests.Control(), sequence: sequence, drawn: true,
                aim: Aim(x: x));
    }

    private static CombatOutcome Attack(FoundationSession session, long sequence, double x)
    {
        return session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence, aim: Aim(x: x));
    }

    private static CombatAim Aim(double x)
    {
        return new CombatAim(x: x, y: SurvivorsMeleeTests.LevelAim);
    }

    private static void Hold(FoundationSession session, long sequence, LocomotionInput input)
    {
        session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: sequence, input: input)
                .accepted.ShouldBeTrue();
    }

    private static RunSurvivor Owner(FoundationSession session)
    {
        return SurvivorsMeleeTests.Survivor(session: session);
    }

    private static CombatState Combat(FoundationSession session)
    {
        return CampSeamTests.Root(session: session).Combat;
    }
}
