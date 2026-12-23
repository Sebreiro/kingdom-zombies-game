using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the two sides of the camp (ARMY-01): each warrior has a side, guards its outermost wall or the refuge, and
/// moves to the other side only at a mark. The camp of these tests has its main building at 0, and positions are world
/// positions in subunits.
/// </summary>
[Trait("Tier", "1")]
public sealed class WarriorAllocationTests
{
    /// <summary>
    /// A new warrior gets its side in the first step and walks to the post of that side. It stops as soon as the post
    /// is at most 3 u away. With walls at 25 u the post stands 3 u inside the wall.
    /// </summary>
    [Theory]
    [InlineData(false, -9000)]
    [InlineData(true, -22_000)]
    public void FirstStep_NewWarrior_WalksToThePostOfItsSide(bool wall, int post)
    {
        FoundationSession session = CampRolesTests.Camp();
        if (wall)
        {
            CampRolesTests.Walls(session: session, defenses: [CampRolesTests.Wall(id: Inner, x: -25_000),
                CampRolesTests.Wall(id: CampRolesTests.RightWall, x: 25_000)]);
        }

        Warriors(session: session, places: [(Third, -2000)]);
        Root(session: session).Campaign.Warriors.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 100);
        Sides(session: session).ShouldBe(expected: [(Third, SiteSide.Left)]);
        CampRolesTests.ExpectGuarding(session: session, id: Third, target: wall ? Inner : null);
        CampSafetyTests.Intent(session: session, id: Third).ShouldBe(expected: -1);
        Post(session: session, side: SiteSide.Left).ShouldBe(expected: post);
        while (CampSafetyTests.Intent(session: session, id: Third) != 0)
        {
            CampRolesTests.Moved(session: session, id: Third, milliseconds: 100);
        }

        decimal stop = CampSafetyTests.Position(session: session, id: Third);
        stop.ShouldBeInRange(from: post + 2700, to: post + 3000);
        session.Step(elapsedMilliseconds: 1000);
        CampSafetyTests.Position(session: session, id: Third).ShouldBe(expected: stop);
        Sides(session: session).ShouldBe(expected: [(Third, SiteSide.Left)]);
    }

    /// <summary>A warrior that starts within 3 u of its post gets the side and guards at once without a walk.</summary>
    [Fact]
    public void FirstStep_WarriorAtItsPost_Stands()
    {
        FoundationSession session = CampRolesTests.Camp();
        Warriors(session: session, places: [(Third, -8000)]);
        session.Step(elapsedMilliseconds: 100);
        Sides(session: session).ShouldBe(expected: [(Third, SiteSide.Left)]);
        CampRolesTests.ExpectGuarding(session: session, id: Third, target: null);
        CampSafetyTests.Intent(session: session, id: Third).ShouldBe(expected: 0);
    }

    /// <summary>A run without an authored camp gives no sides, also with a warrior in it.</summary>
    [Fact]
    public void Allocation_RunWithoutCamp_KeepsTheEmptyCampaign()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        CampRecruitTests.Assign(session: session, role: "melee-warrior", ids: Third);
        session.Step(elapsedMilliseconds: 1000);
        CampaignMoment moment = CampaignRootTests.Moment(root: Root(session: session), duration: 1000);
        RunCampaign.Settle(moment: moment).Campaign.ShouldBeSameAs(expected: moment.Campaign);
        moment.Campaign.Warriors.ShouldBeEmpty();
    }

    /// <summary>
    /// E094: with equal sides the shorter walk decides, and with equal walks the left side. Fewer warriors on a side
    /// count more than a shorter walk. Several new warriors are taken in ID order, and the same start gives the same
    /// rows every time.
    /// </summary>
    [Fact]
    public void Phase08_E094_EqualSides_UseTheShorterWalkThenLeft()
    {
        for (int run = 0; run < 2; run++)
        {
            Allotted(places: [(Second, 0), (Third, 0), (Fourth, 0), (Fifth, 0)]).ShouldBe(expected:
            [
                (Second, SiteSide.Left), (Third, SiteSide.Right), (Fourth, SiteSide.Left), (Fifth, SiteSide.Right),
            ]);
        }

        Allotted(places: [(Third, 1)]).ShouldBe(expected: [(Third, SiteSide.Right)]);
        Allotted(places: [(Third, -1)]).ShouldBe(expected: [(Third, SiteSide.Left)]);
        Allotted(places: [(Third, 1), (Fourth, 9000), (Fifth, 9000)]).ShouldBe(expected:
                [(Third, SiteSide.Right), (Fourth, SiteSide.Left), (Fifth, SiteSide.Right)]);
    }

    private const string Second = CampRolesTests.Second;
    private const string Third = CampRolesTests.Third;
    private const string Fourth = CampRolesTests.Fourth;
    private const string Fifth = "survivor-05";
    private const string Inner = CampRolesTests.LeftWall;

    /// <summary>Gives the sides after the first step of a camp without walls with these new warriors.</summary>
    private static (string id, SiteSide side)[] Allotted((string id, int x)[] places)
    {
        FoundationSession session = CampRolesTests.Camp();
        Warriors(session: session, places: places);
        session.Step(elapsedMilliseconds: 1);
        return Sides(session: session);
    }

    /// <summary>Makes each survivor a melee warrior with a club at its place, without an activity.</summary>
    private static void Warriors(FoundationSession session, (string id, int x)[] places)
    {
        foreach ((string id, int x) in places)
        {
            _ = CampRolesTests.Warrior(session: session, id: id);
            CampReservesTests.Place(session: session, survivorId: id, x: x);
        }
    }

    private static long Post(FoundationSession session, SiteSide side)
    {
        return SideAllocation.Post(candidate: RunCampPolicy.Of(root: Root(session: session)), side: side);
    }

    private static (string id, SiteSide side)[] Sides(FoundationSession session)
    {
        return [.. Root(session: session).Campaign.Warriors.Select(selector: row => (row.SurvivorId, row.Side))];
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }
}
