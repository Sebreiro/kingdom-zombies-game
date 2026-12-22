using System;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that the client's arrow path is the path of the host's arrow.</summary>
[Trait("Tier", "1")]
public sealed class ArrowPathTests
{
    /// <summary>The client's constants repeat the authored combat rules.</summary>
    [Fact]
    public void Constants_ArrowRules_EqualTheAuthoredOnes()
    {
        RunDefinitions definitions = SurvivorsMeleeTests.Start().Definitions;
        ProjectileDefinition arrow = definitions.Combat.Arrow;
        ArrowPath.Speed.ShouldBe(expected: (double)arrow.Speed);
        ArrowPath.Gravity.ShouldBe(expected: (double)arrow.Gravity);
        ((decimal)ArrowPath.LifetimeMilliseconds).ShouldBe(expected: arrow.Lifetime);
        ArrowPath.MinimumShare.ShouldBe(expected: (double)definitions.Combat.Draw.MinimumSpeed);
        ArrowPath.Release(feet: (3, 5)).ShouldBe(expected: (3, 5 + (double)RunProjectiles.ReleaseHeightSubunits));
    }

    /// <summary>
    /// A shot flies along the path that the drawn bow previewed right before it, for every power and direction, and
    /// ends where the preview ends.
    /// </summary>
    [Theory]
    [InlineData(0, 2000, 1600)]
    [InlineData(200, 4000, 9000)]
    [InlineData(400, -30000, 4500)]
    [InlineData(700, -9000, 300)]
    [InlineData(800, 12000, 20000)]
    [InlineData(1500, 20000, 1700)]
    public void End_DrawnBow_MatchesTheHostsArrow(int hold, int aimX, int aimY)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand");
        var aim = new CombatAim(x: aimX, y: aimY);
        DrawAt(session: session, aim: aim);
        session.Step(elapsedMilliseconds: hold);
        EquipmentProjectionFrame before = Frame(session: session);
        LocalDraw draw = LocalDraw.Read(actor: before.Actors[0], elapsed: before.Elapsed, pointer: null)
                .ShouldNotBeNull();
        (draw.StartedAt, draw.Fraction, draw.Release, draw.Aim).ShouldBe(
                expected: (0, Math.Min(val1: 1, val2: hold / 800.0), (-8000, 1600), (aimX, aimY)));
        (double x, double y) velocity = ArrowPath.Launch(release: draw.Release, aim: draw.Aim, fraction: draw.Fraction)
                .ShouldNotBeNull();
        double flight = ArrowPath.End(release: draw.Release, velocity: velocity, ground: 0);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 2, aim: aim).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        (double x, double y) end = ArrowPath.At(release: draw.Release, velocity: velocity, age: flight);
        end.y.ShouldBe(expected: 0, tolerance: 0.0001);
        for (double age = 0; age < flight; age += 50)
        {
            (double x, double y) = ArrowPath.At(release: draw.Release, velocity: velocity, age: age);
            EquipmentProjectionArrow arrow = Frame(session: session).Arrows.Single();
            arrow.At.x.ShouldBe(expected: x, tolerance: 0.01);
            arrow.At.y.ShouldBe(expected: y, tolerance: 0.01);
            session.Step(elapsedMilliseconds: 50);
        }

        EquipmentProjectionImpact impact = Frame(session: session).Impacts.Single();
        impact.At.x.ShouldBe(expected: end.x, tolerance: 0.01);
        impact.At.y.ShouldBe(expected: 0, tolerance: 0.01);
    }

    /// <summary>
    /// A shot straight up ends with the arrow's life, a shot from the ground ends at once, and an aim at the release
    /// point has no launch.
    /// </summary>
    [Fact]
    public void End_Limits_EndTheFlight()
    {
        (double x, double y) up = ArrowPath.Launch(release: (0, 1600), aim: (0, 9000), fraction: 1).ShouldNotBeNull();
        ArrowPath.End(release: (0, 1600), velocity: up, ground: 0).ShouldBe(expected: 4000);
        ArrowPath.At(release: (0, 1600), velocity: up, age: 4000).ShouldBe(
                expected: (0, 1600 + 25 * 4000 - 0.0112 * 4000 * 4000 / 2));
        ArrowPath.End(release: (0, 0), velocity: (25, 0), ground: 0).ShouldBe(expected: 0);
        ArrowPath.Launch(release: (0, 1600), aim: (0, 1600), fraction: 1).ShouldBeNull();
    }

    /// <summary>A camp archer is drawn looking along the launch direction of the arrow the host looses.</summary>
    [Theory]
    [InlineData(12000, 0)]
    [InlineData(-24000, 1000)]
    [InlineData(300, 0)]
    [InlineData(90000, 0)]
    [InlineData(0, 0)]
    public void Sight_CampArcher_FollowsTheLaunchDirection(int x, int y)
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        ProjectileArrow arrow = RunProjectiles.LaunchFrom(combat: CampSeamTests.Root(session: session).Combat,
                definitions: session.Definitions, now: 0, sourceId: "tower", origin: (0, 6850),
                aim: new CombatAim(x: x, y: y), damage: 1).ShouldNotBeNull();
        CombatAim expected = RunProjectiles.Sight(arrow: arrow);
        (double x, double y) sight = ArrowPath.Sight(release: (0, 6850), target: (x, y));
        sight.x.ShouldBe(expected: expected.X, tolerance: 0.001);
        sight.y.ShouldBe(expected: expected.Y, tolerance: 0.001);
    }

    private static void DrawAt(FoundationSession session, CombatAim aim)
    {
        session.Postures.Draw(controller: SurvivorsMeleeTests.Control(), sequence: 1, drawn: true, aim: aim)
                .ShouldBe(expected: CombatStatus.Accepted);
    }

    private static EquipmentProjectionFrame Frame(FoundationSession session)
    {
        return FoundationEquipmentProjection.Read(revision: 1, world: session.ReadRunPublic().ShouldNotBeNull().world);
    }
}
