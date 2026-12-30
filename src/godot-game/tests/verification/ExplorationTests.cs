using System;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the explored ground (R20): what one living survivor has seen, the whole camp knows for good. The world
/// origin of these tests is not 0 unless a test says so, and positions are world positions in subunits.
/// </summary>
[Trait("Tier", "1")]
public sealed class ExplorationTests
{
    /// <summary>
    /// E136: a survivor sees exactly 24 u to each side, both ends included. A portal is known from this distance on,
    /// also after the survivor went back or died.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Phase08_E136_Reach_IsInclusiveAtTwentyFourUnits(bool right)
    {
        int sign = right ? 1 : -1;
        SiteSide side = right ? SiteSide.Right : SiteSide.Left;
        string id = right ? "right.portal.1" : "left.portal.1";
        FoundationSession session = CampaignRootTests.Authored();
        Move(session: session, id: Second, x: sign * 75_999);
        Next(session: session, side: side).ShouldBe(expected: (id, sign * 100_000, false));
        Move(session: session, id: Second, x: sign * 76_000);
        Next(session: session, side: side).ShouldBe(expected: (id, sign * 100_000, true));
        RunCampaign campaign = Root(session: session).Campaign;
        ExploredGround.Contains(campaign: campaign, x: sign * 99_999).ShouldBeTrue();
        ExploredGround.Contains(campaign: campaign, x: sign * 100_000).ShouldBeTrue();
        ExploredGround.Contains(campaign: campaign, x: sign * 100_000.5m).ShouldBeFalse();
        ExploredGround.Contains(campaign: campaign, x: sign * 100_001).ShouldBeFalse();
        Next(session: session, side: right ? SiteSide.Left : SiteSide.Right).ShouldNotBeNull().explored
                .ShouldBeFalse();
        CampRecruitTests.Kill(session: session, victims: Second);
        session.Step(elapsedMilliseconds: 0);
        Next(session: session, side: side).ShouldNotBeNull().explored.ShouldBeTrue();
        Move(session: session, id: Third, x: sign * 76_000);
        Move(session: session, id: Third, x: 0);
        Next(session: session, side: side).ShouldNotBeNull().explored.ShouldBeTrue();
    }

    /// <summary>
    /// E138: a new run knows nothing. Its first publication, a step or a join, gives one span around the start area
    /// and no portal, and a step of 0 ms after it keeps the campaign instance.
    /// </summary>
    [Fact]
    public void Phase08_E138_NewRun_KnowsOnlyTheStartArea()
    {
        FoundationSession session = Packaged();
        Spans(session: session).ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 100);
        RunPublication root = Root(session: session);
        decimal rightmost = root.Population.Ordinary().Max(selector: survivor => survivor.PositionSubunitsExact);
        Spans(session: session).ShouldBe(expected: [(-32_000, decimal.ToInt64(d: decimal.Floor(d: rightmost
                + 24_000)))]);
        Next(session: session, side: SiteSide.Left).ShouldBe(expected: ("left.portal.1", -100_000, false));
        Next(session: session, side: SiteSide.Right).ShouldBe(expected: ("right.portal.1", 100_000, false));
        session.Step(elapsedMilliseconds: 0);
        Root(session: session).Campaign.ShouldBeSameAs(expected: root.Campaign);
        FoundationSession joined = Packaged();
        joined.AddParticipant(bindingId: "guest", playerId: "guest", actorId: "guest", label: "guest").ShouldBeTrue();
        Spans(session: joined).ShouldBe(expected: [(-32_000, 16_000)]);
    }

    /// <summary>A run without an authored camp explores nothing and keeps its empty campaign.</summary>
    [Fact]
    public void Exploration_RunWithoutCamp_KeepsTheEmptyCampaign()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).Campaign.ShouldBeSameAs(expected: RunCampaign.Empty);
        RunCampaign.Settle(moment: CampaignRootTests.Moment(root: Root(session: session), duration: 1000)).Campaign
                .ShouldBeSameAs(expected: RunCampaign.Empty);
    }

    /// <summary>
    /// E137: spans that overlap, share an end or have neighbouring whole subunits become one. One unexplored subunit
    /// between them keeps them apart.
    /// </summary>
    [Theory]
    [InlineData(40_000, false)]
    [InlineData(48_000, false)]
    [InlineData(48_001, false)]
    [InlineData(48_002, true)]
    public void Phase08_E137_TouchingSpans_BecomeOne(int distance, bool apart)
    {
        RunCampaign campaign = Settled(root: Root(session: CampaignRootTests.Authored()),
                places: [(Second, 0), (Third, distance)]);
        Spans(campaign: campaign).ShouldBe(expected: apart
                ? [(-24_000, 24_000), (distance - 24_000, distance + 24_000)] : [(-24_000, distance + 24_000)]);
        ExploredGround.Contains(campaign: campaign, x: 24_001).ShouldBe(expected: !apart);
    }

    /// <summary>
    /// E139: names play no part. Three guests with equal and non-ASCII labels explore the same ground as three with
    /// plain ones, while one of them walks.
    /// </summary>
    [Fact]
    public void Phase08_E139_Names_NeverChangeTheSpans()
    {
        (long from, long to)[] named = Labelled(labels: ["Zoë", "Zoë", "Зоя"]);
        named.ShouldBe(expected: Labelled(labels: ["a", "b", "c"]));
        named.ShouldHaveSingleItem().from.ShouldBe(expected: -62_000);
    }

    /// <summary>
    /// E140: the spans are the same for each order of three survivors, in one moment and one after the other.
    /// </summary>
    [Fact]
    public void Phase08_E140_AnyOrder_GivesTheSameSpans()
    {
        RunPublication root = Root(session: CampaignRootTests.Authored());
        decimal[] places = [-100_000, 0, 30_000];
        int[][] orders = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];
        foreach (int[] order in orders)
        {
            (string id, decimal x)[] placed = [(Second, places[order[0]]), (Third, places[order[1]]),
                (Fourth, places[order[2]])];
            RunCampaign later = root.Campaign;
            foreach ((string id, decimal x) place in placed)
            {
                later = Settled(root: root, places: [place], campaign: later);
            }

            foreach (RunCampaign campaign in new[] { Settled(root: root, places: placed), later })
            {
                Spans(campaign: campaign).ShouldBe(expected: [(-124_000, -76_000), (-24_000, 54_000)]);
            }
        }
    }

    /// <summary>
    /// E141: a fractional place counts only whole subunits that are really in reach. The spans end at the map edges,
    /// and a place out of sight of the map explores nothing.
    /// </summary>
    [Fact]
    public void Phase08_E141_FractionalPosition_RoundsInward()
    {
        RunPublication root = Root(session: CampaignRootTests.Authored());
        foreach ((decimal x, long from, long to) in new (decimal, long, long)[]
        {
            (0, -24_000, 24_000), (0.4m, -23_999, 24_000), (-0.4m, -24_000, 23_999), (0.6m, -23_999, 24_000),
            (-310_000, -320_000, -286_000), (310_000, 286_000, 320_000), (344_000, 320_000, 320_000),
        })
        {
            Spans(campaign: Settled(root: root, places: [(Second, x)])).ShouldBe(expected: [(from, to)]);
        }

        Settled(root: root, places: [(Second, 344_001)]).ShouldBeSameAs(expected: root.Campaign);
    }

    /// <summary>
    /// E142: a moment that shows nothing new keeps the campaign instance, also after a restore, and the restored spans
    /// have the same bytes.
    /// </summary>
    [Fact]
    public void Phase08_E142_NothingNew_KeepsTheInstance()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Move(session: session, id: Second, x: 100_000.4m);
        RunPublication root = Root(session: session);
        Spans(session: session).ShouldBe(expected: [(-24_000, 24_000), (76_001, 124_000)]);
        RunCampaign.Settle(moment: CampaignRootTests.Moment(root: root, duration: 0)).Campaign.ShouldBeSameAs(
                expected: root.Campaign);
        RunCampaign.Settle(moment: CampaignRootTests.Moment(root: root, duration: 1000)).Campaign.ShouldBeSameAs(
                expected: root.Campaign);
        session.Step(elapsedMilliseconds: 0);
        Root(session: session).Campaign.ShouldBeSameAs(expected: root.Campaign);
        FoundationSession restored = CampSeamTests.Load(data: session.CaptureRunSnapshot());
        restored.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
        RunCampaign kept = Root(session: restored).Campaign;
        Spans(campaign: kept).ShouldBe(expected: Spans(campaign: root.Campaign));
        restored.Step(elapsedMilliseconds: 0);
        Root(session: restored).Campaign.ShouldBeSameAs(expected: kept);
    }

    /// <summary>
    /// E143: a survivor with a player and one without explore both sides in one step. A dead survivor, a zombie, a
    /// stand-in, an animal and a tower far out explore nothing. The dead one was at -6 u when it still lived.
    /// </summary>
    [Fact]
    public void Phase08_E143_SeveralSurvivors_ShareOneStep()
    {
        FoundationSession session = CampaignRootTests.Authored();
        CampRecruitTests.KillAlone(session: session, victim: Third);
        SurvivorsMeleeTests.Enemy(session: session, id: "zombie-000001", x: 0);
        CampOrderTests.AddDefense(session: session, defense: new WorldDefense(id: "right.tower.3",
                contact: new WorldPoint(x: 151_000, y: 0), completed: true, living: true, isWall: false));
        CampOrderTests.Seed(session: session, edit: root =>
        {
            Put(root: root, id: SurvivorsMeleeTests.Owner, x: -260_000);
            Put(root: root, id: Second, x: 260_000);
            Put(root: root, id: Third, x: 200_000);
            Put(root: root, id: "enemy", x: -200_000);
            Put(root: root, id: "zombie-000001", x: -170_000);
            CampRecruitTests.Row(root: root, id: "zombie-000001")["Role"] = "shambler";
        });
        session.Population.Leased(survivorId: SurvivorsMeleeTests.Owner).ShouldBeTrue();
        session.Population.Leased(survivorId: Second).ShouldBeFalse();
        session.Step(elapsedMilliseconds: 0);
        Root(session: session).Camp.Resources.Animals.ShouldContain(elementPredicate: animal =>
                animal.X > -140_000 && animal.X < -120_000);
        Spans(session: session).ShouldBe(expected: [(-284_000, -236_000), (-30_000, 24_000), (236_000, 284_000)]);
    }

    /// <summary>One long step explores the whole way of a walk, as many short ones do.</summary>
    [Fact]
    public void Walk_LongStep_ExploresTheWholeWay()
    {
        FoundationSession once = CampSafetyTests.Small(count: 1);
        FoundationSession often = CampSafetyTests.Small(count: 1);
        foreach (FoundationSession session in new[] { once, often })
        {
            session.TryAcceptMotion(controller: CampSafetyTests.Control(), sequence: 1,
                    input: new LocomotionInput(left: true)).accepted.ShouldBeTrue();
        }

        once.Step(elapsedMilliseconds: 24_000);
        for (int step = 0; step < 96; step++)
        {
            often.Step(elapsedMilliseconds: 250);
        }

        Spans(session: once).ShouldBe(expected: [(-104_000, 16_000)]);
        Spans(session: often).ShouldBe(expected: Spans(session: once));
    }

    /// <summary>
    /// A player without a survivor explores nothing, wherever its dead survivor lies and whoever it watches. All other
    /// survivors have a player and stand still. The club of the enemy pushed one of them 0.4 u to the left before.
    /// </summary>
    [Fact]
    public void Spectator_FollowingAnybody_ExploresNothing()
    {
        FoundationSession session = CampSafetyTests.Small(count: 4);
        foreach (string guest in new[] { "a", "b", "c" })
        {
            _ = SurvivorsDeathTests.Join(session: session, binding: guest);
        }

        CampRecruitTests.Kill(session: session);
        CampOrderTests.Seed(session: session, edit: root => Put(root: root, id: SurvivorsMeleeTests.Owner,
                x: 150_000));
        session.Step(elapsedMilliseconds: 1000);
        SuccessionView view = session.ReadSuccession(bindingId: "local").ShouldNotBeNull();
        _ = session.RequestRespawns(requests: [new SuccessionRequest(sessionId: "safety", bindingId: "local",
                deathGeneration: view.DeathGeneration.GetValueOrDefault(), sequence: 1)]);
        view = session.ReadSuccession(bindingId: "local").ShouldNotBeNull();
        view.Status.ShouldBe(expected: SuccessionStatus.Waiting);
        view.Teammates.Length.ShouldBe(expected: 3);
        RunCampaign watched = Root(session: session).Campaign;
        session.Step(elapsedMilliseconds: 10_000);
        Root(session: session).Campaign.ShouldBeSameAs(expected: watched);
        Spans(campaign: watched).ShouldBe(expected: [(-32_400, 16_000)]);
    }

    /// <summary>
    /// The next portal of a side is the nearest one that lives. It changes only on the side of the fallen portal, and
    /// without a living portal there is none. A territory row that is closed does not make a living portal fall.
    /// </summary>
    [Theory]
    [InlineData(0, "left.portal.1", -100_000)]
    [InlineData(1, "left.portal.2", -190_000)]
    [InlineData(2, "left.portal.3", -280_000)]
    [InlineData(3, null, 0)]
    public void NextPortal_EachStage_FollowsTheNearestLiving(int destroyed, string? id, int x)
    {
        string[] portals = ["left.portal.1", "left.portal.2", "left.portal.3"];
        FoundationSession session = CampaignRootTests.Authored(destroyed: portals.Take(count: destroyed));
        Next(session: session, side: SiteSide.Left).ShouldBe(expected: id is null ? null : (id, x, false));
        Next(session: session, side: SiteSide.Right).ShouldBe(expected: ("right.portal.1", 100_000, false));
        Next(session: session, side: SiteSide.Center).ShouldBeNull();
        CampOrderTests.Seed(session: session, edit: root => CampSeamTests.Rows(root: root, section: "Territory",
                name: "Portals")[3].ShouldNotBeNull()["Active"] = false);
        Next(session: session, side: SiteSide.Right).ShouldBe(expected: ("right.portal.1", 100_000, false));
        if (id is not null)
        {
            Move(session: session, id: Second, x: x + 24_000);
            Next(session: session, side: SiteSide.Left).ShouldBe(expected: (id, x, true));
        }
    }

    private const string Second = "survivor-02";
    private const string Third = "survivor-03";
    private const string Fourth = "survivor-04";

    /// <summary>Starts a run as the game does, with the packaged tables and the world origin at 0.</summary>
    private static FoundationSession Packaged()
    {
        return FoundationSession.CreateFromResources(sessionId: "world", playerId: "host", actorId: "actor",
                secret: "world", read: SurvivorsLoadTests.Resource);
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    /// <summary>Puts a survivor at a place and settles there with a step of 0 ms, so nobody walks.</summary>
    private static void Move(FoundationSession session, string id, decimal x)
    {
        CampOrderTests.Seed(session: session, edit: root => Put(root: root, id: id, x: x));
        session.Step(elapsedMilliseconds: 0);
    }

    /// <summary>
    /// Settles a command after which only the given survivors live, each at its place. The world and the campaign are
    /// those of the root unless another campaign is given.
    /// </summary>
    private static RunCampaign Settled(RunPublication root, (string id, decimal x)[] places,
            RunCampaign? campaign = null)
    {
        RunPopulation population = root.Population;
        foreach (RunSurvivor survivor in root.Population.Ordinary())
        {
            decimal[] place = [.. places.Where(predicate: row => CampSafetyTests.Same(left: row.id,
                    right: survivor.Id)).Select(selector: row => row.x - root.World.Origin.X)];
            population = population.Replace(previous: survivor, current: place.Length == 0
                    ? survivor with { Health = 0 } : survivor with { PositionSubunitsExact = place[0] });
        }

        return RunCampaign.Settle(moment: CampaignRootTests.Moment(root: root, duration: 0, candidate: new CampBundle(
                camp: root.Camp, population: population, inventory: root.Inventory, world: root.World,
                combat: root.Combat), campaign: campaign)).Campaign;
    }

    /// <summary>Lets three guests join with these labels and the first one walk 30 u to the left.</summary>
    private static (long from, long to)[] Labelled(string[] labels)
    {
        FoundationSession session = Packaged();
        for (int index = 0; index < labels.Length; index++)
        {
            string binding = FormattableString.Invariant(formattable: $"guest-{index}");
            session.AddParticipant(bindingId: binding, playerId: binding, actorId: binding, label: labels[index])
                    .ShouldBeTrue();
            session.MarkReady(bindingId: binding).ShouldBeTrue();
        }

        long generation = session.Population.FindLease(bindingId: "guest-0").ShouldNotBeNull().Generation;
        session.TryAcceptMotion(controller: new ItemActionController(sessionId: "world", bindingId: "guest-0",
                generation: generation), sequence: 1, input: new LocomotionInput(left: true)).accepted.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 10_000);
        return Spans(session: session);
    }

    /// <summary>Writes the world position of one survivor or zombie into a snapshot.</summary>
    private static void Put(JsonObject root, string id, decimal x)
    {
        CampRecruitTests.Row(root: root, id: id)["Position"] = x - root["World"].ShouldNotBeNull()["Origin"]
                .ShouldNotBeNull()["X"].ShouldNotBeNull().GetValue<long>();
    }

    private static (long from, long to)[] Spans(FoundationSession session)
    {
        return Spans(campaign: Root(session: session).Campaign);
    }

    private static (long from, long to)[] Spans(RunCampaign campaign)
    {
        return [.. campaign.Explored.Select(selector: span => (span.From, span.To))];
    }

    private static (string id, long x, bool explored)? Next(FoundationSession session, SiteSide side)
    {
        RunPublication root = Root(session: session);
        return KnownPortals.Next(campaign: root.Campaign, territory: root.Camp.Territory, side: side) is { } portal
                ? (portal.Id, portal.X, portal.Explored) : null;
    }
}
