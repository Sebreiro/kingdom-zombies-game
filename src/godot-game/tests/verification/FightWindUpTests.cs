using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a melee blow of a zombie needs its time: it is paid when it begins, it can miss when it lands, and a
/// stagger, a fall or death takes it back.
/// </summary>
[Trait("Tier", "1")]
public sealed class FightWindUpTests
{
    /// <summary>
    /// The blow of each kind begins with the stamina, the target and the interval, and does its damage exactly after
    /// the wind-up of the kind, not one millisecond earlier.
    /// </summary>
    [Theory]
    [InlineData("shambler", 450, 8)]
    [InlineData("runner", 250, 6)]
    [InlineData("brute", 700, 22)]
    [InlineData("armored", 500, 10)]
    [InlineData("spitter", 450, 6)]
    [InlineData("archer", 450, 6)]
    [InlineData("bloater", 600, 12)]
    public void Blow_OfEachKind_LandsAfterItsWindUp(string kind, int windUp, int damage)
    {
        FoundationSession session = Facing(kind: kind);
        decimal interval = session.Definitions.Campaign.Zombies.Archetypes[kind].UnarmedInterval;
        session.Step(elapsedMilliseconds: 16);
        RunSurvivor begun = Body(session: session);
        (begun.Strikes, begun.StrikeAt, begun.StruckId, begun.Stamina).ShouldBe(expected: (1, 16, Person, 97));
        (begun.LandsAt, begun.AttackAvailableAt).ShouldBe(expected: (16 + windUp, 16 + interval));
        session.Step(elapsedMilliseconds: windUp - 1);
        Health(session: session).ShouldBe(expected: 100);
        session.Step(elapsedMilliseconds: 1);
        Health(session: session).ShouldBe(expected: 100 - damage);
        Body(session: session, id: Person).FlinchAt.ShouldBe(expected: 16 + windUp);
        (Body(session: session).LandsAt, Body(session: session).Strikes).ShouldBe(expected: (null, 1));
    }

    /// <summary>
    /// The place of the target counts when the blow lands: at exactly the reach in front it is hit, also on the very
    /// place of the zombie. One subunit farther or behind the zombie it is missed.
    /// </summary>
    [Theory]
    [InlineData(19_400, true)]
    [InlineData(19_399, false)]
    [InlineData(20_500, true)]
    [InlineData(20_501, false)]
    public void Landing_MeasuresThePlaceOfTheMoment(int place, bool hit)
    {
        FoundationSession session = Facing(kind: "shambler");
        session.Step(elapsedMilliseconds: 16);
        Move(session: session, at: place);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Health(session: session).ShouldBe(expected: hit ? 92 : 100);
        (Body(session: session, id: Person).LastHit is null).ShouldBe(expected: !hit);
        Body(session: session).LandsAt.ShouldBeNull();
    }

    /// <summary>
    /// A person who went inside, died, jumped out of reach or stands behind terrain is missed. A miss changes nobody
    /// and wears neither the weapon nor the armor. Without a change the same blow hits and wears both.
    /// </summary>
    [Theory]
    [InlineData("none")]
    [InlineData("inside")]
    [InlineData("dead")]
    [InlineData("high")]
    [InlineData("rock")]
    public void Miss_WearsNothing(string change)
    {
        FoundationSession session = Facing(kind: "shambler");
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand", owner: First);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-19", slot: "body-armor");
        session.Step(elapsedMilliseconds: 16);
        RunPublication root = CampOrderTests.Root(session: session);
        RunSurvivor before = Body(session: session, id: Person);
        RunSurvivor person = before with
        {
            InsideId = change is "inside" ? RunCampSites.MainId : null,
            Health = change is "dead" ? 0 : before.Health,
            HeightSubunits = change is "high" ? 1400 : 0,
        };
        RunWorld world = root.World;
        var rock = new WorldBlocker(id: "rock", minimum: new WorldPoint(x: 20_200, y: -1000),
                maximum: new WorldPoint(x: 20_300, y: 3000));
        root = Edited(root: root, population: root.Population.Replace(previous: before, current: person),
                world: change is not "rock" ? world : new RunWorld(origin: world.Origin, groundContactSubunits:
                        world.GroundContactSubunits, mainBuilding: world.MainBuilding, ranges: world.Settings,
                        defenses: world.Defenses, blockers: [rock], hostiles: world.Hostiles, anchors: world.Anchors,
                        survivorBarriers: world.SurvivorBarriers));
        (CombatCandidate landed, decimal damage) = RunWindUp.Land(current: root, attacker: Body(session: session));
        damage.ShouldBe(expected: 0);
        landed.Population.Survivors.Single(predicate: row => row.Id is First).LandsAt.ShouldBeNull();
        if (change is "none")
        {
            landed.Hits.ShouldHaveSingleItem().Raw.ShouldBe(expected: 18);
            landed.Inventory.Items.Count(predicate: item => !root.Inventory.Items.Contains(value: item)).ShouldBe(
                    expected: 2);
            return;
        }

        landed.Hits.ShouldBeEmpty();
        landed.Inventory.ShouldBeSameAs(expected: root.Inventory);
        landed.World.ShouldBeSameAs(expected: root.World);
        landed.Population.Survivors.Single(predicate: row => row.Id is Person).ShouldBe(expected: person);
    }

    /// <summary>
    /// While a zombie winds up it neither walks nor turns, although its choice already leads after the person who
    /// stepped behind it. After the miss it follows.
    /// </summary>
    [Fact]
    public void WindUp_StandsStillAndDoesNotTurn()
    {
        FoundationSession session = Facing(kind: "shambler");
        session.Step(elapsedMilliseconds: 16);
        Move(session: session, at: 24_000);
        CampOrderTests.Root(session: session).Campaign.Zombies.Single().Direction.ShouldBe(expected: 1);
        for (int step = 0; step < 9; step++)
        {
            session.Step(elapsedMilliseconds: 50);
            (Body(session: session).Facing, SpitAndAcidTests.Standing(session: session)).ShouldBe(
                    expected: (-1, 20_500));
        }

        Body(session: session).LandsAt.ShouldBeNull();
        session.Step(elapsedMilliseconds: 50);
        (Body(session: session).Facing, SpitAndAcidTests.Standing(session: session)).ShouldBe(expected: (1, 20_575));
    }

    /// <summary>A body with a blow in the air begins no spit, even when its interval is over.</summary>
    [Fact]
    public void WindUp_AllowsNoSpit()
    {
        FoundationSession session = Facing(kind: "spitter");
        session.Step(elapsedMilliseconds: 16);
        RunPublication root = CampOrderTests.Root(session: session);
        RunSurvivor ready = Body(session: session) with { AttackAvailableAt = root.ElapsedMilliseconds };
        var aim = new CombatAim(x: 20_000, y: 1000);
        RunPublication winding = Edited(root: root, population: root.Population.Replace(previous: Body(
                session: session), current: ready), world: root.World);
        RunCombat.PrepareSpit(current: winding, attacker: ready, aim: aim).status.ShouldBe(
                expected: CombatStatus.Cooldown);
        RunSurvivor free = ready with { LandsAt = null };
        RunCombat.PrepareSpit(current: Edited(root: root, population: root.Population.Replace(previous: Body(
                session: session), current: free), world: root.World), attacker: free, aim: aim).status.ShouldBe(
                        expected: CombatStatus.Accepted);
    }

    /// <summary>
    /// A bat makes a shambler stagger and throws a runner down. Both lose the blow in the air and keep what it cost.
    /// Fists only hurt a shambler, and its blow lands.
    /// </summary>
    [Theory]
    [InlineData("shambler", "IT-06", true)]
    [InlineData("runner", "IT-06", true)]
    [InlineData("shambler", null, false)]
    public void Impact_CancelsTheBlow(string kind, string? weapon, bool cancelled)
    {
        FoundationSession session = Facing(kind: kind);
        if (weapon is not null)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: weapon, slot: "right-hand");
        }

        session.Step(elapsedMilliseconds: 16);
        RunSurvivor begun = Body(session: session);
        Hit(session: session);
        RunSurvivor hit = Body(session: session);
        hit.Health.ShouldBeInRange(from: 1, to: begun.Health - 1);
        (hit.Stamina, hit.AttackAvailableAt, hit.StruckId).ShouldBe(expected: (97, begun.AttackAvailableAt, Person));
        hit.LandsAt.ShouldBe(expected: cancelled ? null : begun.LandsAt);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Health(session: session).ShouldBe(expected: cancelled ? 100 : 92);
        Body(session: session).Strikes.ShouldBe(expected: 1);
    }

    /// <summary>The blow of a zombie that dies never lands.</summary>
    [Fact]
    public void Death_CancelsTheBlow()
    {
        FoundationSession session = Facing(kind: "shambler");
        FightDriver.Change(session: session, id: First, edit: row => row with { Health = 1 });
        session.Step(elapsedMilliseconds: 16);
        Body(session: session).LandsAt.ShouldNotBeNull();
        Hit(session: session);
        (Body(session: session).Health, Body(session: session).LandsAt).ShouldBe(expected: (0, null));
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Health(session: session).ShouldBe(expected: 100);
    }

    /// <summary>
    /// The interval counts from the beginning of the wind-up. The knife of a brute is ready after 0.5 s, before its
    /// blow lands after 0.7 s, so the next blow begins in the step of the landing. A cancelled blow gives way as soon
    /// as the interval is over.
    /// </summary>
    [Theory]
    [InlineData("shambler", null, 0, "50 1250 2450")]
    [InlineData("brute", "IT-03", 0, "50 750 1450 2150 2850")]
    [InlineData("brute", "IT-03", 300, "50 550 1250 1950 2650")]
    [InlineData("shambler", null, 300, "50 1250 2450")]
    public void Interval_CountsFromTheBeginning(string kind, string? weapon, int stagger, string begins)
    {
        FoundationSession session = Facing(kind: kind);
        if (weapon is not null)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: weapon, slot: "right-hand", owner: First);
        }

        var times = new List<decimal?>();
        for (int step = 1; step <= 57; step++)
        {
            session.Step(elapsedMilliseconds: 50);
            RunSurvivor zombie = Body(session: session);
            if (times.Count == 0 || times[^1] != zombie.StrikeAt)
            {
                times.Add(item: zombie.StrikeAt);
            }

            if (stagger > 0 && step == 3)
            {
                FightDriver.Stagger(session: session, id: First, milliseconds: stagger);
            }
        }

        string.Join(separator: ' ', values: times).ShouldBe(expected: begins);
        int landed = times.Count - 1 - (stagger > 0 ? 1 : 0);
        Health(session: session).ShouldBe(expected: 100 - (landed * (weapon is null ? 8 : 13.5m)));
    }

    /// <summary>
    /// Three brutes at a person and six at a wall hold every place while they wind up, also after the short interval of
    /// their knives. The one more waits and pays nothing.
    /// </summary>
    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 6)]
    public void Places_AreHeldWhileTheBlowIsInTheAir(bool wall, int limit)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: wall ? -30_000 : 20_000);
        if (wall)
        {
            SpitAndAcidTests.Build(session: session, defenses: [SpitAndAcidTests.Wall()]);
        }

        decimal place = wall ? SpitAndAcidTests.Face(session: session) + 500 : 20_500;
        string[] zombies = [.. Enumerable.Range(start: 0, count: limit + 1).Select(selector: _ =>
                SpitAndAcidTests.Add(session: session, archetype: "brute", at: place))];
        foreach (string id in zombies)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-03", slot: "right-hand", owner: id);
        }

        for (int step = 1; step <= 14; step++)
        {
            session.Step(elapsedMilliseconds: 50);
            zombies.Count(predicate: id => Body(session: session, id: id).LandsAt.HasValue).ShouldBe(expected: limit);
            RunSurvivor waiting = Body(session: session, id: zombies[^1]);
            (waiting.Strikes, waiting.Stamina).ShouldBe(expected: (0, 100));
        }
    }

    /// <summary>
    /// A wall takes the raw damage and the weapon its wear when the blow lands. A wall that fell in the meantime is
    /// missed, and nothing wears.
    /// </summary>
    [Fact]
    public void Wall_IsHitWhenTheBlowLands()
    {
        FoundationSession session = SpitAndAcidTests.Field(person: -30_000);
        SpitAndAcidTests.Build(session: session, defenses: [SpitAndAcidTests.Wall()]);
        _ = SpitAndAcidTests.Add(session: session, archetype: "shambler",
                at: SpitAndAcidTests.Face(session: session) + 1000);
        InventoryItem club = SurvivorsMeleeTests.Equip(session: session, id: "IT-04", slot: "right-hand",
                owner: First);
        session.Step(elapsedMilliseconds: 16);
        RunPublication root = CampOrderTests.Root(session: session);
        (CombatCandidate missed, decimal nothing) = RunWindUp.Land(current: Edited(root: root,
                population: root.Population, world: root.World.WithDefenses(defenses: [SpitAndAcidTests.Wall() with
                {
                    Living = false,
                    Health = 0,
                }])), attacker: Body(session: session));
        nothing.ShouldBe(expected: 0);
        missed.Inventory.ShouldBeSameAs(expected: root.Inventory);
        session.Step(elapsedMilliseconds: FightDriver.WindUp - 1);
        WallHealth(session: session).ShouldBe(expected: 250);
        session.Inventory.Find(itemId: club.Id)?.Condition.ShouldBe(expected: club.Condition);
        session.Step(elapsedMilliseconds: 1);
        WallHealth(session: session).ShouldBe(expected: 232);
        session.Inventory.Find(itemId: club.Id)?.Condition.ShouldBe(expected: club.Condition - 1);
    }

    /// <summary>
    /// Against a target that stands, five intervals give the damage of five blows for every kind, as before the
    /// wind-up: it moves the damage and takes none away.
    /// </summary>
    [Theory]
    [InlineData("shambler", 1200, 8)]
    [InlineData("runner", 650, 6)]
    [InlineData("brute", 1600, 22)]
    [InlineData("armored", 1200, 10)]
    [InlineData("spitter", 1400, 6)]
    [InlineData("archer", 1100, 6)]
    [InlineData("bloater", 1500, 12)]
    public void Damage_OverTime_IsThatOfTheTable(string kind, int interval, int damage)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: -30_000);
        SpitAndAcidTests.Build(session: session, defenses: [SpitAndAcidTests.Wall()]);
        _ = SpitAndAcidTests.Add(session: session, archetype: kind, at: SpitAndAcidTests.Face(session: session) + 1000);
        session.Step(elapsedMilliseconds: 50);
        for (int elapsed = 0; elapsed < 5 * interval; elapsed += 50)
        {
            session.Step(elapsedMilliseconds: 50);
        }

        WallHealth(session: session).ShouldBe(expected: 250 - (5 * damage));
    }

    /// <summary>
    /// A blow in the air is not in the file of a run. A loaded run has none, and its zombie keeps the interval and its
    /// place at the target, so it begins the next blow at the same time as without the load.
    /// </summary>
    [Fact]
    public void Save_BlowInTheAir_IsNotInTheFile()
    {
        FoundationSession session = Facing(kind: "shambler");
        session.Step(elapsedMilliseconds: 16);
        Body(session: session).LandsAt.ShouldBe(expected: 466);
        byte[] saved = session.CaptureRunSnapshot();
        FightDriver.Change(session: session, id: First, edit: row => row with { LandsAt = null });
        FightImpactTests.WithoutRevision(saved: session.CaptureRunSnapshot()).ShouldBe(
                expected: FightImpactTests.WithoutRevision(saved: saved));
        FoundationSession loaded = SpitAndAcidTests.Field(person: 20_000);
        loaded.TryRestoreRunSnapshot(data: saved, error: out string? error).ShouldBeTrue(customMessage: error);
        loaded.CaptureRunSnapshot().ShouldBe(expected: saved);
        (Body(session: loaded).LandsAt, Body(session: loaded).StruckId).ShouldBe(expected: (null, Person));
        loaded.Step(elapsedMilliseconds: 1199);
        (Health(session: loaded), Body(session: loaded).Strikes).ShouldBe(expected: (100, 1));
        loaded.Step(elapsedMilliseconds: 1);
        (Body(session: loaded).StrikeAt, Body(session: loaded).LandsAt).ShouldBe(expected: (1216, 1666));
    }

    /// <summary>
    /// A command, a step of no time and a second publication neither land a blow nor take it back.
    /// </summary>
    [Fact]
    public void Publication_WithoutTime_KeepsTheBlow()
    {
        FoundationSession session = Facing(kind: "shambler");
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: 0);
        session.TryReplaceRunWorld(candidate: CampOrderTests.Root(session: session).World).ShouldBeTrue();
        _ = session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: 1,
                input: new LocomotionInput());
        (Health(session: session), Body(session: session).LandsAt).ShouldBe(expected: (100, 466));
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Health(session: session).ShouldBe(expected: 92);
    }

    /// <summary>
    /// Two blows land in one step. The first one, of a brute, throws the person out of the reach of the second one,
    /// which misses.
    /// </summary>
    [Fact]
    public void Landings_OfOneStep_FollowEachOther()
    {
        FoundationSession session = Facing(kind: "brute");
        string second = SpitAndAcidTests.Add(session: session, archetype: "shambler", at: 20_600);
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: 700);
        Health(session: session).ShouldBe(expected: 78);
        (Body(session: session, id: second).Strikes, Body(session: session, id: second).LandsAt).ShouldBe(
                expected: (1, null));
    }

    private const string Person = SpitAndAcidTests.Person;
    private const string First = SpitAndAcidTests.First;

    /// <summary>Gives a run with a person at 20,000 and one zombie in contact at 20,500.</summary>
    private static FoundationSession Facing(string kind)
    {
        FoundationSession session = SpitAndAcidTests.Field(person: 20_000);
        SpitAndAcidTests.Add(session: session, archetype: kind, at: 20_500).ShouldBe(expected: First);
        return session;
    }

    private static RunSurvivor Body(FoundationSession session, string id = First)
    {
        return SurvivorsMeleeTests.Survivor(session: session, id: id);
    }

    private static decimal Health(FoundationSession session)
    {
        return Body(session: session, id: Person).Health;
    }

    private static decimal WallHealth(FoundationSession session)
    {
        return CampOrderTests.Defense(session: session, id: SpitAndAcidTests.Wall().Id).ShouldNotBeNull().Health;
    }

    /// <summary>Puts the person at a place of the world at once, without a load of the run.</summary>
    private static void Move(FoundationSession session, decimal at)
    {
        FightDriver.Change(session: session, id: Person, edit: row => row with
        {
            PositionSubunitsExact = SpitAndAcidTests.Local(at: at),
        });
    }

    /// <summary>Lets the player strike the zombie on its right side.</summary>
    private static void Hit(FoundationSession session)
    {
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: 21_000, y: 0))
                .Hits.ShouldHaveSingleItem().TargetId.ShouldBe(expected: First);
    }

    private static RunPublication Edited(RunPublication root, RunPopulation population, RunWorld world)
    {
        return new RunPublication(snapshot: root.Snapshot, world: world,
                elapsedMilliseconds: root.ElapsedMilliseconds, definitions: root.Definitions, population: population,
                inventory: root.Inventory, combat: root.Combat, loot: root.Loot, succession: root.Succession,
                camp: root.Camp, campaign: root.Campaign);
    }
}
