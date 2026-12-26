using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves what one moment decides when the last portal falls and the camp is lost: a defeat wins a tie, and an earlier
/// victory stays in the record of a later defeat. Every run starts with one living portal, and the survivors stand
/// 30 u to the right of the main building.
/// </summary>
[Trait("Tier", "1")]
public sealed class OutcomePrecedenceTests
{
    /// <summary>
    /// E129: the last portal and the main building fall in one publication, once by hand and once by two arrows of one
    /// step. This is a defeat without a victory. In two publications of the same millisecond it is a victory and then a
    /// defeat.
    /// </summary>
    [Fact]
    public void Phase08_E129_OneMomentOrTwo_DecidesTheRecord()
    {
        FoundationSession joint = Start();
        Publish(session: joint, main: true, portal: true);
        Outcome(session: joint).ShouldBe(expected: CampDefeatTests.Lost(at: 1000, main: true, people: false));
        Fallen(session: joint).ShouldBeTrue();

        FoundationSession step = Start();
        CampVictoryTests.Shoot(session: step);
        CampDefeatTests.Batter(session: step, health: 1);
        CampOrderTests.Shoot(session: step, from: -20_000, at: 0);
        step.Step(elapsedMilliseconds: 1000);
        Outcome(session: step).ShouldBe(expected: CampDefeatTests.Lost(at: 2000, main: true, people: false));
        Fallen(session: step).ShouldBeTrue();

        FoundationSession apart = Start();
        Publish(session: apart, portal: true);
        Outcome(session: apart).ShouldBe(expected: CampVictoryTests.Won(at: 1000));
        Publish(session: apart, main: true);
        Outcome(session: apart).ShouldBe(expected: Both(won: 1000, lost: 1000, main: true, people: false));
    }

    /// <summary>
    /// E130: without a cause and with a living portal nothing is written. The rule returns the same frame, and a
    /// publication without a change keeps the campaign. A victory and a defeat that are stored already give the same.
    /// </summary>
    [Fact]
    public void Phase08_E130_NoCondition_KeepsTheInstance()
    {
        FoundationSession open = Start();
        FoundationSession won = Start();
        Publish(session: won, portal: true);
        FoundationSession lost = Start();
        Publish(session: lost, people: true);
        foreach (FoundationSession session in new[] { open, won, lost })
        {
            RunPublication root = CampDefeatTests.Root(session: session);
            var frame = new CampaignFrame(moment: CampaignRootTests.Moment(root: root, duration: 1000));
            OutcomeRules.Judge(frame: frame).ShouldBeSameAs(expected: frame);
            Publish(session: session);
            CampDefeatTests.Root(session: session).Campaign.ShouldBeSameAs(expected: root.Campaign);
        }

        Outcome(session: open).ShouldBe(expected: CampaignOutcome.Open);
    }

    /// <summary>
    /// E131: the hit on the last portal, the fall of the main building and the last death stand in every order in the
    /// candidate of one moment. Each order gives the same defeat with both causes and no victory.
    /// </summary>
    [Theory]
    [InlineData("portal main people")]
    [InlineData("portal people main")]
    [InlineData("main portal people")]
    [InlineData("main people portal")]
    [InlineData("people portal main")]
    [InlineData("people main portal")]
    public void Phase08_E131_AnyOrderOfHits_IsADefeat(string order)
    {
        RunPublication root = CampDefeatTests.Root(session: Start());
        CampBundle candidate = order.Split(separator: ' ').Aggregate(seed: RunCampPolicy.Of(root: root),
                func: (bundle, part) => new CampBundle(camp: bundle.Camp, population: part is "people"
                        ? CampDefeatTests.Dead(population: bundle.Population) : bundle.Population,
                        inventory: bundle.Inventory, world: part is "main" ? CampDefeatTests.WithMain(
                                world: bundle.World, health: 0) : bundle.World,
                        combat: part is "portal" ? Blow(combat: bundle.Combat) : bundle.Combat));
        CampaignFrame frame = RunCampaign.Settle(moment: CampaignRootTests.Moment(root: root, duration: 250,
                candidate: candidate));
        frame.Campaign.Outcome.ShouldBe(expected: CampDefeatTests.Lost(at: 1250, main: true, people: true));
        frame.Campaign.Portals.ShouldAllBe(elementPredicate: portal => portal.DestroyedAt != null);
    }

    /// <summary>
    /// E132: the same moment settled a second time gives the same record: after a defeat, after a victory, and after a
    /// defeat that follows a victory.
    /// </summary>
    [Fact]
    public void Phase08_E132_SecondSettle_KeepsTheRecord()
    {
        FoundationSession open = Start();
        FoundationSession won = Start();
        Publish(session: won, portal: true);
        foreach ((FoundationSession session, bool main, CampaignOutcome record) in new[]
        {
            (open, true, CampDefeatTests.Lost(at: 1500, main: true, people: false)),
            (open, false, CampVictoryTests.Won(at: 1500)),
            (won, true, Both(won: 1000, lost: 1500, main: true, people: false)),
        })
        {
            RunPublication root = CampDefeatTests.Root(session: session);
            CampaignMoment first = CampaignRootTests.Moment(root: root, duration: 500, candidate: Struck(root: root,
                    main: main, portal: true));
            RunCampaign once = RunCampaign.Settle(moment: first).Campaign;
            once.Outcome.ShouldBe(expected: record);
            RunCampaign.Settle(moment: new CampaignMoment(previous: first.Previous, interval: first.Interval,
                    campaign: once, candidate: first.Candidate, loot: first.Loot)).Campaign.Outcome.ShouldBeSameAs(
                            expected: once.Outcome);
        }
    }

    /// <summary>
    /// E133: a blow destroys the last portal between two steps, while an arrow already flies at the main building. The
    /// blow is its own moment, so the victory stands, and the next step is a later defeat.
    /// </summary>
    [Fact]
    public void Phase08_E133_StrikeThenLosingStep_KeepsTheVictory()
    {
        FoundationSession session = Start();
        CampDefeatTests.Batter(session: session, health: 1);
        CampOrderTests.Shoot(session: session, from: -20_000, at: 0);
        CampVictoryTests.Destroy(session: session);
        Outcome(session: session).ShouldBe(expected: CampVictoryTests.Won(at: 1000));
        session.Step(elapsedMilliseconds: 1000);
        Outcome(session: session).ShouldBe(expected: Both(won: 1000, lost: 2000, main: true, people: false));
        CampDefeatTests.Root(session: session).Campaign.Ended.ShouldBeTrue();
    }

    /// <summary>
    /// E134: each cause and both together, in the moment of the last portal, give only the defeat. One millisecond
    /// later they give the victory first and the defeat after it.
    /// </summary>
    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void Phase08_E134_EachCauseWithTheVictory_AndOneMomentApart(bool main, bool people, bool apart)
    {
        FoundationSession session = Start();
        if (!apart)
        {
            Publish(session: session, main: main, people: people, portal: true);
            Outcome(session: session).ShouldBe(expected: CampDefeatTests.Lost(at: 1000, main: main, people: people));
            return;
        }

        Publish(session: session, portal: true);
        Outcome(session: session).ShouldBe(expected: CampVictoryTests.Won(at: 1000));
        session.Step(elapsedMilliseconds: 1);
        Publish(session: session, main: main, people: people);
        Outcome(session: session).ShouldBe(expected: Both(won: 1000, lost: 1001, main: main, people: people));
    }

    /// <summary>
    /// E135: the blow of a guest on the last portal counts at the moment in which the host handles it. After the losing
    /// step it is refused and gives no victory. The same blow before that step gives one.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Phase08_E135_LateGuestStrike_ChangesNothing(bool late)
    {
        FoundationSession session = Start();
        _ = SurvivorsDeathTests.Join(session: session);
        PortalBarrierTests.Hurt(session: session, portalId: CampVictoryTests.Last, health: 5);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: "survivor-02", x: CampOrderTests.Relative(session: session,
                    x: 99_000));
            CampSafetyTests.Survivor(root: root, id: "survivor-02")["Facing"] = 1;
        });
        CampDefeatTests.Batter(session: session, health: 1);
        CampOrderTests.Shoot(session: session, from: -20_000, at: 0);
        if (!late)
        {
            Strike(session: session).ShouldBe(expected: "Accepted");
            Outcome(session: session).ShouldBe(expected: CampVictoryTests.Won(at: 1000));
        }

        session.Step(elapsedMilliseconds: 1000);
        RunPublication lost = CampDefeatTests.Root(session: session);
        if (late)
        {
            Strike(session: session).ShouldBe(expected: "AccessLost");
            CampDefeatTests.Root(session: session).ShouldBeSameAs(expected: lost);
        }

        Fallen(session: session).ShouldBe(expected: !late);
        Outcome(session: session).ShouldBe(expected: late ? CampDefeatTests.Lost(at: 2000, main: true, people: false)
                : Both(won: 1000, lost: 2000, main: true, people: false));
    }

    /// <summary>
    /// A defeat, an open victory, a closed victory and a defeat after a victory come back from a saved run as they
    /// were. The next step ends no lost run again and gives no second victory.
    /// </summary>
    [Fact]
    public void Outcome_CapturedAndRestored_StaysTheSame()
    {
        foreach ((bool won, bool dismissed, bool lost) in new[]
        {
            (false, false, true), (true, false, false), (true, true, false), (true, false, true), (true, true, true),
        })
        {
            FoundationSession session = Start();
            if (won)
            {
                CampVictoryTests.Destroy(session: session);
                session.DismissVictory(bindingId: dismissed ? "local" : "guest").ShouldBe(expected: dismissed);
            }

            if (lost)
            {
                CampDefeatTests.Batter(session: session, health: 0);
            }

            CampaignOutcome record = Outcome(session: session);
            (record.VictoryAt.HasValue, record.Dismissed, record.DefeatAt.HasValue).ShouldBe(
                    expected: (won, dismissed, lost));
            FoundationSession restored = PortalDefenseTests.Restored(session: session);
            Outcome(session: restored).ShouldBe(expected: record);
            restored.Step(elapsedMilliseconds: 1000);
            CampDefeatTests.Root(session: restored).ElapsedMilliseconds.ShouldBe(expected: lost ? 1000 : 2000);
            Outcome(session: restored).ShouldBe(expected: record);
            restored.DismissVictory(bindingId: "local").ShouldBe(expected: won && !dismissed && !lost);
        }
    }

    /// <summary>Starts a run with one living portal and brings it to 1,000 ms.</summary>
    private static FoundationSession Start()
    {
        FoundationSession session = CampDefeatTests.Away(destroyed: CampVictoryTests.Five);
        session.Step(elapsedMilliseconds: 1000);
        return session;
    }

    /// <summary>Publishes one moment with any of the three events. It is exactly one new revision.</summary>
    private static void Publish(FoundationSession session, bool main = false, bool people = false,
            bool portal = false)
    {
        RunPublication root = CampDefeatTests.Root(session: session);
        CampBundle struck = Struck(root: root, main: main, people: people, portal: portal);
        session.Revisions.TryPublish(participants: root.Snapshot.Participants, world: struck.World,
                population: struck.Population, combat: struck.Combat).ShouldBeTrue();
        CampDefeatTests.Root(session: session).Snapshot.Revision.ShouldBe(expected: root.Snapshot.Revision + 1);
    }

    /// <summary>Gives the parts of a root after any of the three events.</summary>
    private static CampBundle Struck(RunPublication root, bool main = false, bool people = false,
            bool portal = false)
    {
        return new CampBundle(camp: root.Camp, population: people ? CampDefeatTests.Dead(population: root.Population)
                : root.Population, inventory: root.Inventory, world: main ? CampDefeatTests.WithMain(
                        world: root.World, health: 0) : root.World,
                combat: portal ? Blow(combat: root.Combat) : root.Combat);
    }

    /// <summary>Adds a hit that destroys the last portal.</summary>
    private static CombatState Blow(CombatState combat)
    {
        return combat.WithPortalHit(hit: PortalDefenseTests.Hit(portal: CampVictoryTests.Last, damage: 9000));
    }

    /// <summary>Sends the blow of the guest as it comes from its player.</summary>
    private static string Strike(FoundationSession session)
    {
        return session.DispatchRunAction(identity: ("combat", "guest", "guest-player"), key: ("survivor-02",
                session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().Generation, 1), kind: "attack",
                request: JsonSerializer.SerializeToElement(value: new { AimX = (double?)null, AimY = (double?)null }))
                .status;
    }

    private static CampaignOutcome Outcome(FoundationSession session)
    {
        return CampDefeatTests.Root(session: session).Campaign.Outcome;
    }

    /// <summary>Tells if the last portal is destroyed.</summary>
    private static bool Fallen(FoundationSession session)
    {
        return PortalDefenseTests.Portal(root: CampDefeatTests.Root(session: session), id: CampVictoryTests.Last)
                .DestroyedAt is not null;
    }

    /// <summary>Gives the record of a victory with a later defeat.</summary>
    private static CampaignOutcome Both(long won, long lost, bool main, bool people)
    {
        return CampDefeatTests.Lost(at: lost, main: main, people: people) with
        {
            VictoryAt = won,
            VictoryDay = 1,
        };
    }
}
