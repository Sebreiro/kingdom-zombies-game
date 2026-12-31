using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a spitter attacks from its distance, that one spit has one end and at most one victim, and that the
/// death of a bloater changes nothing around it. All places are world places. The origin of the world is at 8,000, so
/// a wrong coordinate shows.
/// </summary>
[Trait("Tier", "1")]
public sealed class SpitAndAcidTests
{
    /// <summary>
    /// A spitter stands 10 u from a survivor, spits in its first step instead of walking closer, and hits. The run is
    /// restored in the flight, at the impact and after it.
    /// </summary>
    [Fact]
    public void SpitTracer_SpitterHitsASurvivor()
    {
        FoundationSession session = Facing(spitter: 30_000, person: 20_000);
        session.Step(elapsedMilliseconds: 16);
        RunSurvivor spitter = Body(session: session);
        (spitter.Health, spitter.Stamina, spitter.AttackAvailableAt, spitter.StrikeAt, spitter.Strikes)
                .ShouldBe(expected: (80, 94, 3016, 16, 0));
        spitter.StrikeAim.ShouldBe(expected: new CombatAim(x: 20_000, y: 1000));
        Standing(session: session).ShouldBe(expected: 30_000);
        ProjectileArrow spit = Combat(session: session).Arrows.ShouldHaveSingleItem();
        (spit.Type, spit.SourceId, spit.SourceKind, spit.Hostile, spit.Damage).ShouldBe(
                expected: (ProjectileType.Spit, First, DamageSourceKind.Survivor, true, 12));
        (spit.LaunchedAt, spit.ExpiresAt, spit.Position, spit.Path.Acceleration).ShouldBe(
                expected: (16, 3016, (30_000, 1600), 0));
        CampOrderTests.RoundTrip(session: session);

        session.Step(elapsedMilliseconds: 1250);
        ProjectileImpact impact = Combat(session: session).Impacts.ShouldHaveSingleItem();
        (impact.Type, impact.Kind, impact.TargetId, impact.Damage, impact.Hit?.Raw).ShouldBe(
                expected: (ProjectileType.Spit, ProjectileKind.Survivor, Person, 12, 12));
        SurvivorsMeleeTests.Survivor(session: session, id: Person).Health.ShouldBe(expected: 88);
        ProjectileMark mark = Combat(session: session).Marks.ShouldHaveSingleItem();
        (mark.Type, mark.ArrowId, mark.At).ShouldBe(expected: (ProjectileType.Spit, spit.Id, impact.At));
        CampOrderTests.RoundTrip(session: session);

        FoundationSession shown = Facing(spitter: 30_000, person: 20_000);
        shown.Step(elapsedMilliseconds: 16);
        shown.Step(elapsedMilliseconds: 1250);
        long over = (long)decimal.Ceiling(d: impact.At + 1000);
        shown.Step(elapsedMilliseconds: over - 1 - CampOrderTests.Root(session: shown).ElapsedMilliseconds);
        Combat(session: shown).Marks.ShouldHaveSingleItem();
        shown.Step(elapsedMilliseconds: 1);
        Combat(session: shown).Marks.ShouldBeEmpty();
        CampOrderTests.RoundTrip(session: shown);
        Combat(session: shown).Impacts.ShouldBeEmpty();
        SurvivorsMeleeTests.Survivor(session: shown, id: Person).Health.ShouldBe(expected: 88);
    }

    /// <summary>
    /// The host and a guest never get a spit as an arrow, neither in the flight nor at its end: its type names it.
    /// The arrow of a player in the same root keeps both rows, and both worlds stay readable.
    /// </summary>
    [Fact]
    public void PublicWorld_Spit_IsNoArrow()
    {
        FoundationSession session = Facing(spitter: 30_000, person: 20_000);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: Person);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: Person);
        session.Step(elapsedMilliseconds: 16);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: 0, y: 5000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        (long spit, long arrow) = (1, 2);
        Combat(session: session).Arrows.Select(selector: row => (row.Id, row.Type)).ShouldBe(
                expected: [(spit, ProjectileType.Spit), (arrow, ProjectileType.Arrow)]);
        foreach (JsonElement world in Worlds(session: session))
        {
            FoundationEquipmentProjection.Read(revision: 1, world: world).Arrows.Select(selector: row => (row.Id,
                    row.Type)).ShouldBe(expected: [(arrow, "Arrow"), (spit, "Spit")]);
        }

        session.Step(elapsedMilliseconds: 1250);
        Combat(session: session).Arrows.ShouldBeEmpty();
        Combat(session: session).Marks.Select(selector: row => row.ArrowId).Order().ShouldBe(expected: [spit, arrow]);
        foreach (JsonElement world in Worlds(session: session))
        {
            FoundationEquipmentProjection.Read(revision: 1, world: world).Impacts.Select(selector: row => row.Id)
                    .ShouldContain(expected: arrow);
            world.GetProperty(propertyName: "Impacts").EnumerateArray().Where(predicate: row =>
                    row.GetProperty(propertyName: "Id").GetInt64() == spit).ShouldAllBe(elementPredicate: row =>
                            Named(row: row));
        }
    }

    /// <summary>
    /// The arrows of a player, a tower and a zombie are arrows in the flight and at the end, also after a restore. A
    /// saved row with an unknown type is refused, and so is a spit that no zombie can have thrown.
    /// </summary>
    [Fact]
    public void Projectile_ArrowRows_KeepTheirType()
    {
        FoundationSession player = Field(person: 20_000);
        CampSafetyTests.Threat(session: player, id: "stand-in", x: Local(at: 23_000));
        _ = SurvivorsMeleeTests.Equip(session: player, id: "IT-07", slot: "right-hand", owner: Person);
        _ = SurvivorsMeleeTests.Equip(session: player, id: "IT-02", slot: "left-hand", owner: Person);
        BowShots.Loose(session: player, aim: new CombatAim(x: 23_000, y: 1600)).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        CheckArrow(session: player, friendly: true);

        FoundationSession tower = CampGuardTests.Tracer();
        tower.Step(elapsedMilliseconds: 1000);
        CheckArrow(session: tower, friendly: true);

        FoundationSession zombie = Field(person: 20_000);
        CampGuardTests.Hostile(session: zombie, id: "hostile-a", contactX: 26_000, bow: true);
        zombie.AttackUncontrolled(survivorId: "hostile-a", sequence: 1, aim: new CombatAim(x: 20_000, y: 1000)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        CheckArrow(session: zombie, friendly: false);
    }

    /// <summary>
    /// A wall in the way takes the spit from 16,000 subunits before its face and not from 16,001, and a survivor from
    /// 12,000 and not from 12,001. The spit flies for 3,000 ms: it still hits at exactly that time, and a survivor one
    /// subunit farther away is safe.
    /// </summary>
    [Fact]
    public void Phase08_E044_RangesAndLifetimeAreInclusive()
    {
        foreach ((decimal more, int spits) in new[] { (0m, 1), (1m, 0) })
        {
            FoundationSession wall = Field(person: -30_000);
            Build(session: wall, defenses: [Wall()]);
            _ = Add(session: wall, archetype: "spitter", at: Face(session: wall) + 16_000 + more);
            wall.Step(elapsedMilliseconds: 0);
            Choice(session: wall).ShouldBe(expected: (WallId, -(int)more, more == 0 ? null
                    : Face(session: wall) + 16_000));
            Shots(session: wall).ShouldBe(expected: spits);

            FoundationSession person = Field(person: 60_000);
            _ = Add(session: person, archetype: "spitter", at: 72_000 + more);
            person.Step(elapsedMilliseconds: 0);
            Choice(session: person).ShouldBe(expected: more == 0 ? (Person, 0, null)
                    : (RunCampSites.MainId, -1, 16_250));
            Aim(session: person, target: Person);
            Shots(session: person).ShouldBe(expected: spits);
        }

        foreach ((decimal at, bool hits) in new[] { (5750m, true), (5749m, false) })
        {
            FoundationSession session = Facing(spitter: 30_000, person: 20_000);
            session.Step(elapsedMilliseconds: 16);
            Edit(session: session, name: "Arrows", edit: row => row["Velocity"] = Pair(x: -8, y: 0));
            Place(session: session, id: Person, at: at);
            session.Step(elapsedMilliseconds: 2999);
            Combat(session: session).Impacts.ShouldBeEmpty();
            Combat(session: session).Arrows.ShouldHaveSingleItem();
            session.Step(elapsedMilliseconds: 1);
            Combat(session: session).Impacts.Select(selector: row => row.At).ShouldBe(expected: hits ? [3016m] : []);
            Combat(session: session).Arrows.ShouldBeEmpty();
            Body(session: session, id: Person).Health.ShouldBe(expected: hits ? 88 : 100);
        }
    }

    /// <summary>
    /// A spit that reaches terrain, a wall and two survivors at the same time hits the terrain. Without the terrain it
    /// hits the wall, and without both the survivor with the lower ID. Nobody else is hurt.
    /// </summary>
    [Theory]
    [InlineData(true, true, "rock")]
    [InlineData(false, true, WallId)]
    [InlineData(false, false, Person)]
    public void Phase08_E045_EqualContactsHaveOneOrder(bool rock, bool wall, string target)
    {
        ProjectileKind kind = rock ? ProjectileKind.Terrain : wall ? ProjectileKind.Defense : ProjectileKind.Survivor;
        FoundationSession session = Range(blockers: rock ? [new WorldBlocker(id: "rock", minimum: new WorldPoint(
                x: -8750, y: 0), maximum: new WorldPoint(x: -7750, y: 3000))] : [], defenses: wall
                        ? [new WorldDefense(id: WallId, contact: new WorldPoint(x: -8000, y: 0), completed: true,
                                living: true, isWall: true)] : []);
        session.Population.Survivors.Count(predicate: row => !row.Hostile && row.PositionSubunitsExact == -8000)
                .ShouldBeGreaterThan(expected: 1);
        Throw(session: session, id: "thrower-1");
        session.Step(elapsedMilliseconds: 1000);
        ProjectileImpact impact = Combat(session: session).Impacts.ShouldHaveSingleItem();
        (impact.Kind, impact.TargetId, impact.At).ShouldBe(expected: (kind, target, 718.75m));
        impact.Damage.ShouldBe(expected: rock ? 0 : 12);
        CampOrderTests.Root(session: session).World.Defenses.Sum(selector: row => row.Health).ShouldBe(
                expected: !wall ? 0 : rock ? 100 : 88);
        foreach (RunSurvivor row in session.Population.Survivors)
        {
            row.Health.ShouldBe(expected: kind == ProjectileKind.Survivor && CampOrderTests.Same(left: row.Id,
                    right: target) ? 88 : 100);
        }

        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// A spit whose target went away ends on the ground behind that place when it was near. From 16 u it does not come
    /// down in its time and is gone after 3,000 ms without an end.
    /// </summary>
    [Fact]
    public void Phase08_E046_SpitThatMeetsNobodyEndsAlone()
    {
        FoundationSession near = Facing(spitter: 30_000, person: 25_000);
        near.Step(elapsedMilliseconds: 16);
        Place(session: near, id: Person, at: -30_000);
        near.Step(elapsedMilliseconds: 1000);
        Combat(session: near).Arrows.ShouldHaveSingleItem();
        near.Step(elapsedMilliseconds: 1000);
        ProjectileImpact ground = Combat(session: near).Impacts.ShouldHaveSingleItem();
        (ground.Type, ground.Kind, ground.TargetId, ground.Damage, ground.Hit).ShouldBe(
                expected: (ProjectileType.Spit, ProjectileKind.Terrain, RunProjectiles.GroundId, 0, null));
        (decimal x, decimal y) = Combat(session: near).Marks.ShouldHaveSingleItem().Position;
        (Math.Round(d: x, decimals: 3), Math.Round(d: y, decimals: 3)).ShouldBe(expected: (16_666.667m, 0));
        CampOrderTests.RoundTrip(session: near);
        Body(session: near, id: Person).Health.ShouldBe(expected: 100);

        FoundationSession far = Field(person: -30_000);
        Build(session: far, defenses: [Wall()]);
        _ = Add(session: far, archetype: "spitter", at: Face(session: far) + 16_000);
        far.Step(elapsedMilliseconds: 0);
        far.Step(elapsedMilliseconds: 16);
        Combat(session: far).Arrows.ShouldHaveSingleItem().Aim.ShouldBe(expected: new CombatAim(x: 25_000, y: 1250));
        Build(session: far, defenses: []);
        far.Step(elapsedMilliseconds: 2999);
        Combat(session: far).Arrows.ShouldHaveSingleItem();
        far.Step(elapsedMilliseconds: 1);
        (Combat(session: far).Arrows.Length, Combat(session: far).Impacts.Length, Combat(session: far).Marks.Length)
                .ShouldBe(expected: (0, 0, 0));
        CampOrderTests.RoundTrip(session: far);
    }

    /// <summary>
    /// Behind the first body stand a second one and a wall. The spit hits the first one, once, and the others keep
    /// everything they have, in one long step and in many short ones.
    /// </summary>
    [Theory]
    [InlineData(3000)]
    [InlineData(16)]
    public void Phase08_E047_OneSpitHasOneVictim(int length)
    {
        FoundationSession session = Range(blockers: [], defenses: [new WorldDefense(id: WallId,
                contact: new WorldPoint(x: -8600, y: 0), completed: true, living: true, isWall: true)]);
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: Person, x: -7900));
        RunSurvivor[] others = Others(session: session);
        others.ShouldNotBeEmpty();
        Throw(session: session, id: "thrower-1");
        int ends = 0;
        for (int time = 0; time < 3000; time += length)
        {
            session.Step(elapsedMilliseconds: length);
            ends += Combat(session: session).Impacts.Length;
        }

        ends.ShouldBe(expected: 1);
        Combat(session: session).Arrows.ShouldBeEmpty();
        Body(session: session, id: Person).Health.ShouldBe(expected: 88);
        Others(session: session).Select(selector: Fate).ShouldBe(expected: others.Select(selector: Fate));
        CampOrderTests.Root(session: session).World.Defenses.ShouldHaveSingleItem().Health.ShouldBe(expected: 100);
    }

    /// <summary>
    /// A survivor walks away from the spit. The time of the contact is the same with 6 places for one step and for
    /// steps of 16 ms, and it is later than for a survivor that stands.
    /// </summary>
    [Fact]
    public void Phase08_E048_ContactWithAWalkerIsExact()
    {
        decimal[] times =
        [
            .. new[] { (true, 2000), (true, 16), (false, 2000) }.Select(selector: pair =>
            {
                FoundationSession session = Facing(spitter: 28_000, person: 20_000);
                session.Step(elapsedMilliseconds: 16);
                if (pair.Item1)
                {
                    session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: 1,
                            input: new LocomotionInput(left: true)).accepted.ShouldBeTrue();
                }

                for (int time = 0; time < 2000; time += pair.Item2)
                {
                    session.Step(elapsedMilliseconds: pair.Item2);
                }

                Body(session: session, id: Person).Health.ShouldBe(expected: 88);
                return Math.Round(d: Combat(session: session).Marks.Single(predicate: mark => mark.ArrowId == 1).At,
                        decimals: 6);
            }),
        ];
        times[1].ShouldBe(expected: times[0]);
        times[0].ShouldBeGreaterThan(expected: times[2] + 500);
        decimal.Truncate(d: times[0]).ShouldNotBe(expected: times[0]);
    }

    /// <summary>
    /// The end of a spit is in one publication. A run that was restored in the flight and at the impact gives the same
    /// bytes as one that was not, and nobody is hit twice.
    /// </summary>
    [Fact]
    public void Phase08_E049_RestoreGivesNoSecondHit()
    {
        FoundationSession plain = Facing(spitter: 30_000, person: 20_000);
        FoundationSession restored = Facing(spitter: 30_000, person: 20_000);
        int[] ends = [0, 1, 0, 0];
        long[] steps = [16, 1250, 16, 1000];
        for (int index = 0; index < steps.Length; index++)
        {
            plain.Step(elapsedMilliseconds: steps[index]);
            restored.Step(elapsedMilliseconds: steps[index]);
            CampOrderTests.RoundTrip(session: restored);
            restored.CaptureRunSnapshot().ShouldBe(expected: plain.CaptureRunSnapshot());
            Combat(session: restored).Impacts.Length.ShouldBe(expected: ends[index]);
            Body(session: restored, id: Person).Health.ShouldBe(expected: index == 0 ? 100 : 88);
        }
    }

    /// <summary>
    /// Two spits reach a survivor with 12 health in one step. The first one kills it, and the second one flies on to
    /// the next survivor, or to the ground when nobody stands there.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Phase08_E050_SecondSpitPassesTheDead(bool behind)
    {
        const string Next = "survivor-02";
        FoundationSession session = Range(blockers: [], defenses: []);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            foreach (RunSurvivor row in Others(session: session))
            {
                CampSafetyTests.Move(root: root, id: row.Id, x: behind && CampOrderTests.Same(left: row.Id,
                        right: Next) ? -9000 : -200_000);
            }
        });
        session.TryUpdateVitals(survivorId: Person, health: 12, stamina: 100).ShouldBeTrue();
        Throw(session: session, id: "thrower-1");
        Throw(session: session, id: "thrower-2");
        Edit(session: session, name: "Arrows", edit: row => row["Velocity"] = Pair(x: -8, y: -1));
        session.Step(elapsedMilliseconds: 1700);
        ProjectileImpact[] impacts = [.. Combat(session: session).Impacts];
        impacts.Select(selector: row => (row.ArrowId, row.Kind, row.TargetId)).ShouldBe(expected:
        [
            (1, ProjectileKind.Survivor, Person), behind ? (2, ProjectileKind.Survivor, Next)
                    : (2, ProjectileKind.Terrain, RunProjectiles.GroundId),
        ]);
        impacts[0].Hit.ShouldNotBeNull().Lethal.ShouldBeTrue();
        impacts[1].At.ShouldBe(expected: behind ? 843.75m : 1600);
        Body(session: session, id: Next).Health.ShouldBe(expected: behind ? 88 : 100);
        CampOrderTests.Root(session: session).Loot.Deaths.ShouldHaveSingleItem();
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// AC-15: the spit does 12 before armor, which counts and wears as for any hit. It passes another zombie on its way
    /// and leaves it unhurt.
    /// </summary>
    [Fact]
    public void Spit_ArmorAndAllies_FollowTheCommonRules()
    {
        FoundationSession session = Facing(spitter: 30_000, person: 20_000);
        string ally = Add(session: session, archetype: "shambler", at: 25_000);
        long armor = SurvivorsMeleeTests.Equip(session: session, id: "IT-19", slot: "body-armor", owner: Person).Id;
        decimal condition = session.Inventory.Find(itemId: armor)?.Condition ?? 0;
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: 1250);
        ArmorDefinition rule = session.Definitions.Combat.ArmorByItem["IT-19"];
        DamageHit hit = Combat(session: session).Impacts.ShouldHaveSingleItem().Hit.ShouldNotBeNull();
        (hit.TargetId, hit.Raw, hit.Damage).ShouldBe(expected: (Person, 12, 12 * (1 - rule.Reduction)));
        hit.Damage.ShouldBeLessThan(expected: 12);
        session.Inventory.Find(itemId: armor).ShouldNotBeNull()
                .Condition.ShouldBe(expected: condition - (12 * rule.Wear));
        Body(session: session, id: ally).Health.ShouldBe(expected: 65);
    }

    /// <summary>
    /// A spitter stops 16 u before the face of the wall in its way and spits at it. When the wall falls, it walks on to
    /// the same distance from the main building and spits there.
    /// </summary>
    [Fact]
    public void Spitter_AtAWall_KeepsItsDistance()
    {
        FoundationSession session = Field(person: -30_000);
        _ = Add(session: session, archetype: "spitter", at: 45_000);
        Build(session: session, defenses: [Wall() with { Health = 20 }]);
        CampOrderTests.EditStructure(session: session, id: WallId, edit: row =>
        {
            row["CompletedTier"] = 1;
            row["LastCompletedTier"] = 1;
        });
        session.Step(elapsedMilliseconds: 0);
        decimal stop = Face(session: session) + 16_000;
        Choice(session: session).ShouldBe(expected: (WallId, -1, stop));
        decimal[] health =
        [
            .. Enumerable.Range(start: 0, count: 60).Select(selector: _ =>
            {
                session.Step(elapsedMilliseconds: 250);
                return CampOrderTests.Defense(session: session, id: WallId).ShouldNotBeNull().Health;
            }).Distinct(),
        ];
        health.ShouldBe(expected: [20, 8, 0]);
        Combat(session: session).FatalHits.ShouldBeEmpty();
        Standing(session: session).ShouldBeLessThan(expected: stop);
        CampOrderTests.RoundTrip(session: session);
        for (int step = 0; step < 100; step++)
        {
            session.Step(elapsedMilliseconds: 250);
        }

        Standing(session: session).ShouldBe(expected: 16_250);
        Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, 0, null));
        decimal full = CampOrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull().Health;
        session.Step(elapsedMilliseconds: 3000);
        CampOrderTests.Defense(session: session, id: RunCampSites.MainId).ShouldNotBeNull()
                .Health.ShouldBe(expected: full - 12);
    }

    /// <summary>
    /// A tower without a wall before it takes spit only within the threat range of 12 u, although spit reaches a wall
    /// from 16 u. It remembers who hit it.
    /// </summary>
    [Fact]
    public void Spitter_ExposedTower_UsesTheThreatRange()
    {
        const string Tower = "right.tower.1";
        foreach ((decimal more, int spits) in new[] { (0m, 1), (1m, 0) })
        {
            FoundationSession session = Field(person: -30_000);
            decimal side = Raise(session: session, id: Tower, at: 21_000);
            _ = Add(session: session, archetype: "spitter", at: side + 12_000 + more);
            session.Step(elapsedMilliseconds: 0);
            Choice(session: session).target.ShouldBe(expected: more == 0 ? Tower : RunCampSites.MainId);
            Aim(session: session, target: Tower);
            Shots(session: session).ShouldBe(expected: spits);
            if (spits == 1)
            {
                session.Step(elapsedMilliseconds: 16);
                session.Step(elapsedMilliseconds: 1600);
                CampOrderTests.Root(session: session).Camp.Guards.Attackers.ShouldHaveSingleItem().SurvivorId
                        .ShouldBe(expected: First);
            }
        }
    }

    /// <summary>
    /// A survivor in the reach of the hands is struck with the fists of the spitter and in their time. It is not spat
    /// at, also not while the fists wind up or wait.
    /// </summary>
    [Fact]
    public void Spitter_TargetInContact_Strikes()
    {
        FoundationSession session = Facing(spitter: 21_100, person: 20_000);
        foreach ((long step, int strikes, int landed) in new[]
        {
            (16L, 1, 0), (FightDriver.WindUp, 1, 1), (949, 1, 1), (1, 2, 1), (FightDriver.WindUp, 2, 2),
        })
        {
            session.Step(elapsedMilliseconds: step);
            RunSurvivor spitter = Body(session: session);
            (spitter.Strikes, spitter.StrikeAim).ShouldBe(expected: (strikes, null));
            Body(session: session, id: Person).Health.ShouldBe(expected: 100 - (6 * landed));
            Combat(session: session).LastArrowId.ShouldBe(expected: 0);
        }
    }

    /// <summary>
    /// A spitter without the stamina for a spit waits, and one whose target is gone does nothing. Neither pays, and no
    /// shot can pass the last projectile number.
    /// </summary>
    [Fact]
    public void Spit_Refused_CostsNothing()
    {
        FoundationSession session = Facing(spitter: 30_000, person: 20_000);
        foreach (Action<JsonObject> edit in new Action<JsonObject>[]
        {
            root => CampSafetyTests.Survivor(root: root, id: First)["Stamina"] = 5.9m,
            root => CampSafetyTests.Survivor(root: root, id: First)["AttackAvailableAt"] = 1,
            root => root["Combat"].ShouldNotBeNull()["LastArrowId"] = long.MaxValue,
            root => CampaignRootTests.Row(root: root, name: "Zombies", index: 0)["TargetId"] = "nobody",
            root => CampaignRootTests.Row(root: root, name: "Zombies", index: 0)["TargetId"] = null,
        })
        {
            byte[] baseline = session.CaptureRunSnapshot();
            CampOrderTests.Seed(session: session, edit: edit);
            RunPublication before = CampOrderTests.Root(session: session);
            Acted(session: session).Population.ShouldBeSameAs(expected: before.Population);
            session.TryRestoreRunSnapshot(data: baseline, error: out string? error).ShouldBeTrue(
                    customMessage: error);
        }

        Shots(session: session).ShouldBe(expected: 1);
    }

    /// <summary>
    /// A spitter that defends its portal stops 12 u before the person that threatens it. With a wall between them it
    /// stops 16 u before the wall.
    /// </summary>
    [Fact]
    public void Spitter_DefendsAPortal_KeepsBothRanges()
    {
        FoundationSession session = Field(person: 90_000);
        ZombieArchetypeTests.Zombie(session: session, archetype: "spitter", x: Local(at: 60_000),
                wave: "wave.defense.right.portal.1.1", source: "right.portal.1").ShouldBe(expected: First);
        session.Step(elapsedMilliseconds: 0);
        Choice(session: session).ShouldBe(expected: (Person, 1, 78_000));
        Build(session: session, defenses: [new WorldDefense(id: "right.wall.2", contact: new WorldPoint(
                x: 80_000, y: 0), completed: true, living: true, isWall: true, health: 250, maximum: 250)]);
        session.Step(elapsedMilliseconds: 0);
        Choice(session: session).ShouldBe(expected: ("right.wall.2", 1, 62_000));
    }

    /// <summary>A target that died or fell earlier in the same step, or that never was there, takes no spit.</summary>
    [Fact]
    public void Spit_TargetGone_IsNotReleased()
    {
        FoundationSession session = Facing(spitter: 15_000, person: 5000);
        RunPublication root = CampOrderTests.Root(session: session);
        RunPublication gone = RunCampPolicy.Frame(root: root, bundle: new CampBundle(camp: root.Camp,
                population: CampDefeatTests.Dead(population: root.Population), inventory: root.Inventory,
                world: CampDefeatTests.WithMain(world: root.World, health: 0), combat: root.Combat));
        foreach (string target in new[] { Person, RunCampSites.MainId })
        {
            ZombieShots.Act(frame: root, body: Body(session: session), targetId: target).Combat.Arrows
                    .ShouldHaveSingleItem();
            ZombieShots.Act(frame: gone, body: Body(session: session), targetId: target).ShouldBeSameAs(
                    expected: gone);
        }
    }

    /// <summary>
    /// AC-16: a bloater dies beside a survivor, another zombie and a wall. 21 s later all of them, and what they carry,
    /// are as they are beside a shambler with the same health and the same hits.
    /// </summary>
    [Fact]
    public void Bloater_DeathBesideOthers_ChangesNothing()
    {
        string[] archetypes = ["bloater", "shambler"];
        string[] states = [.. archetypes.Select(selector: archetype =>
        {
            FoundationSession session = Field(person: 28_000);
            Build(session: session, defenses: [Wall()]);
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-05", slot: "right-hand", owner: Person);
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-19", slot: "body-armor", owner: Person);
            ZombieArchetypeTests.Zombie(session: session, archetype: archetype, x: Local(at: 29_000), health: 180)
                    .ShouldBe(expected: First);
            string other = Add(session: session, archetype: "shambler", at: 29_100);
            CampOrderTests.Seed(session: session, edit: root =>
            {
                CampSafetyTests.Survivor(root: root, id: First)["AttackAvailableAt"] = 60_000;
                CampSafetyTests.Survivor(root: root, id: other)["AttackAvailableAt"] = 60_000;
            });
            for (int hit = 1; Body(session: session).Health > 0; hit++)
            {
                hit.ShouldBeLessThan(expected: 20);
                session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: hit,
                        aim: new CombatAim(x: 29_000, y: 1000)).Status.ShouldBe(expected: CombatStatus.Accepted);
                session.Step(elapsedMilliseconds: 1500);
            }

            Combat(session: session).FatalHits.ShouldHaveSingleItem().TargetId.ShouldBe(expected: First);
            for (int step = 0; step < 21; step++)
            {
                session.Step(elapsedMilliseconds: 1000);
                Combat(session: session).Impacts.ShouldBeEmpty();
            }

            Combat(session: session).FatalHits.ShouldAllBe(elementPredicate: hit => !CampOrderTests.Same(
                    left: hit.SourceId, right: First));
            Body(session: session, id: Person).Health.ShouldBe(expected: 100);
            return string.Join(separator: '|', values: [Body(session: session, id: Person), Body(session: session,
                    id: other), CampOrderTests.Defense(session: session, id: WallId), CampOrderTests.Root(
                            session: session).ElapsedMilliseconds, .. session.Inventory.Items]);
        })];
        states[0].ShouldBe(expected: states[1]);
    }

    /// <summary>The first zombie of a run.</summary>
    internal const string First = "zombie-000001";

    /// <summary>The survivor of the host.</summary>
    internal const string Person = "survivor-01";

    /// <summary>Gives an authored run whose only survivor stands at the place under the control of the host.</summary>
    internal static FoundationSession Field(decimal person)
    {
        var session = new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor", secret: "combat",
                world: CampOrderTests.Shifted(contactX: 0),
                definitions: CampSafetyTests.Small(count: 1).Definitions, authoredCamp: true);
        Place(session: session, id: Person, at: person);
        return session;
    }

    /// <summary>Adds a zombie of the type at a place and gives its ID.</summary>
    internal static string Add(FoundationSession session, string archetype, decimal at)
    {
        return ZombieArchetypeTests.Zombie(session: session, archetype: archetype, x: Local(at: at));
    }

    /// <summary>Gets the survivor position of a world place.</summary>
    internal static decimal Local(decimal at)
    {
        return at - 8000;
    }

    internal static void Place(FoundationSession session, string id, decimal at)
    {
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: id,
                x: Local(at: at)));
    }

    internal static decimal Standing(FoundationSession session, string id = First)
    {
        return CampSafetyTests.Position(session: session, id: id) + 8000;
    }

    internal static RunSurvivor Body(FoundationSession session, string id = First)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: id);
    }

    internal static CombatState Combat(FoundationSession session)
    {
        return CampOrderTests.Root(session: session).Combat;
    }

    /// <summary>Gives the completed first wall of the right side.</summary>
    internal static WorldDefense Wall()
    {
        return new WorldDefense(id: WallId, contact: new WorldPoint(x: 25_000, y: 0), completed: true, living: true,
                isWall: true, health: 250, maximum: 250);
    }

    /// <summary>Gets the side of the wall that a zombie from the right reaches first.</summary>
    internal static decimal Face(FoundationSession session)
    {
        return NearThreats.Box(definitions: session.Definitions, defense: Wall()).Right;
    }

    /// <summary>Publishes the world with these defenses beside the main building.</summary>
    internal static void Build(FoundationSession session, WorldDefense[] defenses)
    {
        RunWorld world = CampOrderTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: [.. world.Defenses.Where(predicate: row =>
                CampOrderTests.Same(left: row.Id, right: RunCampSites.MainId)), .. defenses])).ShouldBeTrue();
    }

    /// <summary>Builds the completed tower of a site and gives the place of its right side.</summary>
    internal static decimal Raise(FoundationSession session, string id, long at)
    {
        var tower = new WorldDefense(id: id, contact: new WorldPoint(x: at, y: 0), completed: true, living: true,
                isWall: false, health: 250, maximum: 250);
        Build(session: session, defenses: [tower]);
        CampOrderTests.EditStructure(session: session, id: id, edit: row =>
        {
            row["CompletedTier"] = 1;
            row["LastCompletedTier"] = 1;
        });
        return NearThreats.Box(definitions: session.Definitions, defense: tower).Right;
    }

    /// <summary>Gets target, direction and stop of the record of the first zombie. The stop is a world place.</summary>
    internal static (string? target, int direction, decimal? stop) Choice(FoundationSession session)
    {
        ZombieRecord record = CampOrderTests.Root(session: session).Campaign.Zombies[0];
        return (record.TargetId, record.Direction, record.StopX + 8000);
    }

    /// <summary>Lets the zombies of the committed root act where they stand, without a published step.</summary>
    internal static CampBundle Acted(FoundationSession session)
    {
        RunPublication root = CampOrderTests.Root(session: session);
        return ZombieStrikes.Act(root: root, interval: new CampInterval(previous: root.ElapsedMilliseconds - 1,
                now: root.ElapsedMilliseconds, definitions: root.Definitions, campaign: root.Campaign));
    }

    /// <summary>Counts the projectiles that the zombies release where they stand.</summary>
    internal static int Shots(FoundationSession session)
    {
        return Acted(session: session).Combat.Arrows.Length;
    }

    /// <summary>Writes the target of the first zombie into the saved run, whatever it names.</summary>
    internal static void Aim(FoundationSession session, string? target)
    {
        CampOrderTests.Seed(session: session, edit: root =>
                CampaignRootTests.Row(root: root, name: "Zombies", index: 0)["TargetId"] = target);
    }

    private const string WallId = "right.wall.1";

    /// <summary>Gives a run without a camp in which all survivors stand at -8,000 and nobody acts alone.</summary>
    private static FoundationSession Range(WorldBlocker[] blockers, WorldDefense[] defenses)
    {
        return SurvivorsMeleeTests.Start(world: new RunWorld(origin: default, groundContactSubunits: 0,
                mainBuilding: default, ranges: RunWorld.DefaultRanges, defenses: defenses, blockers: blockers,
                hostiles: [], anchors: []));
    }

    /// <summary>
    /// Puts a spit into the air that flies level to the left with 8 u in a second. It starts at -2,000, so it needs
    /// 718.75 ms to the right side of a body at -8,000.
    /// </summary>
    private static void Throw(FoundationSession session, string id)
    {
        CampGuardTests.Hostile(session: session, id: id, contactX: -2000, bow: true);
        session.AttackUncontrolled(survivorId: id, sequence: 1, aim: new CombatAim(x: -10_000, y: 1600)).Status
                .ShouldBe(expected: CombatStatus.Accepted);
        Edit(session: session, name: "Arrows", edit: row =>
        {
            row["Type"] = (int)ProjectileType.Spit;
            row["Damage"] = 12;
            row["Gravity"] = 0;
            row["ExpiresAt"] = 3000;
            row["Velocity"] = Pair(x: -8, y: 0);
        });
    }

    /// <summary>Changes every saved row of a combat list.</summary>
    private static void Edit(FoundationSession session, string name, Action<JsonObject> edit)
    {
        CampOrderTests.Seed(session: session, edit: root =>
        {
            foreach (JsonNode? row in root["Combat"].ShouldNotBeNull()[name].ShouldNotBeNull().AsArray())
            {
                edit(obj: row.ShouldNotBeNull().AsObject());
            }
        });
    }

    private static JsonObject Pair(decimal x, decimal y)
    {
        return new JsonObject
        {
            ["X"] = x,
            ["Y"] = y,
        };
    }

    /// <summary>Gets the survivors of the camp without the one of the host.</summary>
    private static RunSurvivor[] Others(FoundationSession session)
    {
        return [.. session.Population.Survivors.Where(predicate: row => !row.Hostile
                && !CampOrderTests.Same(left: row.Id, right: Person))];
    }

    /// <summary>Gets everything of a body that an attack or a splash could change.</summary>
    private static (string id, decimal x, decimal health, decimal stamina, decimal? flinch) Fate(RunSurvivor row)
    {
        return (row.Id, row.PositionSubunitsExact, row.Health, row.Stamina, row.FlinchAt);
    }

    /// <summary>Gives a run with one spitter and one person in which the spitter has its first choice.</summary>
    private static FoundationSession Facing(decimal spitter, decimal person)
    {
        FoundationSession session = Field(person: person);
        Add(session: session, archetype: "spitter", at: spitter).ShouldBe(expected: First);
        session.Step(elapsedMilliseconds: 0);
        return session;
    }

    /// <summary>Gives the public world as the host has it and as a guest has it after the wire.</summary>
    private static JsonElement[] Worlds(FoundationSession session)
    {
        (FoundationSnapshot roster, JsonElement world) = session.ReadRunPublic().ShouldNotBeNull();
        FoundationProtocol.ValidateWorld(body: world).ShouldBeTrue();
        var guest = new FoundationPublicWorld();
        (FoundationSnapshot roster, JsonElement world)? received = null;
        foreach (byte[] part in FoundationPublicWorld.Encode(roster: roster, world: world))
        {
            received = guest.Offer(envelope: FoundationProtocol.Decode(bytes: part));
        }

        return [world, received.ShouldNotBeNull().world];
    }

    /// <summary>Is true when the public row says that it is a spit.</summary>
    private static bool Named(JsonElement row)
    {
        return row.TryGetProperty(propertyName: "Type", value: out JsonElement type)
                && StringComparer.Ordinal.Equals(x: type.GetString(), y: nameof(ProjectileType.Spit));
    }

    /// <summary>Follows the only arrow of a run to its hit and forges its type in the flight and at the end.</summary>
    private static void CheckArrow(FoundationSession session, bool friendly)
    {
        CampOrderTests.RoundTrip(session: session);
        Combat(session: session).Arrows.ShouldHaveSingleItem().Type.ShouldBe(expected: ProjectileType.Arrow);
        CheckForged(session: session, row: CampGuardTests.Arrow, friendly: friendly, problem: "RUN_SNAPSHOT_ARROW");
        while (Combat(session: session).Impacts.IsEmpty)
        {
            Combat(session: session).Arrows.ShouldNotBeEmpty();
            session.Step(elapsedMilliseconds: 50);
        }

        CampOrderTests.RoundTrip(session: session);
        ProjectileImpact impact = Combat(session: session).Impacts.ShouldHaveSingleItem();
        (impact.Type, impact.Kind).ShouldBe(expected: (ProjectileType.Arrow, ProjectileKind.Survivor));
        CheckForged(session: session, row: CampGuardTests.Impact, friendly: friendly,
                problem: "RUN_SNAPSHOT_ARROW_IMPACT");
    }

    private static void CheckForged(FoundationSession session, Func<JsonObject, JsonObject> row, bool friendly,
            string problem)
    {
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (int type in friendly ? new[] { 2, -1, (int)ProjectileType.Spit } : [2, -1])
        {
            CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: root => row(arg: root)["Type"] = type,
                    problem: problem);
        }
    }
}
