using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves where zombies go: to the main building, to near people and exposed towers, and never through a completed
/// wall. It also proves whom they strike there, how often and how many at once. All places are world places. The origin
/// of the world is at 8,000, so a wrong coordinate shows.
/// </summary>
[Trait("Tier", "1")]
public sealed class ZombieTargetTests
{
    /// <summary>
    /// Without people, towers and walls near its way a zombie walks through the portal to the main building and stops
    /// at the reach of its hands, from both sides. One long step, many short ones and a restore on the way give the
    /// same exact place.
    /// </summary>
    [Theory]
    [InlineData(1, null, 1350)]
    [InlineData(-1, null, -1350)]
    [InlineData(1, "IT-05", 1750)]
    [InlineData(-1, "IT-05", -1750)]
    public void Phase08_E025_NoTargetWalksToTheMainBuilding(int side, string? weapon, int stop)
    {
        FoundationSession whole = Marching(side: side, weapon: weapon);
        whole.Step(elapsedMilliseconds: 90_000);
        FoundationSession sliced = Marching(side: side, weapon: weapon);
        FoundationSession restored = Marching(side: side, weapon: weapon);
        for (int second = 0; second < 90; second++)
        {
            if (second == 40)
            {
                Standing(session: restored).ShouldNotBe(expected: stop);
                restored = Loaded(data: restored.CaptureRunSnapshot());
            }

            sliced.Step(elapsedMilliseconds: 1000);
            restored.Step(elapsedMilliseconds: 1000);
        }

        foreach (FoundationSession session in new[] { whole, sliced, restored })
        {
            Standing(session: session).ShouldBe(expected: stop);
            ContactX(session: session).ShouldBe(expected: stop);
            SurvivorsMeleeTests.Survivor(session: session, id: First).Facing.ShouldBe(expected: -side);
            Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, 0, null));
            session.Step(elapsedMilliseconds: 5000);
            Standing(session: session).ShouldBe(expected: stop);
        }
    }

    /// <summary>
    /// Hands that cannot strike never keep a zombie away: with a bow without arrows or only broken weapons it comes as
    /// close as its fists need.
    /// </summary>
    [Theory]
    [InlineData("IT-07", null, null)]
    [InlineData("IT-07", 0, null)]
    [InlineData("IT-05", 0, 0)]
    public void Hands_WithoutAStrike_WalkToTheReachOfFists(string right, int? condition, int? left)
    {
        FoundationSession session = Marching(side: 1);
        _ = SurvivorsMeleeTests.Equip(session: session, id: right, slot: "right-hand", owner: First,
                condition: condition);
        if (left is { } worn)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: right, slot: "left-hand", owner: First,
                    condition: worn);
        }

        session.Step(elapsedMilliseconds: 90_000);
        Standing(session: session).ShouldBe(expected: 1350);
    }

    /// <summary>
    /// A zombie that is nearer than its reach stands still and does not step back, and one inside the box of the main
    /// building stands too.
    /// </summary>
    [Theory]
    [InlineData(1349)]
    [InlineData(-600)]
    [InlineData(100)]
    public void Reach_ZombieIsNearer_StandsStill(int at)
    {
        FoundationSession session = Field();
        Zombie(session: session, at: at);
        session.Step(elapsedMilliseconds: 0);
        Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, 0, null));
        session.Step(elapsedMilliseconds: 10_000);
        Standing(session: session).ShouldBe(expected: at);
    }

    /// <summary>A stand-in and a zombie body without a campaign record have no goal of their own.</summary>
    [Fact]
    public void StandIn_AndRowWithoutRecord_NeverMove()
    {
        FoundationSession session = Field();
        CampSafetyTests.Threat(session: session, id: "stand-in", x: Local(at: 60_000));
        CampSafetyTests.Threat(session: session, id: "zombie-000005", x: Local(at: 61_000));
        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: "zombie-000005")["Role"] = "shambler");
        Zombie(session: session, at: 62_000);
        session.Step(elapsedMilliseconds: 0);
        for (int step = 0; step < 100; step++)
        {
            session.Step(elapsedMilliseconds: 100);
        }

        Standing(session: session, id: "stand-in").ShouldBe(expected: 60_000);
        Standing(session: session, id: "zombie-000005").ShouldBe(expected: 61_000);
        Standing(session: session).ShouldBe(expected: 47_000);
    }

    /// <summary>A dead zombie keeps its record without a target. A retreating one goes only for its portal.</summary>
    [Fact]
    public void Choice_DeadOrRetreating_HasNoTarget()
    {
        FoundationSession session = Marching(side: 1);
        string second = ZombieArchetypeTests.Zombie(session: session, archetype: "runner", x: Local(at: 80_000));
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampaignRootTests.Row(root: root, name: "Zombies", index: 1)["Mode"] = (int)ZombieMode.Retreat;
            CampaignRootTests.Row(root: root, name: "Zombies", index: 1)["DestinationId"] = "right.portal.1";
        });
        RunPublication root = CampSafetyTests.Root(session: session);
        RunSurvivor body = SurvivorsMeleeTests.Survivor(session: session, id: First);
        CampaignFrame frame = Chosen(root: root, population: root.Population.Replace(previous: body,
                current: body with { Health = 0 }));
        ZombieRecord dead = frame.Campaign.Zombies[0];
        (dead.TargetId, dead.Direction, dead.StopX).ShouldBe(expected: (null, 0, null));
        frame.Campaign.Zombies[1].ShouldBe(expected: root.Campaign.Zombies[1] with
        {
            Direction = 1,
            StopX = Local(at: 100_000),
        });
        frame.Campaign.Zombies[1].Id.ShouldBe(expected: second);
    }

    /// <summary>
    /// The nearest completed living wall in the way becomes the target, in every order of the rows, and the zombie
    /// stops at its reach before it, after one long step as after many short ones.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Wall_CompletedAndLiving_StopsTheZombie(int side)
    {
        string wall = Wall(side: side);
        FoundationSession whole = Marching(side: side);
        Build(session: whole, defenses: [Built(side: side)]);
        Choice(session: whole).ShouldBe(expected: (wall, -side, 28_100 * side));
        whole.Step(elapsedMilliseconds: 200_000);
        FoundationSession sliced = Marching(side: side);
        Build(session: sliced, defenses: [Built(side: side)]);
        for (int second = 0; second < 60; second++)
        {
            sliced.Step(elapsedMilliseconds: 1000);
        }

        foreach (FoundationSession session in new[] { whole, sliced })
        {
            Standing(session: session).ShouldBe(expected: 28_100 * side);
            Choice(session: session).ShouldBe(expected: (wall, 0, null));
        }

        WorldDefense outer = Defense(id: Wall(side: side, ordinal: 2), at: 75_000 * side, wall: true);
        foreach (WorldDefense[] rows in new WorldDefense[][] { [Built(side: side), outer], [outer, Built(side: side)] })
        {
            FoundationSession session = Marching(side: side);
            Build(session: session, defenses: rows);
            Choice(session: session).ShouldBe(expected: (outer.Id, -side, 78_100 * side));
        }
    }

    /// <summary>
    /// The face of a wall limits every step of a zombie, whatever its stop is, and the traced motion ends at the same
    /// place. On the face only the way back is open, and a body inside the wall leaves it on both sides.
    /// </summary>
    [Theory]
    [InlineData(40_000, -1, 27_000)]
    [InlineData(10_000, 1, 23_000)]
    [InlineData(27_000, -1, 27_000)]
    [InlineData(27_000, 1, 60_000)]
    [InlineData(23_000, 1, 23_000)]
    [InlineData(23_000, -1, -10_000)]
    [InlineData(25_500, -1, -10_000)]
    [InlineData(25_500, 1, 60_000)]
    public void Wall_FaceItself_IsTheLimit(int from, int direction, int end)
    {
        FoundationSession session = Field();
        Build(session: session, defenses: [Built(side: 1)]);
        Walk(session: session, from: from, direction: direction, hostile: true).ShouldBe(expected: end);
    }

    /// <summary>A person walks through a wall of its camp in both directions.</summary>
    [Theory]
    [InlineData(40_000, -1, -10_000)]
    [InlineData(10_000, 1, 60_000)]
    public void Survivor_PassesItsOwnWall(int from, int direction, int end)
    {
        FoundationSession session = Field();
        Build(session: session, defenses: [Built(side: 1)]);
        Walk(session: session, from: from, direction: direction, hostile: false).ShouldBe(expected: end);
    }

    /// <summary>
    /// Only a completed living wall is an obstacle. A zombie that stands inside a wall when it is completed walks on.
    /// </summary>
    [Fact]
    public void Wall_DestroyedOrFrame_LetsThrough()
    {
        string wall = Wall(side: 1);
        WorldDefense[][] open =
        [
            [], [Built(side: 1) with { Living = false, Health = 0 }],
            [new WorldDefense(id: wall, contact: new WorldPoint(x: 25_000, y: 0), completed: false, living: true,
                    isWall: true)],
            [Defense(id: "right.tower.1", at: 21_000, wall: false) with { Living = false, Health = 0 }],
        ];
        foreach (WorldDefense[] rows in open)
        {
            FoundationSession session = Marching(side: 1);
            Build(session: session, defenses: rows);
            Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, -1, 1350));
            session.Step(elapsedMilliseconds: 90_000);
            Standing(session: session).ShouldBe(expected: 1350);
        }

        FoundationSession inside = Field();
        Zombie(session: inside, at: 25_500);
        Build(session: inside, defenses: [Built(side: 1)]);
        Choice(session: inside).ShouldBe(expected: (RunCampSites.MainId, -1, 1350));
        inside.Step(elapsedMilliseconds: 20_000);
        Standing(session: inside).ShouldBe(expected: 1350);
    }

    /// <summary>
    /// The map table says whether a wall holds zombies at all. An unknown site holds nobody, and a tower never does.
    /// </summary>
    [Fact]
    public void Wall_OtherTableOrSite_BlocksNobody()
    {
        RunPublication root = CampSafetyTests.Root(session: Field());
        RunWorld world = root.World.WithDefenses(defenses: [Built(side: 1)]);
        ZombieMovement.WallAhead(definitions: root.Definitions, world: world, contactX: 40_000, direction: -1)
                .ShouldBe(expected: (Wall(side: 1), 27_000));
        ZombieMovement.WallAhead(definitions: Blocking(before: "\"zombie\"", after: "null"), world: world,
                contactX: 40_000, direction: -1).ShouldBeNull();
        ZombieMovement.WallAhead(definitions: Blocking(before: "null", after: "\"zombie\""), world: root.World
                .WithDefenses(defenses: [Defense(id: "right.tower.1", at: 21_000, wall: false)]), contactX: 40_000,
                direction: -1).ShouldBeNull();
        ZombieMovement.WallAhead(definitions: root.Definitions, world: root.World.WithDefenses(defenses:
                [Defense(id: "right.wall.9", at: 25_000, wall: true)]), contactX: 40_000, direction: -1).ShouldBeNull();
    }

    /// <summary>
    /// When an arrow breaks the wall, the zombie has its next target at the end of that step and walks in the step
    /// after it.
    /// </summary>
    [Fact]
    public void Wall_Falls_OpensNextStep()
    {
        FoundationSession session = Field();
        Zombie(session: session, at: 28_100);
        Build(session: session, defenses: [Built(side: 1) with { Health = 1 }]);
        CampOrderTests.Shoot(session: session, from: 33_000, at: 25_000);
        Choice(session: session).ShouldBe(expected: (Wall(side: 1), 0, null));
        session.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Defense(session: session, id: Wall(side: 1)).ShouldNotBeNull().Living.ShouldBeFalse();
        Standing(session: session).ShouldBe(expected: 28_100);
        Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, -1, 1350));
        session.Step(elapsedMilliseconds: 1000);
        Standing(session: session).ShouldBe(expected: 26_600);
    }

    /// <summary>The slowest type with more than a severe load still moves, and it ends exactly at the face.</summary>
    [Fact]
    public void Wall_SlowestZombieWithSevereLoad_ComesToTheFace()
    {
        FoundationSession session = Field();
        Build(session: session, defenses: [Built(side: 1)]);
        RunInventory loaded = session.Inventory.WithItems(items: session.Inventory.Items.Add(item: new InventoryItem(
                id: session.Inventory.NextItemId, definitionId: "IT-20", quantity: 6, condition: 200,
                location: new Equipment(survivorId: "walker", slot: "body-armor"), storageGrid: null)));
        Walk(session: session, from: 28_000, direction: -1, hostile: true, milliseconds: 1000, role: "bloater",
                inventory: loaded).ShouldBe(expected: 27_450);
        Walk(session: session, from: 28_000, direction: -1, hostile: true, role: "bloater", inventory: loaded)
                .ShouldBe(expected: 27_000);
    }

    /// <summary>
    /// A person and a tower face at exactly 12,000 subunits are a target and at 12,001 they are not. The height of a
    /// person counts. Nobody goes for the dead, a frame or another hostile.
    /// </summary>
    [Fact]
    public void Threat_TwelveUnits_IsInclusive()
    {
        foreach ((decimal at, bool seen) in new[]
        {
            (72_000m, true), (72_000.001m, false), (72_001, false), (48_000, true), (47_999, false),
        })
        {
            FoundationSession session = Field(person: at);
            Zombie(session: session, at: 60_000);
            CampSafetyTests.Threat(session: session, id: "stand-in", x: Local(at: 61_000));
            session.Step(elapsedMilliseconds: 0);
            Choice(session: session).ShouldBe(expected: !seen ? (RunCampSites.MainId, -1, 1350)
                    : at > 60_000 ? (Person, 1, at - 1100) : (Person, -1, at + 1100));
            RunPublication root = CampSafetyTests.Root(session: session);
            Chosen(root: root, population: Edited(root: root, id: Person, edit: row => row with { Health = 0 }))
                    .Campaign.Zombies[0].TargetId.ShouldBe(expected: RunCampSites.MainId);
        }

        RunPublication near = CampSafetyTests.Root(session: Seen(zombie: 60_000, person: 72_000));
        Chosen(root: near, population: Edited(root: near, id: Person, edit: row => row with { HeightSubunits = 1 }))
                .Campaign.Zombies[0].TargetId.ShouldBe(expected: RunCampSites.MainId);

        WorldDefense tower = Defense(id: Tower, at: 21_000, wall: false);
        foreach ((decimal at, WorldDefense row, bool seen) in new[]
        {
            (34_000m, tower, true), (34_001, tower, false),
            (34_000, tower with { Living = false, Health = 0 }, false),
            (34_000, new WorldDefense(id: Tower, contact: tower.Contact, completed: false, living: true,
                    isWall: false), false),
        })
        {
            FoundationSession session = Field();
            Zombie(session: session, at: at);
            Build(session: session, defenses: [row]);
            Choice(session: session).ShouldBe(expected: seen ? (Tower, -1, 23_100) : (RunCampSites.MainId, -1, 1350));
        }
    }

    /// <summary>
    /// A person behind a zombie turns it around, and the zombie goes back to its way when the person is out of the
    /// range and the blow that it had begun is over. A person inside its reach does not make it move.
    /// </summary>
    [Fact]
    public void Threat_BehindTheZombie_TurnsItBack()
    {
        FoundationSession session = Seen(zombie: 60_000, person: 65_000);
        Choice(session: session).ShouldBe(expected: (Person, 1, 63_900));
        session.Step(elapsedMilliseconds: 10_000);
        Standing(session: session).ShouldBe(expected: 63_900);
        SurvivorsMeleeTests.Survivor(session: session, id: First).Facing.ShouldBe(expected: 1);
        Choice(session: session).ShouldBe(expected: (Person, 0, null));

        Place(session: session, id: Person, at: 63_500);
        session.Step(elapsedMilliseconds: 1000);
        session.Step(elapsedMilliseconds: 1000);
        Standing(session: session).ShouldBe(expected: 63_900);
        Choice(session: session).ShouldBe(expected: (Person, 0, null));

        Place(session: session, id: Person, at: 80_000);
        session.Step(elapsedMilliseconds: 0);
        Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, -1, 1350));
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Standing(session: session).ShouldBe(expected: 63_900);
        session.Step(elapsedMilliseconds: 1000);
        Standing(session: session).ShouldBe(expected: 62_400);
        SurvivorsMeleeTests.Survivor(session: session, id: First).Facing.ShouldBe(expected: -1);
    }

    /// <summary>
    /// A tower behind its wall is safe: the wall is the target, and a person in the open wins although the tower is
    /// nearer. After the wall the tower is the target, and after the tower the main building.
    /// </summary>
    [Fact]
    public void Tower_BehindAWall_IsNotExposed()
    {
        WorldDefense tower = Defense(id: Tower, at: 21_000, wall: false);
        FoundationSession session = Field();
        Zombie(session: session, at: 28_100);
        Build(session: session, defenses: [tower, Built(side: 1)]);
        Choice(session: session).ShouldBe(expected: (Wall(side: 1), 0, null));
        Place(session: session, id: Person, at: 36_000);
        session.Step(elapsedMilliseconds: 0);
        Choice(session: session).ShouldBe(expected: (Person, 1, 34_900));
        Place(session: session, id: Person, at: -30_000);
        Build(session: session, defenses: [tower, Built(side: 1) with { Living = false, Health = 0 }]);
        Choice(session: session).ShouldBe(expected: (Tower, -1, 23_100));
        session.Step(elapsedMilliseconds: 10_000);
        Standing(session: session).ShouldBe(expected: 23_100);
        Build(session: session, defenses: [tower with { Living = false, Health = 0 }]);
        Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, -1, 1350));
    }

    /// <summary>
    /// A completed wall between a zombie and the person it goes for is the target. A person in front of the wall or
    /// exactly on its face is a target itself.
    /// </summary>
    [Theory]
    [InlineData(17_000, 28_500, "right.wall.1", 28_100)]
    [InlineData(26_999, 35_000, "right.wall.1", 28_100)]
    [InlineData(27_000, 35_000, Person, 28_100)]
    [InlineData(30_000, 35_000, Person, 31_100)]
    public void Threat_SurvivorBehindAWall_MakesTheWallTheTarget(int person, int zombie, string target, int stop)
    {
        FoundationSession session = Seen(zombie: zombie, person: person);
        Build(session: session, defenses: [Built(side: 1)]);
        Choice(session: session).ShouldBe(expected: (target, -1, stop));
    }

    /// <summary>
    /// The nearest candidate wins, then a person before a tower, then the lower ID. The order of the people, of the
    /// defenses and of the contacts in the world changes nothing.
    /// </summary>
    [Fact]
    public void Choice_ShuffledRows_StaysTheSame()
    {
        FoundationSession session = Field(person: 46_000);
        decimal[] places = [34_000, 40_000, 58_000, -34_000];
        foreach (decimal at in places)
        {
            _ = ZombieArchetypeTests.Zombie(session: session, archetype: "runner", x: Local(at: at));
        }

        RunPublication root = CampSafetyTests.Root(session: session);
        RunSurvivor person = SurvivorsMeleeTests.Survivor(session: session, id: Person);
        RunPopulation population = root.Population;
        foreach ((string id, decimal at) in new[] { ("survivor-09", 70_000m), ("survivor-08", 34_500) })
        {
            population = population.Add(survivor: person with { Id = id, PositionSubunitsExact = Local(at: at) });
        }

        RunWorld world = root.World.WithDefenses(defenses:
        [
            .. root.World.Defenses, Defense(id: "left.tower.2", at: -47_000, wall: false),
            Defense(id: "left.tower.1", at: -21_000, wall: false), Defense(id: Tower, at: 40_000, wall: false),
        ]);
        string?[] expected = ["survivor-08", Tower, "survivor-01", "left.tower.1"];
        for (int order = 0; order < 3; order++)
        {
            int turn = order;
            CampaignFrame frame = Chosen(root: root, population: new RunPopulation(
                    survivors: Shuffled(rows: population.Survivors, turn: turn), leases: population.Leases,
                    issuedBindings: population.IssuedBindings,
                    lastControlGeneration: population.LastControlGeneration),
                    world: world.WithDefenses(defenses: Shuffled(rows: world.Defenses, turn: turn))
                            .WithHostiles(hostiles: Shuffled(rows: world.Hostiles, turn: turn)));
            frame.Campaign.Zombies.Select(selector: row => row.TargetId).ShouldBe(expected: expected);
        }

        RunWorld tied = root.World.WithDefenses(defenses:
                [.. root.World.Defenses, Defense(id: Tower, at: 21_000, wall: false)]);
        Chosen(root: root, world: tied).Campaign.Zombies[0].TargetId.ShouldBe(expected: Person);
        RunSurvivor twin = person with { Id = "survivor-00", PositionSubunitsExact = Local(at: 22_000) };
        Chosen(root: root, population: root.Population.Add(survivor: twin)).Campaign.Zombies[0].TargetId
                .ShouldBe(expected: twin.Id);
        Chosen(root: root, population: root.Population.Add(survivor: twin with { Id = "survivor-05" })).Campaign
                .Zombies[0].TargetId.ShouldBe(expected: Person);
    }

    /// <summary>
    /// With 300 zombies among 100 people every choice equals a plain search over all people, and a second choice with
    /// nobody moved gives the same frame.
    /// </summary>
    [Fact]
    public void Choice_ThreeHundredZombies_StaysCheap()
    {
        CampaignFrame frame = Crowd();
        ImmutableArray<RunSurvivor> rows = frame.Candidate.Population.Survivors;
        CampaignFrame chosen = ZombieTargets.Choose(frame: frame);
        chosen.Campaign.Zombies.Length.ShouldBe(expected: 300);
        foreach (ZombieRecord record in chosen.Campaign.Zombies)
        {
            decimal x = rows.Single(predicate: row => CampSafetyTests.Same(left: row.Id, right: record.Id))
                    .PositionSubunitsExact;
            RunSurvivor? nearest = rows.Where(predicate: row => !row.Hostile
                    && Math.Abs(value: row.PositionSubunitsExact - x) <= 12_000)
                    .OrderBy(keySelector: row => Math.Abs(value: row.PositionSubunitsExact - x))
                    .ThenBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal).FirstOrDefault();
            record.TargetId.ShouldBe(expected: nearest?.Id ?? RunCampSites.MainId);
        }

        chosen.Campaign.Zombies.Select(selector: row => row.TargetId).Distinct(comparer: StringComparer.Ordinal)
                .Count().ShouldBeGreaterThan(expected: 50);
        ZombieTargets.Choose(frame: chosen).ShouldBeSameAs(expected: chosen);
    }

    /// <summary>
    /// A shambler breaks the wall in its way, walks on and kills the survivor behind it. Each strike does its damage
    /// when its wind-up is over, costs 3 stamina and shows as a blow without an aim. The revision in which the wall
    /// died restores.
    /// </summary>
    [Fact]
    public void Strike_Tracer_WallThenSurvivor()
    {
        FoundationSession session = Field(person: 20_000);
        Zombie(session: session, at: 28_100);
        Build(session: session, defenses: [Built(side: 1) with { Health = 20 }]);
        CampOrderTests.EditStructure(session: session, id: Wall(side: 1), edit: row =>
        {
            row["CompletedTier"] = 1;
            row["LastCompletedTier"] = 1;
        });
        SurvivorsMeleeTests.Survivor(session: session, id: First).Strikes.ShouldBe(expected: 0);
        (long step, decimal health, int strikes)[] times =
        [
            (16, 20, 1), (449, 20, 1), (1, 12, 1), (749, 12, 1), (1, 12, 2), (450, 4, 2), (749, 4, 2), (1, 4, 3),
            (450, 0, 3),
        ];
        int struck = 0;
        foreach ((long step, decimal health, int strikes) in times)
        {
            session.Step(elapsedMilliseconds: step);
            Health(session: session, id: Wall(side: 1)).ShouldBe(expected: health);
            RunSurvivor zombie = SurvivorsMeleeTests.Survivor(session: session, id: First);
            (zombie.Strikes, zombie.StrikeAim).ShouldBe(expected: (strikes, null));
            if (strikes > struck)
            {
                struck = strikes;
                zombie.Stamina.ShouldBe(expected: 97);
                zombie.StrikeAt.ShouldBe(expected: CampSafetyTests.Root(session: session).ElapsedMilliseconds);
            }
        }

        CampOrderTests.Defense(session: session, id: Wall(side: 1)).ShouldNotBeNull().Living.ShouldBeFalse();
        CampOrderTests.RoundTrip(session: session);
        Choice(session: session).ShouldBe(expected: (Person, -1, 21_100));

        Wound(session: session, id: Person, health: 10);
        long[] owned = [.. session.Inventory.CarriedBy(survivorId: Person).Select(selector: item => item.Id).Order()];
        owned.ShouldNotBeEmpty();
        session.Step(elapsedMilliseconds: 5000);
        Standing(session: session).ShouldBe(expected: 21_100);
        SurvivorsMeleeTests.Survivor(session: session, id: Person).Health.ShouldBe(expected: 10);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        SurvivorsMeleeTests.Survivor(session: session, id: Person).Health.ShouldBe(expected: 2);
        CampSafetyTests.Root(session: session).Combat.FatalHits.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 1200 - FightDriver.WindUp);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        RunPublication root = CampSafetyTests.Root(session: session);
        SurvivorsMeleeTests.Survivor(session: session, id: Person).Health.ShouldBe(expected: 0);
        DamageHit hit = root.Combat.FatalHits.ShouldHaveSingleItem();
        (hit.SourceId, hit.TargetId, hit.SourceKind).ShouldBe(expected: (First, Person, DamageSourceKind.Survivor));
        LootDeath death = root.Loot.Deaths.Values.ShouldHaveSingleItem();
        session.Inventory.CarriedBy(survivorId: Person).ShouldBeEmpty();
        session.Inventory.Items.Where(predicate: item => session.Inventory.PathTo(itemId: item.Id)?.Root
                is CorpseEquipment corpse && CampSafetyTests.Same(left: corpse.CorpseId, right: death.CorpseId))
                .Select(selector: item => item.Id).Order().ShouldBe(expected: owned);
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// A weapon of a brute acts with its factor on people and structures alike and wears once per strike. Two weapons
    /// land in the same step.
    /// </summary>
    [Theory]
    [InlineData("IT-05", null, "35.1")]
    [InlineData("IT-03", "IT-04", "37.8")]
    public void Strike_Weapon_UsesFactorAndWears(string right, string? left, string damage)
    {
        decimal lost = decimal.Parse(s: damage, provider: CultureInfo.InvariantCulture);
        foreach (bool wall in new[] { true, false })
        {
            FoundationSession session = Field(person: wall ? -30_000 : 27_000);
            string brute = ZombieArchetypeTests.Zombie(session: session, archetype: "brute", x: Local(at: 28_100));
            InventoryItem[] hands = [.. new[] { ("right-hand", right), ("left-hand", left) }
                    .Where(predicate: hand => hand.Item2 is not null).Select(selector: hand =>
                            SurvivorsMeleeTests.Equip(session: session, id: hand.Item2.ShouldNotBeNull(),
                                    slot: hand.Item1, owner: brute))];
            if (wall)
            {
                Build(session: session, defenses: [Built(side: 1)]);
            }

            session.Step(elapsedMilliseconds: 16);
            session.Step(elapsedMilliseconds: 700);
            (wall ? Health(session: session, id: Wall(side: 1)) + 750
                    : SurvivorsMeleeTests.Survivor(session: session, id: Person).Health + 900)
                    .ShouldBe(expected: 1000 - lost);
            foreach (InventoryItem hand in hands)
            {
                session.Inventory.Find(itemId: hand.Id).ShouldNotBeNull()
                        .Condition.ShouldBe(expected: hand.Condition - 1);
            }
        }
    }

    /// <summary>
    /// A structure has no armor and a person has. With hands that hold only an empty bow a zombie strikes with its
    /// fists.
    /// </summary>
    [Fact]
    public void Strike_EmptyBow_UsesFists()
    {
        FoundationSession session = Field(person: 27_000);
        Zombie(session: session, at: 28_100);
        InventoryItem bow = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand",
                owner: First);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-19", slot: "body-armor", owner: Person);
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        decimal left = SurvivorsMeleeTests.Survivor(session: session, id: Person).Health;
        left.ShouldBe(expected: 100 - 8 * (1 - session.Definitions.Combat.ArmorByItem["IT-19"].Reduction));
        left.ShouldBeGreaterThan(expected: 92);
        session.Inventory.Find(itemId: bow.Id).ShouldNotBeNull().Condition.ShouldBe(expected: bow.Condition);
        Place(session: session, id: Person, at: -30_000);
        Build(session: session, defenses: [Built(side: 1)]);
        session.Step(elapsedMilliseconds: 1200 - FightDriver.WindUp);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Health(session: session, id: Wall(side: 1)).ShouldBe(expected: 242);
    }

    /// <summary>The box of the main building counts for the reach: 1,350 is in contact and 1,351 is not yet.</summary>
    [Theory]
    [InlineData(1350, 8)]
    [InlineData(-1350, 8)]
    [InlineData(100, 8)]
    [InlineData(1351, 0)]
    public void Strike_MainBuilding_LosesHealth(int at, int damage)
    {
        FoundationSession session = Field();
        Zombie(session: session, at: at);
        session.Step(elapsedMilliseconds: 0);
        decimal before = Health(session: session, id: RunCampSites.MainId);
        CampBundle struck = FightDriver.Strike(session: session);
        RunCampSites.DefenseOf(world: struck.World, id: RunCampSites.MainId).ShouldNotBeNull().Health
                .ShouldBe(expected: before - damage);
        session.Step(elapsedMilliseconds: 16);
        Health(session: session, id: RunCampSites.MainId).ShouldBe(expected: before);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Health(session: session, id: RunCampSites.MainId).ShouldBe(expected: before - 8);
    }

    /// <summary>
    /// E026, held-out: people, towers and zombies stand at equal distances, and only the order in which the same rows
    /// are presented differs, in the saved bytes and in the live state. Every target, every strike and every health of
    /// the next five seconds is the same.
    /// </summary>
    [Fact]
    public void Phase08_E026_ShuffledTargetsGiveTheSameRun()
    {
        FoundationSession session = Opened(people: 5);
        (string id, decimal at)[] people = [(Person, 59_000), ("survivor-02", 61_000), ("survivor-03", 59_000),
            ("survivor-04", 61_000), ("survivor-05", 59_000)];
        foreach ((string id, decimal at) in people)
        {
            Place(session: session, id: id, at: at);
        }

        foreach (decimal at in Enumerable.Repeat(element: 60_000m, count: 8).Concat(second: Enumerable.Repeat(
                element: 33_000m, count: 8)))
        {
            _ = ZombieArchetypeTests.Zombie(session: session, archetype: "shambler", x: Local(at: at));
        }

        Build(session: session, defenses: [Defense(id: Tower, at: 29_900, wall: false),
            Defense(id: "right.tower.2", at: 36_100, wall: false)]);
        byte[] state = session.CaptureRunSnapshot();
        ImmutableArray<string> expected = FiveSeconds(state: state, turn: 0);
        expected.Distinct(comparer: StringComparer.Ordinal).Count().ShouldBeGreaterThan(expected: 10);
        for (int turn = 1; turn <= 7; turn++)
        {
            FiveSeconds(state: state, turn: turn).ShouldBe(expected: expected, customMessage: "turn " + turn.ToString(
                    provider: CultureInfo.InvariantCulture));
        }
    }

    /// <summary>
    /// E023: a target at exactly the reach is struck and one that is a little farther is not. Six of seven zombies at
    /// a wall strike and three of four at a person, the nearest ones, also while they wind up and cool down. The one
    /// without a place stands, pays nothing and starts no cooldown.
    /// </summary>
    [Fact]
    public void Phase08_E023_LimitsAndReachAreInclusive()
    {
        foreach ((decimal at, bool struck) in new[] { (28_100m, true), (28_100.001m, false), (28_101, false) })
        {
            FoundationSession person = Field(person: 27_000);
            Zombie(session: person, at: at);
            HealthOf(population: FightDriver.Strike(session: person).Population, id: Person).ShouldBe(
                    expected: struck ? 92 : 100);
            FoundationSession wall = Field();
            Zombie(session: wall, at: at);
            Build(session: wall, defenses: [Built(side: 1)]);
            RunCampSites.DefenseOf(world: FightDriver.Strike(session: wall).World, id: Wall(side: 1))
                    .ShouldNotBeNull().Health.ShouldBe(expected: struck ? 242 : 250);
        }

        foreach ((bool wall, int limit) in new[] { (true, 6), (false, 3) })
        {
            FoundationSession session = Field(person: wall ? -30_000 : 27_000);
            Zombie(session: session, at: 28_100);
            string[] near = [.. Enumerable.Range(start: 0, count: limit).Select(selector: index =>
                    Group(session: session, count: 1, at: 28_099 - index)[0])];
            if (wall)
            {
                Build(session: session, defenses: [Built(side: 1)]);
            }

            session.Step(elapsedMilliseconds: 0);
            for (int step = 1; step <= 25; step++)
            {
                session.Step(elapsedMilliseconds: 100);
                int rounds = 1 + (step - 1) / 12;
                int landed = (step + 6) / 12;
                (wall ? Health(session: session, id: Wall(side: 1)) - 150
                        : SurvivorsMeleeTests.Survivor(session: session, id: Person).Health)
                        .ShouldBe(expected: 100 - 8 * limit * landed);
                near.ShouldAllBe(elementPredicate: id =>
                        SurvivorsMeleeTests.Survivor(session: session, id: id).Strikes == rounds);
                RunSurvivor waiting = SurvivorsMeleeTests.Survivor(session: session, id: First);
                (waiting.Strikes, waiting.Stamina, waiting.AttackAvailableAt, waiting.StrikeAt).ShouldBe(
                        expected: (0, 100, null, null));
                Standing(session: session).ShouldBe(expected: 28_100);
            }
        }
    }

    /// <summary>
    /// E024: at the same distance the target of the zombie comes first, then a person before a structure, then the
    /// lower ID. The zombie turns to what it strikes.
    /// </summary>
    [Theory]
    [InlineData(null, "survivor-01")]
    [InlineData("survivor-02", "survivor-02")]
    [InlineData("survivor-03", "survivor-03")]
    [InlineData("right.wall.1", "right.wall.1")]
    [InlineData("ghost", "survivor-01")]
    [InlineData("zombie-000001", "survivor-01")]
    [InlineData("right.tower.1", "survivor-01")]
    public void Phase08_E024_EqualDistancePicksBodyThenLowerId(string? target, string struck)
    {
        FoundationSession session = Opened(people: 3);
        foreach ((string id, decimal at) in new[]
        {
            (Person, 27_000m), ("survivor-02", 27_000), ("survivor-03", 29_200),
        })
        {
            Place(session: session, id: id, at: at);
        }

        Zombie(session: session, at: 28_100);
        Build(session: session, defenses: [Built(side: 1)]);
        Aim(session: session, target: target);
        CampBundle acted = FightDriver.Strike(session: session);
        foreach (string id in new[] { Person, "survivor-02", "survivor-03" })
        {
            HealthOf(population: acted.Population, id: id).ShouldBe(expected: CampSafetyTests.Same(left: id,
                    right: struck) ? 92 : 100);
        }

        RunCampSites.DefenseOf(world: acted.World, id: Wall(side: 1)).ShouldNotBeNull().Health
                .ShouldBe(expected: CampSafetyTests.Same(left: Wall(side: 1), right: struck) ? 242 : 250);
        CampSafetyTests.Find(root: RunCampPolicy.Frame(root: CampSafetyTests.Root(session: session), bundle: acted),
                id: First).Facing.ShouldBe(expected: struck is "survivor-03" ? 1 : -1);
    }

    /// <summary>
    /// E028: a shambler strikes at 0, 1,200 and 2,400 ms after its first strike and not one millisecond earlier. A
    /// step of 0 ms, a second publication at the same time, a command of the player and a restore give no strike.
    /// </summary>
    [Fact]
    public void Phase08_E028_NoSecondStrikeInOneCooldown()
    {
        FoundationSession session = Field();
        Zombie(session: session, at: 28_100);
        Build(session: session, defenses: [Built(side: 1)]);
        Repeat(session: session, sequence: 1);
        Struck(session: session).ShouldBe(expected: (0, null, 250));
        session.Step(elapsedMilliseconds: 16);
        Struck(session: session).ShouldBe(expected: (1, 16, 250));
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Struck(session: session).ShouldBe(expected: (1, 16, 242));
        Repeat(session: session, sequence: 2);
        Struck(session: session).ShouldBe(expected: (1, 16, 242));
        session.Step(elapsedMilliseconds: 1199 - FightDriver.WindUp);
        Struck(session: session).ShouldBe(expected: (1, 16, 242));
        Repeat(session: session, sequence: 3);
        session.Step(elapsedMilliseconds: 1);
        Struck(session: session).ShouldBe(expected: (2, 1216, 242));
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Struck(session: session).ShouldBe(expected: (2, 1216, 234));
        Repeat(session: session, sequence: 4);
        session.Step(elapsedMilliseconds: 1200 - FightDriver.WindUp);
        Struck(session: session).ShouldBe(expected: (3, 2416, 234));
    }

    /// <summary>
    /// E029: the blows of two zombies land on a person with 5 health in the same step. The lower ID kills it. The other
    /// one paid for its blow when it began, but it hits nobody. There is one death and one corpse.
    /// </summary>
    [Fact]
    public void Phase08_E029_DeadTargetTakesNothingMore()
    {
        FoundationSession session = Field(person: 27_000);
        Zombie(session: session, at: 28_100);
        string second = ZombieArchetypeTests.Zombie(session: session, archetype: "shambler", x: Local(at: 27_500));
        Wound(session: session, id: Person, health: 5);
        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        RunPublication root = CampSafetyTests.Root(session: session);
        root.Combat.FatalHits.ShouldHaveSingleItem().SourceId.ShouldBe(expected: First);
        root.Loot.Deaths.Count.ShouldBe(expected: 1);
        root.World.Anchors.Count(predicate: anchor => anchor.Kind == WorldAccess.Corpse).ShouldBe(expected: 1);
        SurvivorsMeleeTests.Survivor(session: session, id: First).Strikes.ShouldBe(expected: 1);
        RunSurvivor late = SurvivorsMeleeTests.Survivor(session: session, id: second);
        (late.Strikes, late.Stamina, late.AttackAvailableAt, late.StrikeAt, late.LastStaminaSpend).ShouldBe(
                expected: (1, 97, 1216, 16, 16));
        CampOrderTests.RoundTrip(session: session);
    }

    /// <summary>
    /// The place of a dead striker belongs to the next zombie in the next step. The blow that the dead one had in the
    /// air never lands.
    /// </summary>
    [Fact]
    public void Slot_OfADeadStriker_GoesToTheNextOne()
    {
        FoundationSession session = Field(person: 26_600);
        string[] zombies = Group(session: session, count: 7, at: 28_100);
        Build(session: session, defenses: [Built(side: 1)]);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-06", slot: "right-hand");
        Wound(session: session, id: First, health: 5);
        session.Step(elapsedMilliseconds: 16);
        Strikes(session: session, ids: zombies).ShouldBe(expected: [1, 1, 1, 1, 1, 1, 0]);
        session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: 1, aim: new CombatAim(x: 28_100, y: 0))
                .Hits.ShouldHaveSingleItem().TargetId.ShouldBe(expected: First);
        SurvivorsMeleeTests.Survivor(session: session, id: First).Health.ShouldBe(expected: 0);
        session.Step(elapsedMilliseconds: 16);
        Strikes(session: session, ids: zombies).ShouldBe(expected: [1, 1, 1, 1, 1, 1, 1]);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Health(session: session, id: Wall(side: 1)).ShouldBe(expected: 250 - 6 * 8);
    }

    /// <summary>
    /// A zombie that struck keeps its place until it can strike again. A nearer one that arrives in that time waits, so
    /// no more zombies than the limit ever strike a wall or a person within one interval. Then the nearest go first.
    /// </summary>
    [Theory]
    [InlineData(true, 6)]
    [InlineData(false, 3)]
    public void Slot_OfACoolingZombie_IsNotTaken(bool wall, int limit)
    {
        FoundationSession session = Field(person: wall ? -30_000 : 27_000);
        string[] zombies = Group(session: session, count: limit, at: 28_100);
        if (wall)
        {
            Build(session: session, defenses: [Built(side: 1)]);
        }

        session.Step(elapsedMilliseconds: 100);
        Strikes(session: session, ids: zombies).ShouldAllBe(elementPredicate: count => count == 1);
        string nearer = Group(session: session, count: 1, at: 28_050)[0];
        for (int step = 1; step <= 11; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            Strikes(session: session, ids: [nearer]).ShouldBe(expected: [0], customMessage: "step " + step.ToString(
                    provider: CultureInfo.InvariantCulture));
        }

        session.Step(elapsedMilliseconds: 100);
        Strikes(session: session, ids: [nearer]).ShouldBe(expected: [1]);
        Strikes(session: session, ids: zombies).Sum().ShouldBe(expected: 2 * limit - 1);
        session.Step(elapsedMilliseconds: 1100);
        Strikes(session: session, ids: [.. zombies, nearer]).Sum().ShouldBe(expected: 2 * limit);
    }

    /// <summary>
    /// Three zombies strike one person and then turn to another one that comes nearer. Until they can strike again they
    /// keep their places at the first person, so a fourth zombie waits there. They hold none at the second person, so
    /// another zombie strikes that one at once.
    /// </summary>
    [Fact]
    public void Slot_OfAZombieThatTurnsAway_StaysAtTheStruckPerson()
    {
        FoundationSession session = Opened(people: 2);
        Place(session: session, id: Person, at: 27_000);
        Place(session: session, id: "survivor-02", at: 40_000);
        string[] zombies = Group(session: session, count: 3, at: 28_100);
        session.Step(elapsedMilliseconds: 100);
        Strikes(session: session, ids: zombies).ShouldBe(expected: [1, 1, 1]);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        HealthOf(population: session.Population, id: Person).ShouldBe(expected: 100 - 3 * 8);
        Place(session: session, id: "survivor-02", at: 29_000);
        string first = Group(session: session, count: 1, at: 26_500)[0];
        string second = Group(session: session, count: 1, at: 30_000)[0];
        session.Step(elapsedMilliseconds: 0);
        CampSafetyTests.Root(session: session).Campaign.Zombies.Where(predicate: row => zombies.Contains(value: row.Id,
                comparer: StringComparer.Ordinal)).ShouldAllBe(elementPredicate: row => row.TargetId == "survivor-02");
        session.Step(elapsedMilliseconds: 1);
        CampOrderTests.RoundTrip(session: session);
        for (int step = 1; step <= 7; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            Strikes(session: session, ids: [first, second]).ShouldBe(expected: [0, 1]);
        }

        session.Step(elapsedMilliseconds: 49);
        Strikes(session: session, ids: [first]).ShouldBe(expected: [1]);
    }

    /// <summary>
    /// Three zombies strike a person who then leaves their reach. Their places stay taken until they can strike again,
    /// so three others at the person wait, also when nobody of the first three can come back to it. They do not wait a
    /// millisecond longer.
    /// </summary>
    [Theory]
    [InlineData(27_250)]
    [InlineData(40_000)]
    public void Slot_OfAPersonWhoStepsAway_StaysTakenForOneInterval(int away)
    {
        FoundationSession session = Field(person: 27_000);
        string[] near = Group(session: session, count: 3, at: 25_900);
        string[] others = Group(session: session, count: 3, at: away + 1100);
        session.Step(elapsedMilliseconds: 16);
        Strikes(session: session, ids: [.. near, .. others]).ShouldBe(expected: [1, 1, 1, 0, 0, 0]);
        Place(session: session, id: Person, at: away);
        foreach (int length in new[] { 1, 1198 })
        {
            session.Step(elapsedMilliseconds: length);
            Strikes(session: session, ids: [.. near, .. others]).ShouldBe(expected: [1, 1, 1, 0, 0, 0]);
        }

        session.Step(elapsedMilliseconds: 1);
        Strikes(session: session, ids: [.. near, .. others]).Sum().ShouldBe(expected: 6);
    }

    /// <summary>
    /// Zombies that cool down after a kill, after the fall of a wall or after a spit hold no place. A ready zombie
    /// strikes the next person at once, although three cooling ones reach this person too.
    /// </summary>
    [Theory]
    [InlineData("person")]
    [InlineData("wall")]
    [InlineData("spit")]
    public void Slot_AfterTheStruckTargetIsGone_IsFree(string struck)
    {
        FoundationSession session = Opened(people: 2);
        Place(session: session, id: Person, at: -30_000);
        Place(session: session, id: "survivor-02", at: struck switch
        {
            "person" => 27_000,
            "wall" => -30_000,
            _ => 35_000,
        });
        string[] zombies = [.. Enumerable.Range(start: 0, count: 3).Select(selector: _ => ZombieArchetypeTests.Zombie(
                session: session, archetype: struck is "spit" ? "spitter" : "shambler", x: Local(at: 28_100)))];
        if (struck is "wall")
        {
            Build(session: session, defenses: [Built(side: 1) with { Health = 24 }]);
        }
        else if (struck is "person")
        {
            Wound(session: session, id: "survivor-02", health: 24);
        }
        else
        {
            session.Step(elapsedMilliseconds: 0);
        }

        session.Step(elapsedMilliseconds: 16);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        zombies.ShouldAllBe(elementPredicate: id => SurvivorsMeleeTests.Survivor(session: session, id: id)
                .AttackAvailableAt > 1000);
        Place(session: session, id: Person, at: 29_000);
        string ready = Group(session: session, count: 1, at: 30_000)[0];
        session.Step(elapsedMilliseconds: 16);
        Strikes(session: session, ids: [ready]).ShouldBe(expected: [1]);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        SurvivorsMeleeTests.Survivor(session: session, id: Person).Health.ShouldBe(expected: 92);
    }

    /// <summary>
    /// A zombie that is ready but too tired to strike holds no place, so another one strikes in the same step. It gets
    /// a free place when it can pay again.
    /// </summary>
    [Fact]
    public void Slot_OfATiredZombie_IsFree()
    {
        FoundationSession session = Field(person: 27_000);
        string[] tired = Group(session: session, count: 3, at: 28_000);
        string ready = Group(session: session, count: 1, at: 28_100)[0];
        CampOrderTests.Seed(session: session, edit: root =>
        {
            foreach (string id in tired)
            {
                CampSafetyTests.Survivor(root: root, id: id)["Stamina"] = 0;
            }
        });
        session.Step(elapsedMilliseconds: 16);
        Strikes(session: session, ids: [.. tired, ready]).ShouldBe(expected: [0, 0, 0, 1]);
        session.Step(elapsedMilliseconds: 300);
        Strikes(session: session, ids: [.. tired, ready]).ShouldBe(expected: [1, 1, 0, 1]);
    }

    /// <summary>
    /// A saved strike names its target. A save from before this member loads. One whose struck target has no strike,
    /// belongs to a shot or is blank does not, and a blow in the air always needs its target. The
    /// strike keeps its place until the zombie is ready again, so a ready time later than the longest interval of a
    /// table is refused too.
    /// </summary>
    [Fact]
    public void Slot_StruckTargetInASave_IsChecked()
    {
        FoundationSession session = Field();
        Zombie(session: session, at: 28_100);
        Build(session: session, defenses: [Built(side: 1)]);
        session.Step(elapsedMilliseconds: 16);
        SurvivorsMeleeTests.Survivor(session: session, id: First).StruckId.ShouldBe(expected: Wall(side: 1));
        CampOrderTests.RoundTrip(session: session);
        Loads(state: session.CaptureRunSnapshot(), edit: row =>
                row.Remove(propertyName: "StruckId").ShouldBeTrue()).ShouldBeFalse();
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        SurvivorsMeleeTests.Survivor(session: session, id: First).StruckId.ShouldBe(expected: Wall(side: 1));
        CampOrderTests.RoundTrip(session: session);
        byte[] state = session.CaptureRunSnapshot();
        foreach ((Action<JsonObject> edit, bool loads) in new (Action<JsonObject>, bool)[]
        {
            (row => row.Remove(propertyName: "StruckId").ShouldBeTrue(), true),
            (row => row["StruckId"] = " ", false), (row => row["StrikeAt"] = null, false),
            (row => row["StrikeAim"] = new JsonObject { ["X"] = 1000, ["Y"] = 1000 }, false),
            (row => row["AttackAvailableAt"] = 600_466, true), (row => row["AttackAvailableAt"] = 600_467, false),
            (row => row["AttackAvailableAt"] = 1e27m, false), (row => row["FoodAvailableAt"] = 600_466, true),
            (row => row["FoodAvailableAt"] = 600_467, false),
        })
        {
            Loads(state: state, edit: edit).ShouldBe(expected: loads);
        }
    }

    /// <summary>
    /// Three people, a wall and a tower stand so near to each other that many zombies reach several of them. In no step
    /// more zombies than the limit touch one of them within the interval of their strike at it. The last start broke
    /// the limit of the wall when a zombie kept its place at a target that it chose after its strike.
    /// </summary>
    [Fact]
    public void Slot_ManyTargetsTogether_KeepsEachLimit()
    {
        foreach (int start in new[] { 1, 2, 92 })
        {
            var random = new Random(Seed: start);
            FoundationSession session = Opened(people: 3);
            string[] people = [Person, "survivor-02", "survivor-03"];
            foreach (string id in people)
            {
                Place(session: session, id: id, at: 26_000 + random.Next(maxValue: 4000));
            }

            string[] zombies = [.. Enumerable.Range(start: 0, count: 14).Select(selector: _ => Group(session: session,
                    count: 1, at: 26_500 + random.Next(maxValue: 4000))[0])];
            Build(session: session, defenses: [Built(side: 1), Defense(id: Tower, at: 29_900, wall: false)]);
            for (int step = 1; step <= 80; step++)
            {
                Heal(session: session);
                session.Step(elapsedMilliseconds: 16 + random.Next(maxValue: 100));
                Busy(session: session).Where(predicate: pair => pair.count > (people.Contains(value: pair.targetId,
                        comparer: StringComparer.Ordinal) ? 3 : 6)).ShouldBeEmpty(customMessage: "start "
                                + start.ToString(provider: CultureInfo.InvariantCulture));
            }

            Strikes(session: session, ids: zombies).Sum().ShouldBeGreaterThan(expected: 30);
        }
    }

    /// <summary>
    /// Twelve zombies of all types, with and without weapons, stand around a person who walks at a wall. In no interval
    /// more zombies than the limit strike the person or the wall, also when the struck target is out of their reach
    /// again. No zombie that could strike waits while its target has a free place, so a place is never kept longer than
    /// the interval of its strike.
    /// </summary>
    [Fact]
    public void Slot_PersonWhoWalks_KeepsEachLimitAndNoFreePlace()
    {
        int people = 0;
        int away = 0;
        foreach (int start in Enumerable.Range(start: 1, count: 8))
        {
            FoundationSession session = Walked(start: start, random: out Random random);
            for (int step = 0; step < 250; step++)
            {
                decimal at = Standing(session: session, id: Person);
                int side = at < 27_000 ? 1 : at > 30_000 ? -1 : random.Next(maxValue: 3) - 1;
                if (step % 8 == 0)
                {
                    session.TryAcceptMotion(controller: SurvivorsMeleeTests.Control(), sequence: step / 8 + 1,
                            input: new LocomotionInput(left: side < 0, right: side > 0)).accepted.ShouldBeTrue();
                }

                Heal(session: session);
                session.Step(elapsedMilliseconds: 16);
                RunPublication root = CampSafetyTests.Root(session: session);
                string place = FormattableString.Invariant(formattable: $"start {start} step {step}");
                Dictionary<string, int> held = Held(root: root);
                held.GetValueOrDefault(key: Person).ShouldBeLessThanOrEqualTo(expected: 3, customMessage: place);
                held.GetValueOrDefault(key: Wall(side: 1)).ShouldBeLessThanOrEqualTo(expected: 6, customMessage: place);
                Idle(root: root, held: held).ShouldBeEmpty(customMessage: place);
                people += held.GetValueOrDefault(key: Person) == 3 ? 1 : 0;
                away += held.GetValueOrDefault(key: Person) - Busy(session: session).Where(predicate: pair =>
                        CampSafetyTests.Same(left: pair.targetId, right: Person)).Sum(selector: pair => pair.count);
            }
        }

        people.ShouldBeGreaterThan(expected: 800);
        away.ShouldBeGreaterThan(expected: 80);
    }

    /// <summary>The fourth zombie at a person strikes the wall that is also in its reach.</summary>
    [Fact]
    public void Slot_FullTarget_LeavesTheOthersFree()
    {
        FoundationSession session = Field(person: 27_000);
        string[] zombies = Group(session: session, count: 4, at: 28_100);
        Build(session: session, defenses: [Built(side: 1)]);
        foreach (string id in zombies)
        {
            Choice(session: session, id: id).target.ShouldBe(expected: Person);
        }

        session.Step(elapsedMilliseconds: 16);
        Strikes(session: session, ids: zombies).ShouldBe(expected: [1, 1, 1, 1]);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        SurvivorsMeleeTests.Survivor(session: session, id: Person).Health.ShouldBe(expected: 100 - 3 * 8);
        Health(session: session, id: Wall(side: 1)).ShouldBe(expected: 242);
    }

    /// <summary>
    /// The height of a person counts for the reach, terrain stops a strike, a ruin takes no place and an unfinished
    /// frame can be struck.
    /// </summary>
    [Fact]
    public void Contact_HeightTerrainAndRuins_Count()
    {
        FoundationSession session = Seen(zombie: 28_100, person: 27_000);
        RunPublication root = CampSafetyTests.Root(session: session);
        Granted(root: root).ShouldBe(expected: [(First, Person)]);
        Granted(root: root, population: Edited(root: root, id: Person, edit: row => row with { HeightSubunits = 1 }))
                .ShouldBeEmpty();
        var rock = new WorldBlocker(id: "rock", minimum: new WorldPoint(x: 27_400, y: -1000),
                maximum: new WorldPoint(x: 27_600, y: 3000));
        RunWorld world = root.World;
        Granted(root: root, world: new RunWorld(origin: world.Origin, groundContactSubunits:
                world.GroundContactSubunits, mainBuilding: world.MainBuilding, ranges: world.Settings,
                defenses: world.Defenses, blockers: [rock], hostiles: world.Hostiles, anchors: world.Anchors,
                survivorBarriers: world.SurvivorBarriers)).ShouldBeEmpty();
        RunPopulation alone = Edited(root: root, id: Person, edit: row => row with { Health = 0 });
        WorldDefense wall = Built(side: 1);
        foreach ((WorldDefense row, bool struck) in new[]
        {
            (wall, true), (wall with { Living = false, Health = 0 }, false),
            (new WorldDefense(id: wall.Id, contact: wall.Contact, completed: false, living: true, isWall: true), true),
        })
        {
            Granted(root: root, population: alone, world: world.WithDefenses(defenses: [row])).ShouldBe(
                    expected: struck ? [(First, wall.Id)] : []);
        }
    }

    /// <summary>
    /// Zombies walk past the barracks, the sawmill and the workshop, finished or not, because the rule that sends them
    /// there is not in the game yet (specification 17.9, Zombies). An attacking zombie within reach of such a building
    /// chooses the main building and gets no contact. A tower at the same place gives one.
    /// </summary>
    [Theory]
    [InlineData("left.barracks.1", -6_700)]
    [InlineData("right.workshop.1", 6_600)]
    [InlineData("right.sawmill.1", 13_100)]
    public void Contact_BarracksSawmillAndWorkshop_AreLeftAlone(string id, int at)
    {
        int side = Math.Sign(value: at);
        foreach (bool completed in new[] { true, false })
        {
            FoundationSession session = Field(person: -30_000 * side);
            Zombie(session: session, at: at + (500 * side));
            Build(session: session, defenses: [new WorldDefense(id: id, contact: new WorldPoint(x: at, y: 0),
                    completed: completed, living: true, isWall: false, health: 250, maximum: 250)]);
            Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, -side, 1350 * side));
            Record(session: session).Mode.ShouldBe(expected: ZombieMode.Attack);
            RunPublication root = CampSafetyTests.Root(session: session);
            Granted(root: root).ShouldBeEmpty();
            Granted(root: root, world: root.World.WithDefenses(defenses: [Defense(id: Tower, at: at, wall: false)]))
                    .ShouldBe(expected: [(First, Tower)]);
            for (int step = 0; step < 10; step++)
            {
                session.Step(elapsedMilliseconds: 100);
            }

            Strikes(session: session, ids: [First]).ShouldBe(expected: [0]);
            Health(session: session, id: id).ShouldBe(expected: 250);
        }
    }

    /// <summary>
    /// A person inside a building is no target and takes no blow (specification 17.9, Inside a building). The same
    /// person outside, at the same place, is both.
    /// </summary>
    [Fact]
    public void Threat_PersonInsideABuilding_IsNoTarget()
    {
        FoundationSession session = Seen(zombie: 28_100, person: 27_000);
        RunPublication root = CampSafetyTests.Root(session: session);
        RunPopulation inside = Edited(root: root, id: Person, edit: row => row with { InsideId = RunCampSites.MainId });
        Granted(root: root).ShouldBe(expected: [(First, Person)]);
        Chosen(root: root).Campaign.Zombies.ShouldHaveSingleItem().TargetId.ShouldBe(expected: Person);
        Granted(root: root, population: inside).ShouldBeEmpty();
        Chosen(root: root, population: inside).Campaign.Zombies.ShouldHaveSingleItem().TargetId.ShouldBe(
                expected: RunCampSites.MainId);
    }

    /// <summary>Both limits come from the combat table. A value that is no whole number from 1 on is refused.</summary>
    [Fact]
    public void ContactLimits_Table_IsRead()
    {
        FoundationSession session = Field(person: 27_000);
        _ = Group(session: session, count: 10, at: 28_100);
        Build(session: session, defenses: [Built(side: 1)]);
        RunPublication root = CampSafetyTests.Root(session: session);
        foreach ((RunDefinitions definitions, int structure, int person) in new[]
        {
            (root.Definitions, 6, 3), (Limits(structure: "4", survivor: "2"), 4, 2),
        })
        {
            ImmutableArray<(string zombieId, string targetId)> granted = Granted(root: root,
                    definitions: definitions);
            granted.Select(selector: pair => pair.zombieId).ShouldBe(expected: root.Campaign.Zombies.Take(
                    count: structure + person).Select(selector: row => row.Id));
            granted.Count(predicate: pair => CampSafetyTests.Same(left: pair.targetId, right: Person))
                    .ShouldBe(expected: person);
            granted.Count(predicate: pair => CampSafetyTests.Same(left: pair.targetId, right: Wall(side: 1)))
                    .ShouldBe(expected: structure);
        }

        foreach (string value in new[] { "0", "-1", "1.5", "1001", "null", "\"3\"" })
        {
            Should.Throw<InvalidDataException>(actual: () => Limits(structure: value, survivor: "3")).Message
                    .ShouldContain(expected: "combat.json");
            Should.Throw<InvalidDataException>(actual: () => Limits(structure: "6", survivor: value)).Message
                    .ShouldContain(expected: "combat.json");
        }

        Should.Throw<InvalidDataException>(actual: () => Changed(file: "combat.json",
                ("\"structure\": 6,", string.Empty))).Message.ShouldContain(expected: "structure");
        Should.Throw<InvalidDataException>(actual: () => Changed(file: "combat.json",
                ("\"contactLimits\"", "\"contacts\""))).Message.ShouldContain(expected: "contactLimits");
    }

    /// <summary>
    /// A zombie with too little stamina strikes in the first step in which it can pay, and waits without a cooldown.
    /// </summary>
    [Fact]
    public void Strike_WithoutStamina_Waits()
    {
        FoundationSession session = Field();
        Zombie(session: session, at: 28_100);
        Build(session: session, defenses: [Built(side: 1)]);
        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: First)["Stamina"] = 2);
        for (int step = 0; step < 8; step++)
        {
            session.Step(elapsedMilliseconds: 10);
            Struck(session: session).ShouldBe(expected: (0, null, 250));
            SurvivorsMeleeTests.Survivor(session: session, id: First).AttackAvailableAt.ShouldBeNull();
        }

        session.Step(elapsedMilliseconds: 10);
        Struck(session: session).ShouldBe(expected: (1, 90, 250));
        SurvivorsMeleeTests.Survivor(session: session, id: First).Stamina.ShouldBe(expected: 0.08m);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Struck(session: session).ShouldBe(expected: (1, 90, 242));
    }

    /// <summary>
    /// Twelve seconds at a wall give the same health, stamina, wear and strike times in short steps, in longer ones
    /// and with a restore after 4.2 seconds, when no blow is in the air. The steps divide the interval of the hand. The
    /// last blow does not land any more.
    /// </summary>
    [Theory]
    [InlineData(null, 400, 11)]
    [InlineData("IT-04", 300, 14)]
    public void Strike_SplitTime_GivesTheSameHealth(string? weapon, int length, int strikes)
    {
        (int step, bool restore)[] ways = [(100, false), (length, false), (100, true)];
        var ends = new List<string>();
        foreach ((int step, bool restore) in ways)
        {
            FoundationSession session = Field();
            Zombie(session: session, at: 28_100);
            InventoryItem? hand = weapon is null ? null : SurvivorsMeleeTests.Equip(session: session, id: weapon,
                    slot: "right-hand", owner: First);
            Build(session: session, defenses: [Built(side: 1) with { Health = 1000, Maximum = 1000 }]);
            session.Step(elapsedMilliseconds: 16);
            var times = new List<decimal?>();
            for (int elapsed = 0; elapsed < 12_000; elapsed += step)
            {
                if (restore && elapsed == 4200)
                {
                    session = Loaded(data: session.CaptureRunSnapshot());
                }

                session.Step(elapsedMilliseconds: step);
                decimal? at = SurvivorsMeleeTests.Survivor(session: session, id: First).StrikeAt;
                if (times.Count == 0 || times[^1] != at)
                {
                    times.Add(item: at);
                }
            }

            RunSurvivor zombie = SurvivorsMeleeTests.Survivor(session: session, id: First);
            zombie.Strikes.ShouldBe(expected: strikes);
            decimal? condition = hand is null ? null : session.Inventory.Find(itemId: hand.Id)?.Condition;
            condition.ShouldBe(expected: hand?.Condition - (strikes - 1));
            ends.Add(item: FormattableString.Invariant(formattable:
                    $"{Health(session: session, id: Wall(side: 1))}/{zombie.Stamina}/{condition}/")
                    + string.Join(separator: ',', values: times));
        }

        ends.Distinct(comparer: StringComparer.Ordinal).ShouldHaveSingleItem();
    }

    /// <summary>
    /// Hands that hold two broken weapons do not strike, and neither does a hostile without a campaign record. Both
    /// are ordinary results.
    /// </summary>
    [Fact]
    public void Strike_NoHandOrNoRecord_WaitsInThisStep()
    {
        FoundationSession session = Field(person: 27_000);
        Zombie(session: session, at: 28_100);
        CampSafetyTests.Threat(session: session, id: "stand-in", x: Local(at: 28_000));
        foreach (string slot in new[] { "right-hand", "left-hand" })
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-05", slot: slot, owner: First, condition: 0);
        }

        session.Step(elapsedMilliseconds: 1000);
        SurvivorsMeleeTests.Survivor(session: session, id: Person).Health.ShouldBe(expected: 100);
        Strikes(session: session, ids: [First, "stand-in"]).ShouldBe(expected: [0, 0]);
    }

    /// <summary>
    /// A zombie that defends its living portal goes for a person within 16 u of the portal or within 12 u of itself,
    /// both inclusive, although a tower is nearer. A zombie of a regular wave takes the nearer one.
    /// </summary>
    [Theory]
    [InlineData(98_000, 84_000, true)]
    [InlineData(98_000, 83_999, false)]
    [InlineData(98_000, 116_000, true)]
    [InlineData(98_000, 116_001, false)]
    [InlineData(60_000, 72_000, true)]
    [InlineData(60_000, 72_001, false)]
    [InlineData(60_000, 48_000, true)]
    [InlineData(60_000, 47_999, false)]
    public void Defender_PortalThreatened_GoesForThePerson(int zombie, int person, bool threat)
    {
        foreach (bool defends in new[] { true, false })
        {
            FoundationSession session = Field(person: person);
            Defender(session: session, at: zombie, wave: defends ? DefenseWave : null);
            Build(session: session, defenses: [Defense(id: Tower, at: zombie - 7000, wall: false)]);
            Choice(session: session).target.ShouldBe(expected: defends && threat ? Person : Tower);
        }
    }

    /// <summary>
    /// Among several attackers the one nearest to the zombie comes first, then the lower ID, and a wall between still
    /// is the target.
    /// </summary>
    [Fact]
    public void Defender_SeveralAttackers_TakesTheNearest()
    {
        FoundationSession session = Opened(people: 4);
        Defender(session: session, at: 72_000, wave: DefenseWave);
        foreach (((decimal first, decimal second, decimal third, decimal fourth) places, string target) in new[]
        {
            ((90_000m, 88_000m, -30_000m, -30_000m), "survivor-02"), ((88_000, 90_000, -30_000, -30_000), Person),
            ((115_000, -30_000, 100_000, 100_000), "survivor-03"), ((88_000, 90_000, -30_000, 61_000), "survivor-04"),
            ((-30_000, -30_000, 82_000, 62_000), "survivor-03"), ((88_000, -30_000, 83_000, 60_000), "survivor-03"),
        })
        {
            Place(session: session, id: Person, at: places.first);
            Place(session: session, id: "survivor-02", at: places.second);
            Place(session: session, id: "survivor-03", at: places.third);
            Place(session: session, id: "survivor-04", at: places.fourth);
            session.Step(elapsedMilliseconds: 0);
            Choice(session: session).target.ShouldBe(expected: target);
        }

        Build(session: session, defenses: [Defense(id: "right.wall.2", at: 78_000, wall: true)]);
        Choice(session: session).ShouldBe(expected: ("right.wall.2", 1, 74_900));

        FoundationSession beyond = Opened(people: 2);
        Place(session: beyond, id: Person, at: 100_000);
        Place(session: beyond, id: "survivor-02", at: 105_000);
        Defender(session: beyond, at: 130_000, wave: DefenseWave);
        beyond.Step(elapsedMilliseconds: 0);
        Choice(session: beyond).ShouldBe(expected: ("survivor-02", -1, 106_100));
    }

    /// <summary>
    /// The blow that destroys the portal ends the rule in the same publication: the zombie turns from the attacker at
    /// the portal to the camp and joins the attack.
    /// </summary>
    [Fact]
    public void Defender_PortalDestroyed_JoinsTheAttack()
    {
        FoundationSession session = Opened(people: 2);
        Place(session: session, id: Person, at: -30_000);
        Place(session: session, id: "survivor-02", at: 98_500);
        Defender(session: session, at: 70_000, wave: DefenseWave);
        PortalBarrierTests.Hurt(session: session, portalId: "right.portal.1", health: 5);
        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: "survivor-02")["Facing"] = 1);
        session.Step(elapsedMilliseconds: 0);
        Choice(session: session).ShouldBe(expected: ("survivor-02", 1, 97_400));
        session.AttackUncontrolled(survivorId: "survivor-02", sequence: 1).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        CampSafetyTests.Root(session: session).Campaign.Portals.Single(predicate: portal =>
                portal.Id is "right.portal.1").DestroyedAt.ShouldBe(expected: 0);
        Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, -1, 1350));
    }

    /// <summary>Without a person near the portal or the zombie a defender walks to the main building.</summary>
    [Fact]
    public void Defender_NoThreat_WalksToTheCamp()
    {
        FoundationSession session = Field(person: 30_000);
        Defender(session: session, at: 98_000, wave: DefenseWave);
        session.Step(elapsedMilliseconds: 0);
        Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, -1, 1350));
    }

    /// <summary>
    /// A tower between two hostiles at the same distance aims at the lower ID. When the other one strikes the tower,
    /// it aims at that one from the next step on. A nearer hostile stays its first target, and a tower that fell
    /// remembers nobody.
    /// </summary>
    [Fact]
    public void Tower_StruckByAZombie_AnswersNextStep()
    {
        FoundationSession session = Guarded(other: 18_900);
        session.Step(elapsedMilliseconds: 16);
        Attackers(session: session).ShouldBeEmpty();
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Health(session: session, id: Tower).ShouldBe(expected: 242);
        CampGuardTests.Slots(session: session).ShouldHaveSingleItem().TargetId.ShouldBe(expected: "stand-in");
        Attackers(session: session).ShouldBe(expected: [(Tower, First, 466)]);
        CampOrderTests.RoundTrip(session: session);
        session.Step(elapsedMilliseconds: 16);
        CampGuardTests.Slots(session: session).ShouldHaveSingleItem().TargetId.ShouldBe(expected: First);
        session.Step(elapsedMilliseconds: 734);
        session.Step(elapsedMilliseconds: FightDriver.WindUp);
        Attackers(session: session).ShouldBe(expected: [(Tower, First, 1666)]);

        FoundationSession nearer = Guarded(other: 19_000);
        nearer.Step(elapsedMilliseconds: 16);
        nearer.Step(elapsedMilliseconds: FightDriver.WindUp);
        nearer.Step(elapsedMilliseconds: 16);
        Attackers(session: nearer).ShouldBe(expected: [(Tower, First, 466)]);
        CampGuardTests.Slots(session: nearer).ShouldHaveSingleItem().TargetId.ShouldBe(expected: "stand-in");

        FoundationSession fallen = Guarded(other: 18_900, health: 8);
        fallen.Step(elapsedMilliseconds: 16);
        fallen.Step(elapsedMilliseconds: FightDriver.WindUp);
        Health(session: fallen, id: Tower).ShouldBe(expected: 0);
        Attackers(session: fallen).ShouldBeEmpty();
        CampOrderTests.RoundTrip(session: fallen);
    }

    /// <summary>The main building remembers who struck it, and a wall has no archers and remembers nobody.</summary>
    [Fact]
    public void Memory_MainBuildingAndWall_Differ()
    {
        FoundationSession main = Field();
        Zombie(session: main, at: 1350);
        main.Step(elapsedMilliseconds: 16);
        main.Step(elapsedMilliseconds: FightDriver.WindUp);
        Attackers(session: main).ShouldBe(expected: [(RunCampSites.MainId, First, 466)]);
        CampOrderTests.RoundTrip(session: main);
        FoundationSession wall = Field();
        Zombie(session: wall, at: 28_100);
        Build(session: wall, defenses: [Built(side: 1)]);
        wall.Step(elapsedMilliseconds: 16);
        wall.Step(elapsedMilliseconds: FightDriver.WindUp);
        Health(session: wall, id: Wall(side: 1)).ShouldBe(expected: 242);
        Attackers(session: wall).ShouldBeEmpty();
        CampOrderTests.RoundTrip(session: wall);
    }

    private const string DefenseWave = "wave.defense.right.portal.1.1";
    private const string First = "zombie-000001";
    private const string Tower = "right.tower.1";
    private const string Person = "survivor-01";

    /// <summary>
    /// Restores the state with its rows in another order, puts the rows of the live state in another order too, and
    /// lists after each step every target, every time of a strike and every health.
    /// </summary>
    private static ImmutableArray<string> FiveSeconds(byte[] state, int turn)
    {
        JsonObject json = JsonNode.Parse(utf8Json: state).ShouldNotBeNull().AsObject();
        foreach ((string section, string name) in new[]
        {
            ("Population", "Survivors"), ("World", "Defenses"), ("World", "Hostiles"), ("Inventory", "Items"),
        })
        {
            JsonObject owner = json[section].ShouldNotBeNull().AsObject();
            JsonNode?[] rows = [.. owner[name].ShouldNotBeNull().AsArray().Select(selector: row => row?.DeepClone())];
            owner[name] = new JsonArray(items: [.. Turned(rows: [.. rows], turn: turn)]);
        }

        FoundationSession session = Opened(people: 5);
        session.TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: json.ToJsonString()), error: out string? error)
                .ShouldBeTrue(customMessage: error);
        RunPublication root = CampSafetyTests.Root(session: session);
        RunPopulation people = root.Population;
        session.Publication = RunCampPolicy.Frame(root: root, bundle: new CampBundle(camp: root.Camp,
                population: new RunPopulation(survivors: Turned(rows: people.Survivors, turn: turn),
                        leases: people.Leases, issuedBindings: people.IssuedBindings,
                        lastControlGeneration: people.LastControlGeneration), inventory: root.Inventory,
                world: root.World.WithDefenses(defenses: Turned(rows: root.World.Defenses, turn: turn))
                        .WithHostiles(hostiles: Turned(rows: root.World.Hostiles, turn: turn)), combat: root.Combat));
        ImmutableArray<string>.Builder result = ImmutableArray.CreateBuilder<string>();
        for (int step = 0; step < 50; step++)
        {
            session.Step(elapsedMilliseconds: 100);
            root = CampSafetyTests.Root(session: session);
            result.Add(item: string.Join(separator: ' ', values: root.Campaign.Zombies.Select(selector: row =>
                    FormattableString.Invariant(formattable: $"{row.Id}>{row.TargetId}")).Concat(second:
                            root.Population.Survivors.OrderBy(keySelector: row => row.Id,
                                    comparer: StringComparer.Ordinal).Select(selector: row =>
                                            FormattableString.Invariant(
                                                    formattable: $"{row.Id}={row.Health:G29}@{row.StrikeAt:G29}")))
                    .Concat(second: root.World.Defenses.OrderBy(keySelector: row => row.Id,
                            comparer: StringComparer.Ordinal).Select(selector: row => FormattableString.Invariant(
                                    formattable: $"{row.Id}={row.Health:G29}")))));
        }

        return result.ToImmutable();
    }

    /// <summary>Gives the rows in one of eight orders. Turn 0 keeps them.</summary>
    private static ImmutableArray<T> Turned<T>(ImmutableArray<T> rows, int turn)
    {
        ImmutableArray<T> turned = turn >= 4 ? [.. rows.Reverse()] : rows;
        int first = turned.IsEmpty ? 0 : turn % 4 * 2 % turned.Length;
        return [.. turned.Skip(count: first), .. turned.Take(count: first)];
    }

    /// <summary>Gives an authored run whose only survivor stands at the place under the control of the host.</summary>
    private static FoundationSession Field(decimal person = -30_000)
    {
        FoundationSession session = Opened();
        Place(session: session, id: Person, at: person);
        return session;
    }

    private static FoundationSession Opened(int people = 1)
    {
        return new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor", secret: "combat",
                world: CampOrderTests.Shifted(contactX: 0),
                definitions: CampSafetyTests.Small(count: people).Definitions, authoredCamp: true);
    }

    private static FoundationSession Loaded(byte[] data)
    {
        FoundationSession session = Opened();
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return session;
    }

    /// <summary>
    /// Gives a run with a shambler behind the first portal of a side that looks away from the camp and has its first
    /// choice. The only survivor is on the other side.
    /// </summary>
    private static FoundationSession Marching(int side, string? weapon = null)
    {
        FoundationSession session = Field(person: -30_000 * side);
        Zombie(session: session, at: 102_000 * side);
        if (weapon is not null)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: weapon, slot: "right-hand", owner: First);
        }

        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: First)["Facing"] = side);
        session.Step(elapsedMilliseconds: 0);
        Choice(session: session).ShouldBe(expected: (RunCampSites.MainId, -side,
                (decimal?)(weapon is null ? 1350 : 1750) * side));
        return session;
    }

    /// <summary>Reads the packaged tables with another blocker for every site of the map that has this one.</summary>
    private static RunDefinitions Blocking(string before, string after)
    {
        return Changed(file: "map-sites.json", ("\"factionBlocker\": " + before, "\"factionBlocker\": " + after));
    }

    /// <summary>Reads the packaged tables with other texts in one file, which must hold each old one.</summary>
    private static RunDefinitions Changed(string file, params (string before, string after)[] texts)
    {
        return RunDefinitions.Load(read: (path, limit) =>
        {
            byte[] table = SurvivorsLoadTests.Resource(path: path, limit: limit);
            if (!path.EndsWith(value: "/" + file, comparisonType: StringComparison.Ordinal))
            {
                return table;
            }

            string text = Encoding.UTF8.GetString(bytes: table);
            foreach ((string before, string after) in texts)
            {
                text.ShouldContain(expected: before);
                text = text.Replace(oldValue: before, newValue: after, comparisonType: StringComparison.Ordinal);
            }

            return Encoding.UTF8.GetBytes(s: text);
        });
    }

    private static string Wall(int side, int ordinal = 1)
    {
        return (side > 0 ? "right" : "left") + ".wall." + ordinal.ToString(provider: CultureInfo.InvariantCulture);
    }

    /// <summary>Gives the completed first wall of a side.</summary>
    private static WorldDefense Built(int side)
    {
        return Defense(id: Wall(side: side), at: 25_000 * side, wall: true);
    }

    private static WorldDefense Defense(string id, long at, bool wall)
    {
        return new WorldDefense(id: id, contact: new WorldPoint(x: at, y: 0), completed: true, living: true,
                isWall: wall, health: 250, maximum: 250);
    }

    /// <summary>Publishes the world with these defenses beside the main building.</summary>
    private static void Build(FoundationSession session, WorldDefense[] defenses)
    {
        RunWorld world = CampSafetyTests.Root(session: session).World;
        session.TryReplaceRunWorld(candidate: world.WithDefenses(defenses: [.. world.Defenses.Where(predicate: row =>
                CampSafetyTests.Same(left: row.Id, right: RunCampSites.MainId)), .. defenses])).ShouldBeTrue();
    }

    /// <summary>
    /// Walks one body for 200 s with a stop at -10,000 or 60,000 and gives its place. The traced motion must end there
    /// too.
    /// </summary>
    private static decimal Walk(FoundationSession session, decimal from, int direction, bool hostile,
            long milliseconds = 200_000, string role = "shambler", RunInventory? inventory = null)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        var body = new RunSurvivor(id: "walker", positionSubunits: 0, facing: 1, health: 40, stamina: 100, role: role)
        {
            Hostile = hostile,
            PositionSubunitsExact = Local(at: from),
        };
        var intent = new FoundationHeldIntent(sequence: 0, direction: direction);
        decimal stop = Local(at: direction < 0 ? -10_000 : 60_000);
        decimal end = RunLocomotion.Advance(survivor: body, definitions: root.Definitions,
                inventory: inventory ?? root.Inventory, world: root.World, intent: intent, generation: 0, previous: 0,
                current: milliseconds, stopX: stop).PositionSubunitsExact;
        LocomotionMotion last = RunLocomotion.Trace(survivor: body, definitions: root.Definitions,
                inventory: inventory ?? root.Inventory, intent: intent, generation: 0, previous: 0,
                until: milliseconds, world: root.World, stopX: stop).Last();
        (last.X + last.Velocity * (last.To - last.From)).ShouldBe(expected: end);
        return end + 8000;
    }

    private static void Zombie(FoundationSession session, decimal at)
    {
        ZombieArchetypeTests.Zombie(session: session, archetype: "shambler", x: Local(at: at)).ShouldBe(
                expected: First);
    }

    private static decimal Health(FoundationSession session, string id)
    {
        return CampOrderTests.Defense(session: session, id: id).ShouldNotBeNull().Health;
    }

    private static void Wound(FoundationSession session, string id, decimal health)
    {
        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: id)["Health"] = health);
    }

    /// <summary>Adds shamblers at one place and gives their IDs.</summary>
    private static string[] Group(FoundationSession session, int count, decimal at)
    {
        return [.. Enumerable.Range(start: 0, count: count).Select(selector: _ => ZombieArchetypeTests.Zombie(
                session: session, archetype: "shambler", x: Local(at: at)))];
    }

    /// <summary>Gives the pairs of zombie and target for the root with other rows or tables.</summary>
    private static ImmutableArray<(string zombieId, string targetId)> Granted(RunPublication root,
            RunPopulation? population = null, RunWorld? world = null, RunDefinitions? definitions = null)
    {
        return ContactSlots.Grant(root: new RunPublication(snapshot: root.Snapshot, world: world ?? root.World,
                elapsedMilliseconds: root.ElapsedMilliseconds, definitions: definitions ?? root.Definitions,
                population: population ?? root.Population, inventory: root.Inventory, combat: root.Combat,
                loot: root.Loot, succession: root.Succession, camp: root.Camp, campaign: root.Campaign));
    }

    /// <summary>Adds the first zombie from the first right portal, in a regular wave when no wave is given.</summary>
    private static void Defender(FoundationSession session, decimal at, string? wave)
    {
        ZombieArchetypeTests.Zombie(session: session, archetype: "shambler", x: Local(at: at), wave: wave,
                source: "right.portal.1").ShouldBe(expected: First);
    }

    /// <summary>
    /// Gives a run with a guarded tower at 21,000, a zombie in contact with its right side and a stand-in at the other
    /// place.
    /// </summary>
    private static FoundationSession Guarded(decimal other, decimal health = 250)
    {
        FoundationSession session = Field();
        Zombie(session: session, at: 23_100);
        CampSafetyTests.Threat(session: session, id: "stand-in", x: Local(at: other));
        Build(session: session, defenses: [Defense(id: Tower, at: 21_000, wall: false) with { Health = health }]);
        CampOrderTests.EditStructure(session: session, id: Tower, edit: row =>
        {
            row["CompletedTier"] = 1;
            row["LastCompletedTier"] = 1;
        });
        return session;
    }

    private static (string structure, string attacker, decimal at)[] Attackers(FoundationSession session)
    {
        return [.. CampSafetyTests.Root(session: session).Camp.Guards.Attackers.Select(selector: pair =>
                (pair.StructureId, pair.SurvivorId, pair.At))];
    }

    private static decimal HealthOf(RunPopulation population, string id)
    {
        return population.Survivors.Single(predicate: row => CampSafetyTests.Same(left: row.Id, right: id)).Health;
    }

    /// <summary>
    /// Counts for each struck target the living zombies that still reach it and cannot strike again yet.
    /// </summary>
    private static (string targetId, int count)[] Busy(FoundationSession session)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        return [.. root.Population.Survivors.Where(predicate: row => row.Hostile && row.Health > 0
                && row.StruckId is { } id && row.AttackAvailableAt > root.ElapsedMilliseconds
                && Touches(root: root, zombie: row, id: id))
                .GroupBy(keySelector: row => row.StruckId.ShouldNotBeNull(), comparer: StringComparer.Ordinal)
                .Select(selector: group => (group.Key, group.Count()))];
    }

    /// <summary>
    /// Counts for each target the living zombies whose strike at it still keeps them from the next: it is in the air,
    /// or its interval is not over.
    /// </summary>
    private static Dictionary<string, int> Held(RunPublication root)
    {
        return root.Population.Survivors.Where(predicate: row => row.Hostile && row.Health > 0
                && row.StruckId is not null && (row.LandsAt.HasValue
                        || row.AttackAvailableAt > root.ElapsedMilliseconds))
                .GroupBy(keySelector: row => row.StruckId.ShouldNotBeNull(), comparer: StringComparer.Ordinal)
                .ToDictionary(keySelector: group => group.Key, elementSelector: group => group.Count(),
                        comparer: StringComparer.Ordinal);
    }

    /// <summary>
    /// Lists the zombies that did not strike in this step although they are ready and reach the person or the first
    /// right wall while it has a free place.
    /// </summary>
    private static string[] Idle(RunPublication root, Dictionary<string, int> held)
    {
        decimal wall = NearThreats.Box(definitions: root.Definitions, defense: RunCampSites.DefenseOf(
                world: root.World, id: Wall(side: 1)).ShouldNotBeNull()).FaceFrom(x: 40_000) - root.World.Origin.X;
        var free = new List<decimal>();
        if (held.GetValueOrDefault(key: Person) < 3)
        {
            free.Add(item: CampSafetyTests.Find(root: root, id: Person).PositionSubunitsExact);
        }

        if (held.GetValueOrDefault(key: Wall(side: 1)) < 6)
        {
            free.Add(item: wall);
        }

        return [.. root.Population.Survivors.Where(predicate: row => row.Hostile && row.Health > 0
                && row.LandsAt is null && !(row.AttackAvailableAt > root.ElapsedMilliseconds)
                && RunCombat.MeleeReach(definitions: root.Definitions, inventory: root.Inventory, survivor: row)
                        is { } reach && free.Exists(match: at => Math.Abs(value: row.PositionSubunitsExact - at)
                                <= reach)).Select(selector: row => row.Id)];
    }

    /// <summary>
    /// Gives a run with a strong wall, a person outside it and twelve zombies around them. The number of the start
    /// decides their places, types and weapons.
    /// </summary>
    private static FoundationSession Walked(int start, out Random random)
    {
        random = new Random(Seed: start);
        FoundationSession session = Field(person: 27_000 + random.Next(maxValue: 1500));
        string[] types = ["shambler", "runner", "brute", "spitter", "bloater", "armored"];
        string?[] weapons = [null, null, "IT-03", "IT-04", "IT-06"];
        for (int index = 0; index < 12; index++)
        {
            string id = ZombieArchetypeTests.Zombie(session: session, archetype: types[random.Next(
                    maxValue: types.Length)], x: Local(at: 27_000 + random.Next(maxValue: 3500)));
            if (weapons[random.Next(maxValue: weapons.Length)] is { } weapon)
            {
                _ = SurvivorsMeleeTests.Equip(session: session, id: weapon, slot: "right-hand", owner: id);
            }
        }

        Build(session: session, defenses: [Built(side: 1) with { Health = 100_000, Maximum = 100_000 }]);
        return session;
    }

    private static bool Touches(RunPublication root, RunSurvivor zombie, string id)
    {
        decimal at = zombie.PositionSubunitsExact + root.World.Origin.X;
        decimal face = RunCampSites.DefenseOf(world: root.World, id: id) is { } defense
                ? NearThreats.Box(definitions: root.Definitions, defense: defense).FaceFrom(x: at)
                : CampSafetyTests.Find(root: root, id: id).PositionSubunitsExact + root.World.Origin.X;
        return Math.Abs(value: face - at) <= 1100;
    }

    /// <summary>Gives every person and every structure its full health back.</summary>
    private static void Heal(FoundationSession session)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        RunPopulation population = root.Population;
        foreach (RunSurvivor row in root.Population.Survivors.Where(predicate: row => !row.Hostile))
        {
            population = population.Replace(previous: row, current: row with { Health = 100 });
        }

        session.Publication = RunCampPolicy.Frame(root: root, bundle: new CampBundle(camp: root.Camp,
                population: population, inventory: root.Inventory, world: root.World.WithDefenses(defenses:
                        [.. root.World.Defenses.Select(selector: row => row with
                        { Health = row.Maximum ?? row.Health })]), combat: root.Combat));
    }

    private static int[] Strikes(FoundationSession session, string[] ids)
    {
        return [.. ids.Select(selector: id => SurvivorsMeleeTests.Survivor(session: session, id: id).Strikes)];
    }

    /// <summary>Gets the strikes of the first zombie, the time of the last one and the health of the wall.</summary>
    private static (int strikes, decimal? at, decimal wall) Struck(FoundationSession session)
    {
        RunSurvivor zombie = SurvivorsMeleeTests.Survivor(session: session, id: First);
        return (zombie.Strikes, zombie.StrikeAt, Health(session: session, id: Wall(side: 1)));
    }

    /// <summary>Does everything at the present time that must not give a strike.</summary>
    private static void Repeat(FoundationSession session, int sequence)
    {
        session.Step(elapsedMilliseconds: 0);
        session.TryReplaceRunWorld(candidate: CampSafetyTests.Root(session: session).World).ShouldBeTrue();
        _ = session.Attack(controller: SurvivorsMeleeTests.Control(), sequence: sequence);
        CampOrderTests.RoundTrip(session: session);
        session.Step(elapsedMilliseconds: 0);
    }

    /// <summary>Writes the target of the first zombie into the saved run, whatever it names.</summary>
    private static void Aim(FoundationSession session, string? target)
    {
        CampOrderTests.Seed(session: session, edit: root =>
                CampaignRootTests.Row(root: root, name: "Zombies", index: 0)["TargetId"] = target);
        Record(session: session).TargetId.ShouldBe(expected: target);
    }

    /// <summary>Reads the packaged tables with other limits of strikers at one target.</summary>
    private static RunDefinitions Limits(string structure, string survivor)
    {
        return Changed(file: "combat.json", ("\"structure\": 6", "\"structure\": " + structure),
                ("\"survivor\": 3", "\"survivor\": " + survivor));
    }

    /// <summary>Gives a run with one zombie and one person that has its first choice.</summary>
    private static FoundationSession Seen(decimal zombie, decimal person)
    {
        FoundationSession session = Field(person: person);
        Zombie(session: session, at: zombie);
        session.Step(elapsedMilliseconds: 0);
        return session;
    }

    private static RunPopulation Edited(RunPublication root, string id, Func<RunSurvivor, RunSurvivor> edit)
    {
        RunSurvivor row = root.Population.Survivors.Single(predicate: item =>
                CampSafetyTests.Same(left: item.Id, right: id));
        return root.Population.Replace(previous: row, current: edit(arg: row));
    }

    /// <summary>Gives the rows as they are, from the end to the start, or with the middle first.</summary>
    private static ImmutableArray<T> Shuffled<T>(ImmutableArray<T> rows, int turn)
    {
        return turn switch
        {
            0 => rows,
            1 => [.. rows.Reverse()],
            _ => [.. rows.Skip(count: rows.Length / 2), .. rows.Take(count: rows.Length / 2)],
        };
    }

    /// <summary>Gives a moment with 300 zombies between -60,000 and 60,000 and 100 people among them.</summary>
    private static CampaignFrame Crowd()
    {
        FoundationSession session = Seen(zombie: 60_000, person: 0);
        RunPublication root = CampSafetyTests.Root(session: session);
        RunSurvivor zombie = SurvivorsMeleeTests.Survivor(session: session, id: First);
        RunSurvivor person = SurvivorsMeleeTests.Survivor(session: session, id: Person);
        RunSurvivor[] zombies = [.. Enumerable.Range(start: 1, count: 300).Select(selector: index => zombie with
        {
            Id = FormattableString.Invariant(formattable: $"zombie-{index:D6}"),
            PositionSubunitsExact = Local(at: index * 7919 % 120_000 - 60_000),
        })];
        IEnumerable<RunSurvivor> people = Enumerable.Range(start: 1, count: 100).Select(selector: index => person with
        {
            Id = RunPopulation.SurvivorId(ordinal: index),
            PositionSubunitsExact = Local(at: index * 6101 % 80_000 - 40_000),
        });
        RunCampaign campaign = root.Campaign.WithZombies(zombies: [.. zombies.Select(selector: row =>
                root.Campaign.Zombies[0] with { Id = row.Id })]);
        CampBundle settled = RunCampPolicy.Of(root: root);
        return new CampaignFrame(moment: CampaignRootTests.Moment(root: root, duration: 0, campaign: campaign,
                candidate: new CampBundle(camp: settled.Camp, population: new RunPopulation(
                        survivors: [.. people, .. zombies], leases: root.Population.Leases,
                        issuedBindings: root.Population.IssuedBindings,
                        lastControlGeneration: root.Population.LastControlGeneration), inventory: settled.Inventory,
                        world: settled.World, combat: settled.Combat)));
    }

    /// <summary>Makes the choice once more over the root with other people or another world.</summary>
    private static CampaignFrame Chosen(RunPublication root, RunPopulation? population = null, RunWorld? world = null)
    {
        CampBundle settled = RunCampPolicy.Of(root: root);
        return ZombieTargets.Choose(frame: new CampaignFrame(moment: CampaignRootTests.Moment(root: root, duration: 0,
                candidate: new CampBundle(camp: settled.Camp, population: population ?? settled.Population,
                        inventory: settled.Inventory, world: world ?? settled.World, combat: settled.Combat))));
    }

    /// <summary>Gets the survivor position of a world place.</summary>
    private static decimal Local(decimal at)
    {
        return at - 8000;
    }

    /// <summary>Tells whether a run opens the saved state after an edit of the row of the zombie.</summary>
    private static bool Loads(byte[] state, Action<JsonObject> edit)
    {
        JsonObject root = JsonNode.Parse(utf8Json: state).ShouldNotBeNull().AsObject();
        edit(obj: CampSafetyTests.Survivor(root: root, id: First));
        return Opened().TryRestoreRunSnapshot(data: Encoding.UTF8.GetBytes(s: root.ToJsonString()), error: out _);
    }

    private static void Place(FoundationSession session, string id, decimal at)
    {
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: id,
                x: Local(at: at)));
    }

    private static decimal Standing(FoundationSession session, string id = First)
    {
        return CampSafetyTests.Position(session: session, id: id) + 8000;
    }

    private static long ContactX(FoundationSession session, string id = First)
    {
        return CampSafetyTests.Root(session: session).World.Hostiles.Single(predicate: row =>
                CampSafetyTests.Same(left: row.Id, right: id)).Contact.X;
    }

    private static ZombieRecord Record(FoundationSession session, string id = First)
    {
        return CampSafetyTests.Root(session: session).Campaign.Zombies.Single(predicate: row =>
                CampSafetyTests.Same(left: row.Id, right: id));
    }

    /// <summary>Gets target, direction and stop of the committed record. The stop is a world place.</summary>
    private static (string? target, int direction, decimal? stop) Choice(FoundationSession session,
            string id = First)
    {
        ZombieRecord record = Record(session: session, id: id);
        return (record.TargetId, record.Direction, record.StopX + 8000);
    }
}
