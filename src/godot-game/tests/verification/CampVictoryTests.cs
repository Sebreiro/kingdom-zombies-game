using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the victory: the last portal gives it once and at its exact moment, play goes on, and only the host closes
/// the shared card. Most runs start with one living portal, 100 u to the right of the main building.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampVictoryTests
{
    /// <summary>
    /// E122: the fifth portal gives nothing. The publication in which a real blow destroys the sixth holds the victory.
    /// </summary>
    [Fact]
    public void Phase08_E122_SixthPortal_GivesTheVictory()
    {
        FoundationSession session = CampaignRootTests.Authored(destroyed: Five.Remove(value: "left.portal.1"));
        Destroy(session: session, portal: "left.portal.1");
        Root(session: session).Campaign.Portals.Count(predicate: portal => portal.DestroyedAt is not null).ShouldBe(
                expected: 5);
        Root(session: session).Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
        session.Step(elapsedMilliseconds: 1000);
        Root(session: session).Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
        Root(session: session).Campaign.Waves.ShouldNotBeEmpty();
        Destroy(session: session, id: "survivor-03");
        RunPublication won = Root(session: session);
        won.Campaign.Portals.Single(predicate: portal => CampOrderTests.Same(left: portal.Id, right: Last))
                .DestroyedAt.ShouldBe(expected: 1000);
        won.Campaign.Outcome.ShouldBe(expected: Won(at: 1000));
        won.Campaign.Ended.ShouldBeFalse();
        won.Campaign.Waves.ShouldBeEmpty();
        PortalDefenseTests.Restored(session: session);
    }

    /// <summary>
    /// E123: an arrow destroys the last portal in the step that crosses the dawn. The victory has the new day, and the
    /// zombie goes on attacking without a way home.
    /// </summary>
    [Fact]
    public void Phase08_E123_LastPortalAtDawn_OrdersNoRetreat()
    {
        FoundationSession session = Ready();
        session.Step(elapsedMilliseconds: 899_900);
        string zombie = Zombie(session: session);
        Shoot(session: session);
        session.Step(elapsedMilliseconds: 200);
        RunPublication won = Root(session: session);
        won.Camp.Clock.Day.ShouldBe(expected: 2);
        won.Campaign.Outcome.ShouldBe(expected: Won(at: 900_100, day: 2));
        session.Step(elapsedMilliseconds: 1000);
        foreach (RunCampaign campaign in new[] { won.Campaign, Root(session: session).Campaign })
        {
            ZombieRecord record = campaign.Zombies.ShouldHaveSingleItem();
            (record.Id, record.Mode, record.DestinationId).ShouldBe(expected: (zombie, ZombieMode.Attack, null));
        }

        Root(session: session).Campaign.Outcome.ShouldBe(expected: won.Campaign.Outcome);
    }

    /// <summary>E124: the victory asks for no zombie, wave or order, and living zombies do not stop it.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Phase08_E124_NoZombie_IsStillAVictory(int zombies)
    {
        FoundationSession session = Ready();
        for (int number = 0; number < zombies; number++)
        {
            _ = Zombie(session: session, at: 200_000 + (number * 2000));
        }

        RunCampaign before = Root(session: session).Campaign;
        (before.Zombies.Length, before.Waves.Length, before.Orders.Length).ShouldBe(expected: (zombies, 0, 0));
        Destroy(session: session);
        RunPublication won = Root(session: session);
        won.Campaign.Outcome.ShouldBe(expected: Won(at: 0));
        won.Population.Survivors.Count(predicate: row => row.Hostile && row.Health > 0).ShouldBe(expected: zombies);
    }

    /// <summary>
    /// E125: a moment with the victory and the same moment without it differ only in the outcome. The run keeps its
    /// clock, people, zombies, corpses, items and money, and goes on while the card is open.
    /// </summary>
    [Fact]
    public void Phase08_E125_Victory_ChangesNothingElse()
    {
        FoundationSession session = Ready();
        _ = CampRecruitTests.Fund(session: session, amount: 70);
        CampDefeatTests.Slay(session: session, victims: "survivor-04");
        string zombie = Zombie(session: session, at: 150_000);
        session.Step(elapsedMilliseconds: 1000);
        RunPublication before = Root(session: session);
        CampaignMoment moment = PortalDefenseTests.Moment(root: before, now: 1500, hits: PortalDefenseTests.Hit(
                portal: Last, damage: 9000));
        JsonObject[] states = [.. new[] { before.Campaign.Outcome, Won(at: 700) }.Select(selector: outcome =>
        {
            CampaignFrame frame = RunCampaign.Settle(moment: new CampaignMoment(previous: moment.Previous,
                    interval: moment.Interval, campaign: moment.Campaign.WithOutcome(outcome: outcome),
                    candidate: moment.Candidate, loot: moment.Loot));
            return JsonNode.Parse(utf8Json: ReleaseQueueTests.Bytes(root: ReleaseQueueTests.Publish(root: before,
                    frame: frame, now: 1500))).ShouldNotBeNull().AsObject();
        })];
        states.Select(selector: state => CampaignRootTests.Section(root: state)["Outcome"].ShouldNotBeNull()[
                "VictoryAt"].ShouldNotBeNull().GetValue<long>()).ShouldBe(expected: [1500, 700]);
        foreach (JsonObject state in states)
        {
            _ = CampaignRootTests.Section(root: state).Remove(propertyName: "Outcome");
        }

        states[0].ToJsonString().ShouldBe(expected: states[1].ToJsonString());
        Destroy(session: session);
        RunPublication won = Root(session: session);
        won.Campaign.Outcome.ShouldBe(expected: Won(at: 1000));
        won.ElapsedMilliseconds.ShouldBe(expected: 1000);
        won.Population.Survivors.Where(predicate: row => row.Id is not Striker).ShouldBe(
                expected: before.Population.Survivors.Where(predicate: row => row.Id is not Striker));
        won.Inventory.Items.ShouldBe(expected: before.Inventory.Items);
        won.Loot.Deaths.Keys.ShouldBe(expected: before.Loot.Deaths.Keys, ignoreOrder: true);
        won.Campaign.Zombies.ShouldBe(expected: before.Campaign.Zombies);
        JsonSerializer.Serialize(value: won.Camp.Clock).ShouldBe(expected: JsonSerializer.Serialize(
                value: before.Camp.Clock));
        session.Step(elapsedMilliseconds: 1000);
        RunPublication open = Root(session: session);
        (open.ElapsedMilliseconds, open.Campaign.Outcome).ShouldBe(expected: (2000, Won(at: 1000)));
        At(root: open, id: zombie).ShouldBeLessThan(expected: At(root: won, id: zombie));
    }

    /// <summary>
    /// E126: the victory has the whole millisecond and the day of its moment. This is the end of a step with an arrow,
    /// or the time of a blow between two steps.
    /// </summary>
    [Theory]
    [InlineData(12_345, 1, false)]
    [InlineData(899_999, 1, false)]
    [InlineData(900_000, 2, false)]
    [InlineData(12_345, 1, true)]
    [InlineData(900_001, 2, true)]
    public void Phase08_E126_TimeAndDay_AreOfTheMoment(long at, int day, bool step)
    {
        FoundationSession session = Ready();
        session.Step(elapsedMilliseconds: at - (step ? 223 : 0));
        if (step)
        {
            Shoot(session: session);
            Root(session: session).Campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
            session.Step(elapsedMilliseconds: 223);
        }
        else
        {
            Destroy(session: session);
        }

        Root(session: session).ElapsedMilliseconds.ShouldBe(expected: at);
        Root(session: session).Campaign.Outcome.ShouldBe(expected: Won(at: at, day: day));
    }

    /// <summary>
    /// E127: a second settlement of the same moment, more steps, the next dawn and a restore keep the one record. A
    /// closed card stays closed, and an open one stays open.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Phase08_E127_Victory_IsAwardedOnce(bool dismissed)
    {
        FoundationSession session = Ready();
        session.Step(elapsedMilliseconds: 500);
        Destroy(session: session);
        session.DismissVictory(bindingId: dismissed ? "local" : "guest").ShouldBe(expected: dismissed);
        CampaignOutcome record = Won(at: 500, dismissed: dismissed);
        Root(session: session).Campaign.Outcome.ShouldBe(expected: record);
        RunCampaign.Settle(moment: PortalDefenseTests.Moment(root: Root(session: session), now: 500,
                hits: PortalDefenseTests.Hit(portal: Last))).Campaign.Outcome.ShouldBe(expected: record);
        FoundationSession restored = PortalDefenseTests.Restored(session: session);
        foreach (FoundationSession run in new[] { session, restored })
        {
            foreach (long now in new[] { 501L, 900_000, 1_800_000 })
            {
                CampSafetyTests.StepTo(session: run, elapsed: now);
                Root(session: run).ElapsedMilliseconds.ShouldBe(expected: now);
                Root(session: run).Campaign.Outcome.ShouldBe(expected: record);
            }

            Root(session: run).Camp.Clock.Day.ShouldBe(expected: 3);
            run.DismissVictory(bindingId: "local").ShouldBe(expected: !dismissed);
        }
    }

    /// <summary>
    /// E128: only the host closes the card, also while its survivor is dead. Every other binding, a repeat, a message
    /// of a guest and a call before the victory, after a defeat or after the session closed change nothing.
    /// </summary>
    [Fact]
    public void Phase08_E128_Continue_BelongsToTheHost()
    {
        FoundationSession session = Ready();
        _ = SurvivorsDeathTests.Join(session: session);
        Refused(session: session, bindings: ["local", "guest"]);
        Destroy(session: session, id: "survivor-03");
        CampDefeatTests.Slay(session: session, victims: SurvivorsMeleeTests.Owner);
        session.Population.FindLivingControl(bindingId: "local").ShouldBeNull();
        Refused(session: session, bindings: ["guest", "unknown", "", "LOCAL", "local "]);
        RunPublication open = Root(session: session);
        foreach (string kind in new[] { "dismiss", "continue", "camp-dismiss" })
        {
            session.DispatchRunAction(identity: ("combat", "guest", "guest-player"), key: ("survivor-02",
                    session.Population.FindLease(bindingId: "guest").ShouldNotBeNull().Generation, 1), kind: kind,
                    request: JsonSerializer.SerializeToElement(value: new { })).status.ShouldBe(
                            expected: "InvalidAction");
        }

        Root(session: session).ShouldBeSameAs(expected: open);
        FoundationSession lost = PortalDefenseTests.Restored(session: session);
        FoundationSession left = PortalDefenseTests.Restored(session: session);
        left.Close();
        left.DismissVictory(bindingId: "local").ShouldBeFalse();
        session.DismissVictory(bindingId: "local").ShouldBeTrue();
        RunPublication closed = Root(session: session);
        closed.Campaign.Outcome.ShouldBe(expected: Won(at: 0, dismissed: true));
        (closed.Snapshot.Revision, closed.ElapsedMilliseconds).ShouldBe(expected: (open.Snapshot.Revision + 1, 0L));
        (closed.Population, closed.Inventory).ShouldBe(expected: (open.Population, open.Inventory));
        Refused(session: session, bindings: ["local", "guest"]);
        CampDefeatTests.Batter(session: lost, health: 0);
        Refused(session: lost, bindings: ["local", "guest"]);
        Refused(session: SurvivorsMeleeTests.Start(), bindings: ["local"]);
    }

    internal const string Last = "right.portal.1";

    /// <summary>Gets the five portals that are destroyed at the start of most runs.</summary>
    internal static ImmutableArray<string> Five { get; } =
    [
        "left.portal.1", "left.portal.2", "left.portal.3", "right.portal.2", "right.portal.3",
    ];

    /// <summary>Gives the record of a victory without a defeat.</summary>
    internal static CampaignOutcome Won(long at, int day = 1, bool dismissed = false)
    {
        return CampaignOutcome.Open with
        {
            VictoryAt = at,
            VictoryDay = day,
            Dismissed = dismissed,
        };
    }

    /// <summary>Starts an authored run in which only the last portal lives.</summary>
    internal static FoundationSession Ready()
    {
        return CampaignRootTests.Authored(destroyed: Five);
    }

    /// <summary>
    /// Brings a portal to 5 health and lets a survivor without a player destroy it with one real blow. The present root
    /// is the publication of this blow. At night such a survivor is inside the main building, so it comes out first.
    /// </summary>
    internal static void Destroy(FoundationSession session, string portal = Last, string id = Striker)
    {
        PortalBarrierTests.Hurt(session: session, portalId: portal, health: 5);
        long x = Root(session: session).Camp.Territory.Portals.Single(predicate: row => CampOrderTests.Same(
                left: row.Id, right: portal)).X;
        int side = Math.Sign(value: x);
        Put(session: session, id: id, x: x - (side * 1000), facing: side);
        RunPublication before = Root(session: session);
        session.AttackUncontrolled(survivorId: id, sequence: before.Snapshot.Revision + 1).Status.ShouldBe(
                expected: CombatStatus.Accepted);
        Root(session: session).Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
    }

    /// <summary>Lets a survivor shoot at the last portal, which has 5 health. A step of 200 ms is enough.</summary>
    internal static void Shoot(FoundationSession session)
    {
        PortalBarrierTests.Hurt(session: session, portalId: Last, health: 5);
        Put(session: session, id: Striker, x: 95_000, facing: 1);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-07", slot: "right-hand", owner: Striker);
        _ = SurvivorsMeleeTests.Equip(session: session, id: "IT-02", slot: "left-hand", owner: Striker);
        session.AttackUncontrolled(survivorId: Striker, sequence: Root(session: session).Snapshot.Revision + 1,
                aim: new CombatAim(x: 100_000, y: 1600)).Status.ShouldBe(expected: CombatStatus.Accepted);
    }

    private const string Striker = "survivor-02";

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }

    /// <summary>Adds a zombie of the last portal at a world place and gives its ID.</summary>
    private static string Zombie(FoundationSession session, long at = 200_000)
    {
        return ZombieArchetypeTests.Zombie(session: session, archetype: "shambler", x: CampOrderTests.Relative(
                session: session, x: at));
    }

    private static void Put(FoundationSession session, string id, long x, int facing)
    {
        long place = CampOrderTests.Relative(session: session, x: x);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            CampSafetyTests.Move(root: root, id: id, x: place);
            CampSafetyTests.Survivor(root: root, id: id)["Facing"] = facing;
            CampSafetyTests.Survivor(root: root, id: id)["InsideId"] = null;
        });
    }

    private static decimal At(RunPublication root, string id)
    {
        return root.Population.Survivors.Single(predicate: row => CampOrderTests.Same(left: row.Id, right: id))
                .PositionSubunitsExact;
    }

    /// <summary>Tries to close the card for each binding. None may, and the root stays the same instance.</summary>
    private static void Refused(FoundationSession session, string[] bindings)
    {
        RunPublication before = Root(session: session);
        foreach (string binding in bindings)
        {
            session.DismissVictory(bindingId: binding).ShouldBeFalse(customMessage: binding);
            Root(session: session).ShouldBeSameAs(expected: before);
        }
    }
}
