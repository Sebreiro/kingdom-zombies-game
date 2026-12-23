using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Discovery;
using KingdomZombies.Core.Session;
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

    private const string Second = "survivor-02";
    private const string Third = "survivor-03";

    /// <summary>Starts a run as the game does, with the packaged tables and the world origin at 0.</summary>
    private static FoundationSession Packaged()
    {
        return FoundationSession.CreateFromResources(sessionId: "world", playerId: "host", actorId: "actor",
                read: SurvivorsLoadTests.Resource);
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    /// <summary>Puts a survivor at a place and settles there with a step of 0 ms, so nobody walks.</summary>
    private static void Move(FoundationSession session, string id, decimal x)
    {
        CampOrderTests.Seed(session: session, edit: root => CampRecruitTests.Row(root: root, id: id)["Position"] =
                JsonValue.Create(value: x - Root(session: session).World.Origin.X));
        session.Step(elapsedMilliseconds: 0);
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
