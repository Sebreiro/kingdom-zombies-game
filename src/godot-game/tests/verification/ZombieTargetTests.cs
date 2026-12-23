using System;
using System.Globalization;
using System.Linq;
using System.Text;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Zombies;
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
/// wall. All places are world places. The origin of the world is at 8,000, so a wrong coordinate shows.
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

    /// <summary>A dead zombie keeps its record without a target, and a retreating one keeps its own way.</summary>
    [Fact]
    public void Choice_DeadOrRetreating_IsNotMade()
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
        frame.Campaign.Zombies[1].ShouldBeSameAs(expected: root.Campaign.Zombies[1]);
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

    private const string First = "zombie-000001";
    private const string Person = "survivor-01";

    /// <summary>Gives an authored run whose only survivor stands at the place under the control of the host.</summary>
    private static FoundationSession Field(decimal person = -30_000)
    {
        FoundationSession session = Opened();
        Place(session: session, id: Person, at: person);
        return session;
    }

    private static FoundationSession Opened()
    {
        return new FoundationSession(sessionId: "combat", playerId: "host", actorId: "actor",
                world: CampOrderTests.Shifted(contactX: 0), definitions: CampSafetyTests.Small(count: 1).Definitions,
                authoredCamp: true);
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
        return RunDefinitions.Load(read: (path, limit) =>
        {
            byte[] table = SurvivorsLoadTests.Resource(path: path, limit: limit);
            return path.EndsWith(value: "map-sites.json", comparisonType: StringComparison.Ordinal)
                    ? Encoding.UTF8.GetBytes(s: Encoding.UTF8.GetString(bytes: table).Replace(
                            oldValue: "\"factionBlocker\": " + before, newValue: "\"factionBlocker\": " + after,
                            comparisonType: StringComparison.Ordinal)) : table;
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
