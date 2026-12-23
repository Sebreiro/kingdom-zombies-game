using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Zombies;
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
