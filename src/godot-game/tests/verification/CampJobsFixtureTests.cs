using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Actions;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Network;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Verifies the shared set-up of the camp tests: the DEBUG camp of 40 people (camp-jobs), which the job list tests
/// and scenarios start from, and the helpers of <see cref="CampCrew"/>.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampJobsFixtureTests
{
    /// <summary>The main building and the barracks on their last level hold the 40 people of the camp.</summary>
    [Fact]
    public void CampJobs_Start_HasFortyPeopleOnFortyPlaces()
    {
        RunPublication root = CampRecruitTests.Root(session: Camp());
        RunCampPeople.Counts(root: root).ShouldBe(expected: new CampPeopleLimits(population: 40, populationCap: 40));
        Standing(root: root).ShouldBe(expected: [(SiteKind.Main, 3), (SiteKind.Barracks, 3), (SiteKind.Sawmill, 1),
            (SiteKind.Workshop, 1)]);
        root.Camp.People.NextRecruitOrdinal.ShouldBe(expected: 41);
    }

    /// <summary>The two jobs of the buildings are full, and every other job takes one more.</summary>
    [Fact]
    public void CampJobs_Start_OnlyTheBuildingJobsAreFull()
    {
        RunPublication root = CampRecruitTests.Root(session: Camp());
        root.Definitions.Camp.Jobs.Roles.Where(predicate: role => CampJobLimits.Vacancy(root: root, role: role)
                == CampActionStatus.JobFull).Select(selector: role => role.Id)
                .ShouldBe(expected: ["lumberjack", "workshop-master"], ignoreOrder: true);
        root.Population.Ordinary().GroupBy(keySelector: row => row.Role, comparer: StringComparer.Ordinal)
                .Select(selector: group => (group.Key, group.Count())).ShouldBe(expected: [("unassigned", 27),
                    ("lumberjack", 2), ("workshop-master", 1), ("worker", 4), ("gatherer", 6)], ignoreOrder: true);
    }

    /// <summary>Every holder of a job with a tool carries it, and the tools came out of the start stash.</summary>
    [Fact]
    public void CampJobs_Start_ToolsCameFromTheStash()
    {
        RunPublication root = CampRecruitTests.Root(session: Camp());
        root.Population.Ordinary().ShouldAllBe(elementPredicate: row => RoleEssentials.Equipped(
                inventory: root.Inventory, definitions: root.Definitions, survivor: row));
        Stocks(inventory: root.Inventory).ShouldBe(expected: (6, 8));
        root.Inventory.Items.Count(predicate: item => item.DefinitionId is "IT-25").ShouldBe(expected: 10);
        root.Inventory.Items.Count(predicate: item => item.DefinitionId is "IT-26").ShouldBe(expected: 10);
    }

    /// <summary>The first survivors have no job, so the local player and three guests take nobody from a job.</summary>
    [Fact]
    public void CampJobs_PlayersAndGuests_TakeSurvivorsWithoutAJob()
    {
        FoundationSession session = Camp();
        foreach (string binding in (string[])["second", "third", "fourth"])
        {
            _ = SurvivorsDeathTests.Join(session: session, binding: binding);
        }

        session.Population.Leases.Select(selector: lease => SurvivorsMeleeTests.Survivor(session: session,
                id: lease.SurvivorId).Role).ShouldBe(expected: Enumerable.Repeat(element: "unassigned", count: 4));
    }

    /// <summary>The camp works: on the first day its two lumberjacks walk to the sawmill and go inside.</summary>
    [Fact]
    public void CampJobs_FirstDay_LumberjacksGoInside()
    {
        FoundationSession session = Camp();
        for (int step = 0; step < 30 && Inside(session: session) < 2; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        Inside(session: session).ShouldBe(expected: 2);
    }

    /// <summary>A guest accepts the public world of the camp, and its saved run comes back byte for byte.</summary>
    [Fact]
    public void CampJobs_PublicWorldAndSave_AreValid()
    {
        FoundationSession session = Camp();
        FoundationProtocol.ValidateWorld(body: session.ReadRunPublic().ShouldNotBeNull().world).ShouldBeTrue();
        byte[] data = session.CaptureRunSnapshot();
        FoundationSession restored = Camp();
        restored.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        restored.CaptureRunSnapshot().ShouldBe(expected: data);
    }

    /// <summary>The workers of the helper hold one hammer each, and the stash has that many less.</summary>
    [Fact]
    public void Crew_Workers_HoldHammersFromTheStash()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampCrew.Workers(session: session);
        CampCrew.Workers(session: session);
        foreach (string id in CampOrderTests.Crew)
        {
            SurvivorsMeleeTests.Survivor(session: session, id: id).Role.ShouldBe(expected: "worker");
            session.Inventory.CarriedBy(survivorId: id).Count(predicate: item => item.DefinitionId is "IT-25")
                    .ShouldBe(expected: 1);
        }

        Stocks(inventory: session.Inventory).ShouldBe(expected: (7, 10));
    }

    /// <summary>With one set-up line a paid frame gets three workers and rises.</summary>
    [Fact]
    public void Crew_Workers_BuildAPaidFrame()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampCrew.Workers(session: session);
        CampRepairTests.Seat(session: session, id: CampOrderTests.Wall, tier: 0, last: 0,
                order: CampOrderTests.OrderJson(kind: SiteOrderKind.Construction, tier: 1, paid: 20, total: 20,
                        done: 0), body: CampRepairTests.Body(id: CampOrderTests.Wall, x: -25_000, completed: false,
                                living: true, health: 62.5m, maximum: 250));
        for (int step = 0; step < 60 && CampOrderTests.Defense(session: session, id: CampOrderTests.Wall)
                is { Completed: false }; step++)
        {
            session.Step(elapsedMilliseconds: 1000);
        }

        CampOrderTests.Defense(session: session, id: CampOrderTests.Wall).ShouldNotBeNull().Completed.ShouldBeTrue();
    }

    /// <summary>A barracks of the helper gives its places, and a sawmill lets lumberjacks in.</summary>
    [Fact]
    public void Crew_Building_StandsAndCounts()
    {
        FoundationSession session = CampSafetyTests.Camp();
        CampCrew.Building(session: session, kind: SiteKind.Barracks).ShouldBe(expected: "left.barracks.1");
        RunCampPeople.Counts(root: CampRecruitTests.Root(session: session)).PopulationCap.ShouldBe(expected: 16);
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 2);
        CampCrew.Building(session: session, kind: SiteKind.Sawmill, tier: 2).ShouldBe(expected: "right.sawmill.1");
        RunPublication root = CampRecruitTests.Root(session: session);
        CampJobLimits.Vacancy(root: root, role: root.Definitions.Camp.Jobs.Roles.Single(predicate: role =>
                role.Id is "lumberjack")).ShouldBe(expected: CampActionStatus.Accepted);
        Standing(root: root).ShouldBe(expected: [(SiteKind.Main, 2), (SiteKind.Barracks, 1), (SiteKind.Sawmill, 2)]);
    }

    /// <summary>
    /// The helper makes no camp that the game cannot have: a level that needs a higher main building is refused, and
    /// the run stays as it is.
    /// </summary>
    [Fact]
    public void Crew_Building_NeedsTheMainBuildingOfItsLevel()
    {
        FoundationSession session = CampSafetyTests.Camp();
        RunPublication before = CampRecruitTests.Root(session: session);
        _ = Should.Throw<ShouldAssertException>(actual: () => CampCrew.Building(session: session,
                kind: SiteKind.Sawmill, tier: 2));
        CampRecruitTests.Root(session: session).ShouldBeSameAs(expected: before);
    }

    internal static FoundationSession Camp()
    {
        return FoundationSession.CreateFromResources(sessionId: "camp", playerId: "host", actorId: "actor",
                secret: "camp", read: SurvivorsLoadTests.Resource, fixture: CampJobsFixture.Mode);
    }

    /// <summary>Lists the finished buildings with their level, in the order of the kinds.</summary>
    private static IEnumerable<(SiteKind kind, int tier)> Standing(RunPublication root)
    {
        return CampSiteRecords.Rows(root: root).Where(predicate: row => row.State == SiteState.Completed)
                .OrderBy(keySelector: row => row.Kind).Select(selector: row => (row.Kind, row.Tier));
    }

    /// <summary>Counts the hammers and the axes in the stash.</summary>
    private static (int hammers, int axes) Stocks(RunInventory inventory)
    {
        return (RunStash.StashQuantity(inventory: inventory, definitionId: "IT-25"),
                RunStash.StashQuantity(inventory: inventory, definitionId: "IT-26"));
    }

    private static int Inside(FoundationSession session)
    {
        return session.Population.Survivors.Count(predicate: (RunSurvivor row) => row.InsideId is "right.sawmill.1");
    }
}
