using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;
using static KingdomZombies.Verification.Tests.CampNights;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Checks the places of the camp and of the jobs in a building (specification 17.9, Places and Jobs). The counts of
/// the start, the limit of a purchase and the reason order are in <see cref="CampPopulationTests"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampPlacesTests
{
    /// <summary>The places of the main building and the barracks add up. A sawmill and a workshop add none.</summary>
    [Theory]
    [InlineData(1, 0, 6)]
    [InlineData(2, 0, 8)]
    [InlineData(3, 0, 10)]
    [InlineData(1, 1, 16)]
    [InlineData(2, 1, 18)]
    [InlineData(2, 2, 28)]
    [InlineData(3, 1, 20)]
    [InlineData(3, 2, 30)]
    [InlineData(3, 3, 40)]
    public void Places_OfMainAndBarracks_AddUp(int main, int barracks, int places)
    {
        FoundationSession session = Camp();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: main);
        if (barracks > 0)
        {
            _ = CampCrew.Building(session: session, kind: SiteKind.Barracks, tier: barracks);
        }

        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        _ = CampCrew.Building(session: session, kind: SiteKind.Workshop);
        Counts(session: session).ShouldBe(expected: (6, places));
        JsonElement header = CampProjections.CampView(root: CampSafetyTests.Root(session: session),
                actor: SurvivorsMeleeTests.Survivor(session: session), generation: 1).header;
        header.GetProperty(propertyName: "Population").GetInt32().ShouldBe(expected: 6);
        header.GetProperty(propertyName: "PopulationCap").GetInt32().ShouldBe(expected: places);
    }

    /// <summary>
    /// A camp that is full refuses a recruit. A paid barracks changes nothing while it is a frame. When the workers
    /// have finished it, the same purchase is accepted, and the new survivor has no job.
    /// </summary>
    [Fact]
    public void Recruit_FullCamp_IsAcceptedAfterWorkersFinishedABarracks()
    {
        FoundationSession session = Camp();
        CampCrew.Workers(session: session);
        CampReservesTests.Place(session: session, survivorId: Owner, x: -3800);
        CampRepairTests.Purse(session: session, amount: 72);
        CampRepairTests.Buy(session: session, sequence: 1, kind: "camp-build", site: Barracks, price: 60).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        long sequence = 1;
        for (; CampOrderTests.Structure(session: session, id: Barracks).Order is not null; sequence++)
        {
            sequence.ShouldBeLessThan(expected: 60);
            Counts(session: session).ShouldBe(expected: (6, 6));
            CampRecruitTests.Recruit(session: session, sequence: sequence + 1).ShouldBe(
                    expected: (CampActionStatus.PopulationLimit, false));
            CampPaymentTests.Carried(session: session).ShouldBe(expected: 12);
            CampHuntTests.Stepped(session: session);
        }

        Counts(session: session).ShouldBe(expected: (6, 16));
        CampRecruitTests.Recruit(session: session, sequence: sequence + 1).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        Counts(session: session).ShouldBe(expected: (7, 16));
        SurvivorsMeleeTests.Survivor(session: session, id: "survivor-07").Role.ShouldBe(expected: "unassigned");
    }

    /// <summary>
    /// A sawmill has jobs for two, four and six people. The next one is refused with JobFull, which costs nothing and
    /// changes nothing, and the list of the camp page says the same before the click.
    /// </summary>
    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(3, 6)]
    public void SawmillJob_AtTheLimitOfTheLevel_IsFull(int tier, int limit)
    {
        FoundationSession session = Camp();
        CampRecruitTests.Grow(session: session, count: 4, role: "unassigned");
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: tier);
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill, tier: tier);
        _ = CampRecruitTests.Fund(session: session, amount: 100);
        for (int index = 0; index < limit; index++)
        {
            Assign(session: session, sequence: index + 1, id: RunPopulation.SurvivorId(ordinal: index + 2),
                    role: "lumberjack", price: 10).ShouldBe(expected: CampActionStatus.Accepted);
        }

        ExpectFull(session: session, sequence: limit + 1, id: "survivor-10", role: "lumberjack", price: 10);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 100 - 10 * limit);
    }

    /// <summary>A workshop has work for one workshop master, and without a workshop the job is full at once.</summary>
    [Fact]
    public void WorkshopJob_TakesOneMaster()
    {
        FoundationSession session = Camp();
        _ = CampRecruitTests.Fund(session: session, amount: 24);
        ExpectFull(session: session, sequence: 1, id: Second, role: "workshop-master", price: 12);
        _ = CampCrew.Building(session: session, kind: SiteKind.Workshop);
        Assign(session: session, sequence: 2, id: Second, role: "workshop-master", price: 12).ShouldBe(
                expected: CampActionStatus.Accepted);
        ExpectFull(session: session, sequence: 3, id: Third, role: "workshop-master", price: 12);
    }

    /// <summary>
    /// While a sawmill is upgraded it has the jobs of its old level. The new jobs come with the finished level.
    /// </summary>
    [Fact]
    public void SawmillJob_DuringAnUpgrade_HasTheLimitOfTheOldLevel()
    {
        FoundationSession session = Camp();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 2);
        CampRepairTests.Seat(session: session, id: Sawmill, tier: 1, last: 1, order: CampOrderTests.OrderJson(
                kind: SiteOrderKind.Upgrade, tier: 2, paid: 100, total: 60, done: 59), body: CampRepairTests.Body(
                        id: Sawmill, x: 13_100, completed: true, living: true, health: 250, maximum: 250));
        CampRecruitTests.Assign(session: session, role: "lumberjack", ids: [Second, Third]);
        _ = CampRecruitTests.Fund(session: session, amount: 10);
        ExpectFull(session: session, sequence: 1, id: Fourth, role: "lumberjack", price: 10);
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill, tier: 2);
        Assign(session: session, sequence: 2, id: Fourth, role: "lumberjack", price: 10).ShouldBe(
                expected: CampActionStatus.Accepted);
    }

    /// <summary>
    /// When the sawmill falls, its lumberjacks keep their job, because nobody loses a job by itself. Nobody new gets
    /// the job until the sawmill stands again and has a place.
    /// </summary>
    [Fact]
    public void SawmillJob_SawmillFalls_HoldersKeepTheJobAndNobodyNewGetsIt()
    {
        FoundationSession session = Camp();
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 2);
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill, tier: 2);
        CampRecruitTests.Assign(session: session, role: "lumberjack", ids: [Second, Third]);
        _ = CampRecruitTests.Fund(session: session, amount: 10);
        CampRepairTests.Destroyed(session: session, id: Sawmill, lastTier: 2);
        CampHuntTests.Stepped(session: session);
        foreach (string id in (string[])[Second, Third])
        {
            SurvivorsMeleeTests.Survivor(session: session, id: id).Role.ShouldBe(expected: "lumberjack",
                    customMessage: id);
        }

        ExpectFull(session: session, sequence: 1, id: Fourth, role: "lumberjack", price: 10);
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        ExpectFull(session: session, sequence: 2, id: Fourth, role: "lumberjack", price: 10);
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill, tier: 2);
        Assign(session: session, sequence: 3, id: Fourth, role: "lumberjack", price: 10).ShouldBe(
                expected: CampActionStatus.Accepted);
    }

    /// <summary>A lumberjack that a player controls keeps its job, so it still takes a place of the sawmill.</summary>
    [Fact]
    public void SawmillJob_ControlledLumberjack_StillTakesItsPlace()
    {
        FoundationSession session = Camp();
        _ = CampCrew.Building(session: session, kind: SiteKind.Sawmill);
        CampRecruitTests.Assign(session: session, role: "lumberjack", ids: [Owner, Second]);
        _ = CampRecruitTests.Fund(session: session, amount: 10);
        ExpectFull(session: session, sequence: 1, id: Third, role: "lumberjack", price: 10);
    }

    private const string Sawmill = "right.sawmill.1";

    private static CampActionStatus Assign(FoundationSession session, long sequence, string id, string role,
            int price)
    {
        (CampActionStatus status, bool replayed) = CampRoleChangeTests.Role(session: session, sequence: sequence,
                survivor: id, role: role, price: price);
        replayed.ShouldBeFalse();
        return status;
    }

    /// <summary>
    /// Expects that the job is full for the survivor: the row says so, the click gets the same answer, and the run
    /// stays the same with all its money.
    /// </summary>
    private static void ExpectFull(FoundationSession session, long sequence, string id, string role, int price)
    {
        RunPublication before = CampSafetyTests.Root(session: session);
        CampActionEligibility row = RunCampActions.Eligibilities(root: before, actor: SurvivorsMeleeTests.Survivor(
                session: session)).Single(predicate: item => CampSafetyTests.Same(left: item.Kind, right: "camp-role")
                        && CampSafetyTests.Same(left: item.TargetId, right: CampEconomyActions.RoleTarget(
                                survivorId: id, roleId: role)));
        (row.Status, row.Price).ShouldBe(expected: (CampActionStatus.JobFull, price));
        Assign(session: session, sequence: sequence, id: id, role: role, price: price).ShouldBe(
                expected: CampActionStatus.JobFull);
        CampSafetyTests.Root(session: session).ShouldBeSameAs(expected: before);
    }

    private static (int population, int places) Counts(FoundationSession session)
    {
        CampPeopleLimits counts = RunCampPeople.Counts(root: CampSafetyTests.Root(session: session));
        return (counts.Population, counts.PopulationCap);
    }
}
