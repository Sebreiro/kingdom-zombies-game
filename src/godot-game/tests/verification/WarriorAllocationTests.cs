using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Population;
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

    /// <summary>
    /// E095: when the outer wall falls, the post is at the inner wall in the same publication, and at the refuge when
    /// that one falls too. The wall that builders finish moves the post out again while the warrior still walks. The
    /// warrior keeps its side and never walks faster than its walk speed.
    /// </summary>
    [Fact]
    public void Phase08_E095_WallLostAndRebuilt_MovesThePostAtOnce()
    {
        FoundationSession session = CampRolesTests.Camp();
        CampRepairTests.Completed(session: session, id: Inner, tier: 1);
        CampRepairTests.Completed(session: session, id: Outer, tier: 1);
        Warriors(session: session, places: [(Third, -60_000)]);
        Rows(session: session, sides: [(Third, SiteSide.Left)]);
        Posted(session: session, wall: Outer, post: -72_000, intent: -1);
        Fall(session: session, id: Outer);
        Posted(session: session, wall: Inner, post: -22_000, intent: 1);
        Fall(session: session, id: Inner);
        Posted(session: session, wall: null, post: -9000, intent: 1);
        CampRepairTests.Seat(session: session, id: Outer, tier: 0, last: 1, order: CampOrderTests.OrderJson(
                kind: SiteOrderKind.Rebuild, tier: 1, paid: 20, total: 20, done: 18.5m), body: CampRepairTests.Body(
                        id: Outer, x: -75_000, completed: false, living: true, health: 62.5m, maximum: 250));
        CampRepairTests.Worker(session: session, survivorId: Second, kind: CampActivityKind.Building, targetId: Outer,
                x: -72_500);
        Posted(session: session, wall: null, post: -9000, intent: 1);
        CampOrderTests.Structure(session: session, id: Outer).CompletedTier.ShouldBe(expected: 0);
        Posted(session: session, wall: Outer, post: -72_000, intent: -1);
        CampOrderTests.Structure(session: session, id: Outer).CompletedTier.ShouldBe(expected: 1);
    }

    /// <summary>
    /// E096: without a wall the post is 9 u from the main building on each side and names no wall. A finished tower and
    /// an unfinished wall make no post. A camp without warriors keeps its campaign instance.
    /// </summary>
    [Fact]
    public void Phase08_E096_NoWallOrNoWarrior_UsesTheRefugeOrNothing()
    {
        FoundationSession session = CampRolesTests.Camp();
        CampRolesTests.Walls(session: session, defenses:
        [
            CampRolesTests.Wall(id: "left.tower.1", x: -21_000, isWall: false),
            CampRolesTests.Wall(id: "right.tower.1", x: 21_000, isWall: false),
            CampRolesTests.Wall(id: Inner, x: -25_000, completed: false),
        ]);
        RunPublication root = Root(session: session);
        foreach ((SiteSide side, long x) in new[] { (SiteSide.Left, -9000L), (SiteSide.Right, 9000L) })
        {
            RoleDuty.GuardPost(sites: root.Camp.Sites, world: root.World, side: side).ShouldBe(
                    expected: new WarriorPost(id: null, x: x));
            Post(session: session, side: side).ShouldBe(expected: x);
        }

        root.Campaign.Warriors.ShouldBeEmpty();
        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).Campaign.ShouldBeSameAs(expected: root.Campaign);
        Warriors(session: session, places: [(Third, 0)]);
        session.Step(elapsedMilliseconds: 1000);
        CampRolesTests.ExpectGuarding(session: session, id: Third, target: null);
    }

    /// <summary>
    /// E097: a mark never moves a warrior under player control, in a fight or on a squad order. Among the free ones the
    /// shortest walk to the other post goes first, then the lower ID. With nobody free the mark still counts.
    /// </summary>
    [Fact]
    public void Phase08_E097_BusyWarriors_AreNotMoved()
    {
        FoundationSession session = CampRolesTests.Camp();
        Warriors(session: session, places: [(Second, 0), (Third, -60_000), (Fourth, 0), (Fifth, -8000)]);
        _ = SurvivorsDeathTests.Join(session: session);
        session.Population.Leased(survivorId: Second).ShouldBeTrue();
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: -70_000);
        Rows(session: session, sides: [(Second, SiteSide.Left), (Third, SiteSide.Left), (Fourth, SiteSide.Left),
            (Fifth, SiteSide.Left)], member: Fourth);
        byte[] start = session.CaptureRunSnapshot();
        Marked(session: session, at: 20_000).ShouldBe(expected: [(Second, SiteSide.Left), (Third, SiteSide.Left),
            (Fourth, SiteSide.Left), (Fifth, SiteSide.Right)]);
        CampRolesTests.Activity(session: session, id: Third).Kind.ShouldBe(expected: CampActivityKind.Defending);
        FoundationSession busy = CampSeamTests.Load(data: start);
        Rows(session: busy, sides: [(Second, SiteSide.Left), (Third, SiteSide.Left), (Fourth, SiteSide.Left),
            (Fifth, SiteSide.Left)], member: Fifth);
        CampSafetyTests.Threat(session: busy, id: "hostile-2", x: 5000);
        CampRecruitTests.Place(session: busy, id: Fourth, position: 0);
        Marked(session: busy, at: 20_000).ShouldBe(expected: [(Second, SiteSide.Left), (Third, SiteSide.Left),
            (Fourth, SiteSide.Left), (Fifth, SiteSide.Left)]);
        Root(session: busy).Campaign.LastMark.ShouldBe(expected: 1);
        Chosen(places: [(Second, -30_000), (Third, -20_000), (Fourth, -20_000), (Fifth, -10_000)]).ShouldBe(
                expected: [Third, Fifth]);
    }

    /// <summary>
    /// E098: a mark acts exactly at a multiple of 20 s. One step over three marks gives the same sides as many small
    /// ones in a quiet camp, and both end with the third mark.
    /// </summary>
    [Fact]
    public void Phase08_E098_Marks_AreExactMultiplesOfTwentySeconds()
    {
        Uneven(at: 19_999).ShouldBe(expected: (4, 0, 0));
        Uneven(at: 20_000).ShouldBe(expected: (2, 2, 1));
        Uneven(at: 20_001).ShouldBe(expected: (2, 2, 1));
        FoundationSession once = CampRolesTests.Camp();
        LeftOnly(session: once);
        CampSafetyTests.StepTo(session: once, elapsed: 19_999);
        FoundationSession often = CampSeamTests.Load(data: once.CaptureRunSnapshot());
        once.Step(elapsedMilliseconds: 40_002);
        for (long at = 20_999; at < 60_001; at += 1000)
        {
            CampSafetyTests.StepTo(session: often, elapsed: at);
        }

        CampSafetyTests.StepTo(session: often, elapsed: 60_001);
        Sides(session: often).ShouldBe(expected: Sides(session: once));
        Counted(session: once).ShouldBe(expected: (2, 2, 3));
        Counted(session: often).ShouldBe(expected: (2, 2, 3));
    }

    /// <summary>
    /// E099: a mark that already acted gives no second assignment and no second order to walk. Neither the same
    /// interval again nor a command with its empty interval changes the campaign, the sides, the walks or the captured
    /// bytes. Sides that are uneven again stay so until the next mark, and then two warriors go to the other side.
    /// </summary>
    [Fact]
    public void Phase08_E099_RepeatedMark_MovesNobodyAgain()
    {
        FoundationSession session = CampRolesTests.Camp();
        LeftOnly(session: session);
        CampSafetyTests.StepTo(session: session, elapsed: 19_000);
        RunPublication before = Root(session: session);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication acted = Root(session: session);
        acted.Campaign.LastMark.ShouldBe(expected: 1);
        byte[] bytes = session.CaptureRunSnapshot();
        CampaignFrame again = RunCampaign.Settle(moment: new CampaignMoment(previous: before,
                interval: SessionRevisions.TickInterval(current: before, now: 20_000), campaign: acted.Campaign,
                candidate: RunCampPolicy.Of(root: acted), loot: acted.Loot));
        again.Campaign.ShouldBeSameAs(expected: acted.Campaign);
        again.Candidate.ShouldBeSameAs(expected: again.Moment.Candidate);
        again.Candidate.Camp.People.Intents.ShouldBe(expected: acted.Camp.People.Intents);
        session.CaptureRunSnapshot().ShouldBe(expected: bytes);
        LeftOnly(session: session);
        CampSafetyTests.StepTo(session: session, elapsed: 39_000);
        Counted(session: session).ShouldBe(expected: (4, 0, 1));
        session.Step(elapsedMilliseconds: 1000);
        Counted(session: session).ShouldBe(expected: (2, 2, 2));
        LeftOnly(session: session);
        CampOrderTests.Seed(session: session, edit: root => CampaignRootTests.Section(root: root)["LastMark"] = 0);
        CampaignFrame command = RunCampaign.Settle(moment: CampaignRootTests.Moment(root: Root(session: session),
                duration: 0));
        command.Campaign.ShouldBeSameAs(expected: Root(session: session).Campaign);
    }

    /// <summary>
    /// E100: one moment brings a recruit, a death and a role change. The dead and the changed survivor lose their rows
    /// first, so the recruit goes to the side with fewer warriors that are left. A real role change drops the row in
    /// its own publication.
    /// </summary>
    [Fact]
    public void Phase08_E100_OneMomentWithThreeChanges_CountsTheFinalRows()
    {
        FoundationSession session = CampRolesTests.Camp();
        Warriors(session: session, places: [(Second, 5000), (Third, 5000), (Fourth, 5000)]);
        Rows(session: session, sides: [(Second, SiteSide.Left), (Third, SiteSide.Left), (Fourth, SiteSide.Right)]);
        RunPublication root = Root(session: session);
        RunSurvivor dead = CampSafetyTests.Find(root: root, id: Second);
        RunSurvivor changed = CampSafetyTests.Find(root: root, id: Third);
        RunPopulation population = root.Population.Replace(previous: dead, current: dead with { Health = 0 })
                .Replace(previous: changed, current: changed with { Role = "gatherer" })
                .Admit(survivor: changed with { Id = "survivor-09" }).ShouldNotBeNull();
        CampaignFrame settled = RunCampaign.Settle(moment: CampaignRootTests.Moment(root: root, duration: 16,
                candidate: new CampBundle(camp: root.Camp, population: population, inventory: root.Inventory,
                        world: root.World, combat: root.Combat)));
        settled.Campaign.Warriors.Select(selector: row => (row.SurvivorId, row.Side)).ShouldBe(expected:
                [(Fourth, SiteSide.Right), ("survivor-09", SiteSide.Left)]);
        CampReservesTests.Place(session: session, survivorId: Third, x: CampRolesTests.StashX(session: session));
        _ = CampRecruitTests.Fund(session: session, amount: 8);
        CampRolesTests.Change(session: session, survivor: Third, role: "gatherer", price: 8, sequence: 1).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        Sides(session: session).ShouldBe(expected: [(Second, SiteSide.Left), (Fourth, SiteSide.Right)]);
    }

    /// <summary>
    /// A new warrior goes to the side with fewer warriors at home. While the left squad is out, nobody guards the left
    /// side, so the warrior goes there, although more warriors belong to it and the right post is nearer.
    /// </summary>
    [Fact]
    public void Newcomer_WhileASquadIsOut_GoesToTheEmptySide()
    {
        FoundationSession session = RallyOrderTests.Marching(fighters: RallyOrderTests.Mixed(first: 2, melee: 4,
                archers: 4, x: -40_000));
        string[] ids = RallyOrderTests.Ids(first: 10, count: 2);
        CampRecruitTests.Grow(session: session, count: 2, role: session.Definitions.InitialRole);
        Warriors(session: session, places: [(ids[0], 9000)]);
        CampOrderTests.Seed(session: session, edit: root => CampaignRootTests.Rows(root: root, name: "Warriors").Add(
                item: new JsonObject { ["SurvivorId"] = ids[0], ["Side"] = (int)SiteSide.Right }));
        Warriors(session: session, places: [(ids[1], 9000)]);
        session.Step(elapsedMilliseconds: 1);
        (string, SiteSide)[] sides = Sides(session: session);
        sides.Length.ShouldBe(expected: 10);
        sides[^2..].ShouldBe(expected: [(ids[0], SiteSide.Right), (ids[1], SiteSide.Left)]);
    }

    /// <summary>
    /// R14: a warrior answers a hostile up to 15 u away and closes in, with a usable bow and arrows up to 16 u, where
    /// it stands. A bow without arrows and a broken bow count as no bow. A civilian still reacts at 12 u. Each border
    /// is inclusive.
    /// </summary>
    [Theory]
    [InlineData("melee", 15_000, true)]
    [InlineData("melee", 15_001, false)]
    [InlineData("bow", 16_000, true)]
    [InlineData("bow", 16_001, false)]
    [InlineData("no arrows", 15_000, true)]
    [InlineData("no arrows", 15_001, false)]
    [InlineData("broken bow", 15_000, true)]
    [InlineData("broken bow", 15_001, false)]
    [InlineData("civilian", 12_000, true)]
    [InlineData("civilian", 12_001, false)]
    public void Engagement_WarriorReach_IsInclusive(string kind, int distance, bool answers)
    {
        FoundationSession session = CampRolesTests.Camp();
        Armed(session: session, kind: kind);
        CampReservesTests.Place(session: session, survivorId: Third, x: CampRolesTests.RightRefuge);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: CampRolesTests.RightRefuge + distance);
        session.Step(elapsedMilliseconds: 16);
        CampActivity activity = CampRolesTests.Activity(session: session, id: Third);
        bool civilian = CampSafetyTests.Same(left: kind, right: "civilian");
        (activity.Kind is CampActivityKind.Defending or CampActivityKind.Fleeing).ShouldBe(expected: answers);
        if (!civilian)
        {
            CampSafetyTests.Same(left: activity.TargetId, right: "hostile-1").ShouldBe(expected: answers);
        }

        if (!answers || civilian)
        {
            return;
        }

        bool shoots = CampSafetyTests.Same(left: kind, right: "bow");
        activity.Kind.ShouldBe(expected: CampActivityKind.Defending);
        CampSafetyTests.Position(session: session, id: Third).ShouldBe(expected: CampRolesTests.RightRefuge);
        Root(session: session).Combat.Arrows.Length.ShouldBe(expected: shoots ? 1 : 0);
        if (shoots || CampSafetyTests.Same(left: kind, right: "melee"))
        {
            CampSafetyTests.Intent(session: session, id: Third).ShouldBe(expected: shoots ? 0 : 1);
        }
    }

    /// <summary>
    /// A warrior that has just killed its opponent walks on only to a hostile within its reach. A long step shows it: a
    /// walk to a hostile farther away would bring the warrior near enough to fight it.
    /// </summary>
    [Theory]
    [InlineData(15_000, true)]
    [InlineData(15_001, false)]
    public void Engagement_AfterAKill_GoesOnOnlyWithinReach(int distance, bool goesOn)
    {
        FoundationSession session = CampRolesTests.Camp();
        Armed(session: session, kind: "melee");
        CampReservesTests.Place(session: session, survivorId: Third, x: CampRolesTests.RightRefuge);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: CampRolesTests.RightRefuge + 1000, health: 1);
        CampSafetyTests.Threat(session: session, id: "hostile-2", x: CampRolesTests.RightRefuge + distance);
        session.Step(elapsedMilliseconds: 16);
        CampSafetyTests.Find(root: Root(session: session), id: "hostile-1").Health.ShouldBe(expected: 0);
        CampSafetyTests.Intent(session: session, id: Third).ShouldBe(expected: goesOn ? 1 : 0);
        CampRolesTests.Moved(session: session, id: Third, milliseconds: 1000);
        CampActivity activity = CampRolesTests.Activity(session: session, id: Third);
        activity.Kind.ShouldBe(expected: goesOn ? CampActivityKind.Defending : CampActivityKind.Guarding);
        activity.TargetId.ShouldBe(expected: goesOn ? "hostile-2" : null);
        (CampSafetyTests.Position(session: session, id: Third) > CampRolesTests.RightRefuge)
                .ShouldBe(expected: goesOn);
    }

    /// <summary>
    /// Somebody else kills the target of a survivor in the same step. The survivor then strikes at the next hostile
    /// only when it answers that one: an archer up to 16 u and a cornered civilian up to 12 u away. A melee warrior
    /// answers up to 15 u away and turns there, but it strikes only what its club reaches. Without a strike everybody
    /// keeps the arrow and the stamina, and without an answer nobody turns.
    /// </summary>
    [Theory]
    [InlineData("bow", 16_000, true, 1)]
    [InlineData("bow", 16_001, false, -1)]
    [InlineData("melee", 1400, true, 1)]
    [InlineData("melee", 1401, false, 1)]
    [InlineData("melee", 15_000, false, 1)]
    [InlineData("melee", 15_001, false, -1)]
    [InlineData("civilian", 12_000, true, 1)]
    [InlineData("civilian", 12_001, false, -1)]
    public void Strike_TargetDiedInTheStep_HitsOnlyWithinReach(string kind, int distance, bool strikes, int facing)
    {
        FoundationSession session = CampRolesTests.Camp();
        Armed(session: session, kind: kind);
        Warriors(session: session, places: [(Second, (int)CampRolesTests.RightRefuge - 2000)]);
        CampReservesTests.Place(session: session, survivorId: Third, x: CampRolesTests.RightRefuge);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: CampRolesTests.RightRefuge - 1000, health: 1);
        CampSafetyTests.Threat(session: session, id: "hostile-2", x: CampRolesTests.RightRefuge + distance);
        CampOrderTests.Seed(session: session, edit: root =>
                CampSafetyTests.Survivor(root: root, id: Third)["Facing"] = -1);
        session.Step(elapsedMilliseconds: 16);
        CampSafetyTests.Find(root: Root(session: session), id: "hostile-1").Health.ShouldBe(expected: 0);
        CampRolesTests.Activity(session: session, id: Third).Kind.ShouldBe(expected: CampActivityKind.Defending);
        CampRolesTests.Activity(session: session, id: Third).TargetId.ShouldBe(expected: "hostile-1");
        RunSurvivor survivor = CampSafetyTests.Find(root: Root(session: session), id: Third);
        (survivor.StrikeAt is not null, survivor.Facing).ShouldBe(expected: (strikes, facing));
        (survivor.Stamina < 100).ShouldBe(expected: strikes);
        CampSafetyTests.Find(root: Root(session: session), id: "hostile-2").Health.ShouldBe(expected: distance == 1400
                ? 82 : 100);
        Root(session: session).Combat.LastArrowId.ShouldBe(expected: strikes && CampSafetyTests.Same(left: kind,
                right: "bow") ? 1 : 0);
    }

    /// <summary>
    /// A melee warrior walks to a zombie that stands 14 u away. It strikes nothing on its way and comes with all of its
    /// stamina. In the first step in which its longest weapon reaches the zombie it strikes, without a wait.
    /// </summary>
    [Theory]
    [InlineData("IT-03", null, 1100, 96)]
    [InlineData("IT-04", null, 1400, 93)]
    [InlineData("IT-06", "IT-03", 1600, 86)]
    public void Strike_OnTheWayToAZombie_WaitsForTheReach(string weapon, string? other, int reach, int stamina)
    {
        FoundationSession session = CampRolesTests.Camp();
        _ = SurvivorsMeleeTests.Equip(session: session, id: weapon, slot: "left-hand", owner: Third);
        if (other is not null)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: other, slot: "right-hand", owner: Third);
        }

        CampRecruitTests.Assign(session: session, role: "melee-warrior", ids: Third);
        CampReservesTests.Place(session: session, survivorId: Third, x: CampRolesTests.RightRefuge);
        CampSafetyTests.Threat(session: session, id: "hostile-1", x: CampRolesTests.RightRefuge + 14_000);
        bool near = false;
        for (int step = 0; step < 600 && !near; step++)
        {
            session.Step(elapsedMilliseconds: 16);
            RunSurvivor warrior = CampSafetyTests.Find(root: Root(session: session), id: Third);
            near = CampRolesTests.RightRefuge + 14_000 - warrior.PositionSubunitsExact <= reach;
            (warrior.Strikes, warrior.Stamina).ShouldBe(expected: near ? (1, stamina) : (0, 100));
        }

        near.ShouldBeTrue();
        CampSafetyTests.Find(root: Root(session: session), id: "hostile-1").Health.ShouldBeLessThan(expected: 100);
    }

    /// <summary>
    /// Writes the stored sides, in ID order, and an order of the left side when a member is given.
    /// </summary>
    internal static void Rows(FoundationSession session, (string id, SiteSide side)[] sides, string? member = null)
    {
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonObject campaign = CampaignRootTests.Section(root: root);
            campaign["Warriors"] = new JsonArray(items: [.. sides.Select(selector: row => new JsonObject
            {
                ["SurvivorId"] = row.id,
                ["Side"] = (int)row.side,
            })]);
            campaign["LastOrder"] = 1;
            campaign["Orders"] = member is null ? [] : new JsonArray(items: [new JsonObject
            {
                ["Id"] = "assault.left.1",
                ["Side"] = (int)SiteSide.Left,
                ["PortalId"] = "left.portal.1",
                ["Phase"] = (int)AssaultPhase.Outbound,
                ["Members"] = new JsonArray(member),
                ["Payer"] = "survivor-01",
                ["StartedAt"] = 0,
            }]);
        });
    }

    private const string Second = CampRolesTests.Second;
    private const string Third = CampRolesTests.Third;
    private const string Fourth = CampRolesTests.Fourth;
    private const string Fifth = "survivor-05";
    private const string Inner = CampRolesTests.LeftWall;
    private const string Outer = "left.wall.2";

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

    /// <summary>Makes the third survivor a warrior with the named weapon, or a gatherer.</summary>
    private static void Armed(FoundationSession session, string kind)
    {
        if (CampSafetyTests.Same(left: kind, right: "melee"))
        {
            _ = CampRolesTests.Warrior(session: session, id: Third);
            return;
        }

        bool civilian = CampSafetyTests.Same(left: kind, right: "civilian");
        if (!civilian)
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "left-hand", owner: Third,
                    condition: CampSafetyTests.Same(left: kind, right: "broken bow") ? 0 : null);
        }

        if (!civilian && !CampSafetyTests.Same(left: kind, right: "no arrows"))
        {
            _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "right-hand", owner: Third,
                    quantity: 30);
        }

        CampRecruitTests.Assign(session: session, role: civilian ? "gatherer" : "warrior-archer", ids: Third);
    }

    /// <summary>
    /// Steps one second and checks the walk of the warrior, its side, the post of the side and the new way to it.
    /// </summary>
    private static void Posted(FoundationSession session, string? wall, long post, int intent)
    {
        CampRolesTests.Moved(session: session, id: Third, milliseconds: 1000);
        Sides(session: session).ShouldBe(expected: [(Third, SiteSide.Left)]);
        Post(session: session, side: SiteSide.Left).ShouldBe(expected: post);
        CampRolesTests.ExpectGuarding(session: session, id: Third, target: wall);
        CampSafetyTests.Intent(session: session, id: Third).ShouldBe(expected: intent);
    }

    /// <summary>Takes the last health of a wall, as a hostile hit does.</summary>
    private static void Fall(FoundationSession session, string id)
    {
        CampRolesTests.Walls(session: session, defenses: Root(session: session).World.Defenses.Select(selector: row =>
                CampSafetyTests.Same(left: row.Id, right: id) ? row with { Living = false, Health = 0 } : row));
    }

    /// <summary>Makes four warriors at the left post that all belong to the left side.</summary>
    private static void LeftOnly(FoundationSession session)
    {
        string[] ids = [Second, Third, Fourth, Fifth];
        if (Root(session: session).Campaign.Warriors.IsEmpty)
        {
            Warriors(session: session, places: [.. ids.Select(selector: id => (id, -9000))]);
        }

        Rows(session: session, sides: [.. ids.Select(selector: id => (id, SiteSide.Left))]);
    }

    /// <summary>Steps four warriors of the left side to the time and counts the sides.</summary>
    private static (int left, int right, long mark) Uneven(long at)
    {
        FoundationSession session = CampRolesTests.Camp();
        LeftOnly(session: session);
        CampSafetyTests.StepTo(session: session, elapsed: at);
        return Counted(session: session);
    }

    private static (int left, int right, long mark) Counted(FoundationSession session)
    {
        RunCampaign campaign = Root(session: session).Campaign;
        return (campaign.Warriors.Count(predicate: row => row.Side == SiteSide.Left),
                campaign.Warriors.Count(predicate: row => row.Side == SiteSide.Right), campaign.LastMark);
    }

    /// <summary>Settles the step to the first mark for four left warriors and lists those that change sides.</summary>
    private static string[] Chosen((string id, int x)[] places)
    {
        FoundationSession session = CampRolesTests.Camp();
        Warriors(session: session, places: places);
        Rows(session: session, sides: [.. places.Select(selector: place => (place.id, SiteSide.Left))]);
        CampaignFrame frame = RunCampaign.Settle(moment: CampaignRootTests.Moment(root: Root(session: session),
                duration: 19_000));
        return [.. frame.Campaign.Warriors.Where(predicate: row => row.Side == SiteSide.Right)
                .Select(selector: row => row.SurvivorId)];
    }

    /// <summary>Steps once to the time and gives the stored sides.</summary>
    private static (string id, SiteSide side)[] Marked(FoundationSession session, long at)
    {
        CampSafetyTests.StepTo(session: session, elapsed: at);
        return Sides(session: session);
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
