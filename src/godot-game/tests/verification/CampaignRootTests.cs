using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the campaign root: its first state, its snapshot and the places that ask its rules.</summary>
[Trait("Tier", "1")]
public sealed class CampaignRootTests
{
    /// <summary>An authored run starts with six living portals, the counters of day 1 and empty lists.</summary>
    [Fact]
    public void CampaignRoot_NewAuthoredRun_HasSixPortalsWithTableHealth()
    {
        RunCampaign campaign = CampSeamTests.Root(session: Authored()).Campaign;
        campaign.Portals.Select(selector: portal => (portal.Id, portal.Health)).ShouldBe(expected:
        [
            ("left.portal.1", 2500), ("left.portal.2", 5000), ("left.portal.3", 8000),
            ("right.portal.1", 2500), ("right.portal.2", 5000), ("right.portal.3", 8000),
        ]);
        campaign.Portals.ShouldAllBe(elementPredicate: portal => portal.DestroyedAt == null
                && portal.LastDefenseAt == null && portal.Defenses == 0);
        campaign.IsEmpty.ShouldBeFalse();
        campaign.RuntimeContract.ShouldBe(expected: ReplayRandom.PinnedRuntimeContract);
        Numbers(campaign: campaign).ShouldBe(expected: (1, 0, 0, 0, 1, 0));
        Lists(campaign: campaign).ShouldBe(expected: 0);
        campaign.Outcome.ShouldBe(expected: CampaignOutcome.Open);
        campaign.Ended.ShouldBeFalse();
    }

    /// <summary>The seed comes from the session ID: equal for the same ID, different for another one.</summary>
    [Fact]
    public void CampaignRoot_Seed_FollowsTheSessionId()
    {
        int seed = CampSeamTests.Root(session: Authored()).Campaign.Seed;
        CampSeamTests.Root(session: Authored()).Campaign.Seed.ShouldBe(expected: seed);
        CampSeamTests.Root(session: new FoundationSession(sessionId: "other", playerId: "host", actorId: "actor",
                world: CampOrderTests.Shifted(contactX: 0), authoredCamp: true)).Campaign.Seed.ShouldNotBe(
                        expected: seed);
    }

    /// <summary>
    /// A stepped authored run gives the same bytes after a restore into another session, and both sessions give the
    /// same bytes after one more step.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CampaignRoot_StepCaptureRestore_KeepsEveryByte(bool destroyed)
    {
        FoundationSession session = Authored(destroyed: destroyed ? ["right.portal.2"] : []);
        session.Step(elapsedMilliseconds: 1000);
        byte[] captured = session.CaptureRunSnapshot();
        Encoding.UTF8.GetString(bytes: captured).ShouldContain(expected: "\"Campaign\":{\"Seed\":");
        FoundationSession restored = Restored(data: captured);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        session.Step(elapsedMilliseconds: 1000);
        restored.Step(elapsedMilliseconds: 1000);
        restored.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
    }

    /// <summary>
    /// A run without an authored camp has the empty campaign, also in the combat fixtures. It keeps this instance over
    /// a step and stays empty over a restore.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("field")]
    [InlineData("bow")]
    [InlineData("life")]
    [InlineData("far")]
    [InlineData("wire")]
    public void CampaignRoot_RunWithoutAuthoredCamp_StaysEmpty(string? mode)
    {
        FoundationSession session = mode is null ? SurvivorsMeleeTests.Start() : RunCombatFixture.Create(mode: mode,
                sessionId: "combat", playerId: "host", actorId: "actor", definitions: RunDefinitions.Default);
        CampSeamTests.Root(session: session).Campaign.ShouldBeSameAs(expected: RunCampaign.Empty);
        session.Step(elapsedMilliseconds: 1000);
        CampSeamTests.Root(session: session).Campaign.ShouldBeSameAs(expected: RunCampaign.Empty);
        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession restored = Restored(data: captured);
        RunCampaign campaign = CampSeamTests.Root(session: restored).Campaign;
        campaign.IsEmpty.ShouldBeTrue();
        campaign.Seed.ShouldBe(expected: 0);
        Numbers(campaign: campaign).ShouldBe(expected: (0, 0, 0, 0, 0, 0));
        Lists(campaign: campaign).ShouldBe(expected: 0);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
    }

    /// <summary>A portal that is gone at the start is destroyed at 0 ms and starts no wave.</summary>
    [Fact]
    public void CampaignRoot_DestroyedPortalsAtStart_AreDestroyedWithoutEvents()
    {
        FoundationSession session = Authored(destroyed: ["left.portal.1", "right.portal.3"]);
        session.Step(elapsedMilliseconds: 0);
        RunCampaign campaign = CampSeamTests.Root(session: session).Campaign;
        CampaignPortal[] gone = [.. campaign.Portals.Where(predicate: portal => portal.DestroyedAt is not null)];
        gone.Select(selector: portal => portal.Id).ShouldBe(expected: ["left.portal.1", "right.portal.3"]);
        gone.ShouldAllBe(elementPredicate: portal => portal.Health == 0 && portal.DestroyedAt == 0
                && portal.LastDefenseAt == null && portal.Defenses == 0);
        campaign.Portals.Count(predicate: portal => portal.Health > 0).ShouldBe(expected: 4);
        campaign.Waves.ShouldBeEmpty();
        campaign.NextTrigger.ShouldBe(expected: 1);
    }

    /// <summary>
    /// The interval of a camp tick carries the campaign of the current root, and a duty reads it from its context. An
    /// interval built by hand has none.
    /// </summary>
    [Fact]
    public void CampaignSeam_CampDuty_SeesTheCampaignOfTheRoot()
    {
        FoundationSession session = Authored();
        session.Step(elapsedMilliseconds: 1000);
        RunPublication root = CampSeamTests.Root(session: session);
        CampInterval interval = SessionRevisions.TickInterval(current: root, now: 1016);
        (interval.Previous, interval.Now).ShouldBe(expected: (1000L, 1016L));
        interval.Definitions.ShouldBeSameAs(expected: root.Definitions);
        var context = new CampPolicyContext(candidate: RunCampPolicy.Of(root: root), interval: interval,
                night: false, nightfallAt: null);
        context.Interval.Campaign.ShouldBeSameAs(expected: root.Campaign);
        new CampInterval(previous: 0, now: 1, definitions: root.Definitions).Campaign.ShouldBeNull();
    }

    /// <summary>
    /// A purchase keeps the campaign: portals, waves, zombies, orders, counters and outcome are equal before and after
    /// it. A purchase may change warrior sides and explored ground, so these are not compared.
    /// </summary>
    [Fact]
    public void CampaignSeam_PaidAction_KeepsTheCampaign()
    {
        FoundationSession session = Authored(destroyed: ["left.portal.1"]);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonObject campaign = Section(root: root);
            campaign["NextTrigger"] = 4;
            campaign["LastZombie"] = 12;
            campaign["LastOrder"] = 2;
        });
        CampRecruitTests.AtCamp(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 12);
        RunCampaign before = CampSeamTests.Root(session: session).Campaign;
        int people = session.Population.Survivors.Length;
        CampRecruitTests.Recruit(session: session, sequence: 1).ShouldBe(
                expected: (CampActionStatus.Accepted, false));
        session.Population.Survivors.Length.ShouldBe(expected: people + 1);
        RunCampaign after = CampSeamTests.Root(session: session).Campaign;
        after.Portals.ShouldBe(expected: before.Portals);
        after.Waves.ShouldBe(expected: before.Waves);
        after.Zombies.ShouldBe(expected: before.Zombies);
        after.Orders.ShouldBe(expected: before.Orders);
        after.Outcome.ShouldBe(expected: before.Outcome);
        (after.Seed, after.RuntimeContract).ShouldBe(expected: (before.Seed, before.RuntimeContract));
        Numbers(campaign: after).ShouldBe(expected: (4, 12, 2, 0, 1, 0));
    }

    /// <summary>A campaign that a paid action changed passes the payment and reaches the published root.</summary>
    [Fact]
    public void CampaignSeam_PaidAction_PublishesItsOwnCampaign()
    {
        FoundationSession session = Authored();
        CampRecruitTests.AtCamp(session: session);
        _ = CampRecruitTests.Fund(session: session, amount: 12);
        PreparedCampAction Prepare(RunPublication current, RunSurvivor payer)
        {
            RunCampaign changed = current.Campaign.WithIssued(nextTrigger: current.Campaign.NextTrigger,
                    lastZombie: current.Campaign.LastZombie, lastOrder: 9);
            PreparedCampAction paid = RunCampPayment.Charge(current: current, payer: payer, price: 5,
                    prepared: new PreparedCampAction(status: CampActionStatus.Accepted,
                            candidate: new CampCandidate(camp: current.Camp, campaign: changed)));
            paid.Candidate.ShouldNotBeNull().Campaign.ShouldBeSameAs(expected: changed);
            return paid;
        }

        session.ApplyCampAction(controller: SurvivorsMeleeTests.Control(), sequence: 1, kind: "camp-build",
                prepare: Prepare).ShouldBe(expected: (CampActionStatus.Accepted, false));
        CampSeamTests.Root(session: session).Campaign.LastOrder.ShouldBe(expected: 9);
        CampPaymentTests.Carried(session: session).ShouldBe(expected: 7);
    }

    /// <summary>A changed frame of a camp rule keeps the campaign of its root.</summary>
    [Fact]
    public void CampaignSeam_ChangedCampFrame_KeepsTheCampaign()
    {
        RunPublication root = CampSeamTests.Root(session: Authored());
        CampBundle changed = RunCampPolicy.Of(root: root).WithCamp(camp: root.Camp.WithEvent(
                kind: CampEventKind.Payment, at: 0, subject: "survivor-01"));
        RunPublication frame = RunCampPolicy.Frame(root: root, bundle: changed);
        frame.ShouldNotBeSameAs(expected: root);
        frame.Campaign.ShouldBeSameAs(expected: root.Campaign);
    }

    /// <summary>
    /// The combat state keeps portal hits through its other changes, and a publication drops them, with and without an
    /// authored camp.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CampaignSeam_PortalHits_NeverReachARoot(bool authored)
    {
        FoundationSession session = authored ? Authored() : SurvivorsMeleeTests.Start();
        RunPublication before = CampSeamTests.Root(session: session);
        var hit = new PortalHit(portalId: "left.portal.1", sourceId: "survivor-01",
                sourceKind: DamageSourceKind.Survivor, damage: 5, at: 0);
        var lethal = new DamageHit(sourceId: "a", targetId: "b", raw: 1, damage: 1, healthBefore: 1, healthAfter: 0,
                at: 0);
        CombatState combat = before.Combat.WithPortalHit(hit: hit);
        combat.WithHits(hits: [lethal]).PortalHits.ShouldBe(expected: [hit]);
        combat.WithArrow(arrow: Arrow(position: default)).PortalHits.ShouldBe(expected: [hit]);
        combat.WithFlight(arrows: [], impacts: []).PortalHits.ShouldBe(expected: [hit]);
        session.Revisions.TryPublish(participants: before.Snapshot.Participants, combat: combat).ShouldBeTrue();
        RunPublication after = CampSeamTests.Root(session: session);
        after.Snapshot.Revision.ShouldBe(expected: before.Snapshot.Revision + 1);
        after.Combat.PortalHits.ShouldBeEmpty();
        CampaignFrame settled = RunCampaign.Settle(moment: Moment(root: before, duration: 16,
                candidate: new CampBundle(camp: before.Camp, population: before.Population,
                        inventory: before.Inventory, world: before.World, combat: combat)));
        settled.Candidate.Combat.PortalHits.ShouldBeEmpty();
    }

    /// <summary>Without an authored camp a settlement gives back every instance of its moment.</summary>
    [Fact]
    public void CampaignSeam_EmptyRules_ReturnTheirInput()
    {
        CampaignMoment moment = Moment(root: CampSeamTests.Root(session: SurvivorsMeleeTests.Start()),
                duration: 1000);
        CampaignFrame frame = RunCampaign.Settle(moment: moment);
        frame.Moment.ShouldBeSameAs(expected: moment);
        frame.Campaign.ShouldBeSameAs(expected: moment.Campaign);
        frame.Candidate.ShouldBeSameAs(expected: moment.Candidate);
        frame.Loot.ShouldBeSameAs(expected: moment.Loot);
    }

    /// <summary>A frame and a campaign stay the same instance when a rule writes back what is already there.</summary>
    [Fact]
    public void CampaignSeam_UnchangedParts_KeepTheInstance()
    {
        RunPublication root = CampSeamTests.Root(session: Authored());
        RunCampaign campaign = root.Campaign;
        RunCampaign[] same =
        [
            campaign.WithPortals(portals: campaign.Portals), campaign.WithWaves(waves: []),
            campaign.WithZombies(zombies: []), campaign.WithWarriors(warriors: []), campaign.WithOrders(orders: []),
            campaign.WithExplored(explored: []), campaign.WithOutcome(outcome: CampaignOutcome.Open),
            campaign.WithBoundaries(lastNightDay: 0, lastDawnDay: 1),
            campaign.WithIssued(nextTrigger: 1, lastZombie: 0, lastOrder: 0), campaign.WithMark(lastMark: 0),
        ];
        same.ShouldAllBe(elementPredicate: row => ReferenceEquals(objA: row, objB: campaign));
        Numbers(campaign: campaign.WithBoundaries(lastNightDay: 2, lastDawnDay: 3).WithMark(lastMark: 4)
                .WithIssued(nextTrigger: 5, lastZombie: 6, lastOrder: 7)).ShouldBe(expected: (5, 6, 7, 2, 3, 4));
        var frame = new CampaignFrame(moment: Moment(root: root, duration: 0));
        frame.WithCampaign(campaign: campaign).WithCandidate(candidate: frame.Candidate).WithLoot(loot: root.Loot)
                .ShouldBeSameAs(expected: frame);
    }

    /// <summary>
    /// A walk ends exactly at its stop. A stop behind the body holds it, a stop out of reach changes nothing, and the
    /// traced motion ends at the same place as the real one.
    /// </summary>
    [Theory]
    [InlineData(1, false, false)]
    [InlineData(-1, false, false)]
    [InlineData(1, true, false)]
    [InlineData(-1, true, true)]
    [InlineData(1, false, true)]
    public void CampaignSeam_StopPosition_EndsTheWalk(int direction, bool hostile, bool sprint)
    {
        RunPublication root = CampSeamTests.Root(session: SurvivorsMeleeTests.Start());
        decimal free = Walk(root: root, direction: direction, stopX: null, hostile: hostile, sprint: sprint);
        Math.Abs(value: free).ShouldBeGreaterThan(expected: 1000.5m);
        Walk(root: root, direction: direction, stopX: direction * 1000.5m, hostile: hostile, sprint: sprint)
                .ShouldBe(expected: direction * 1000.5m);
        Walk(root: root, direction: direction, stopX: direction * -1000, hostile: hostile, sprint: sprint)
                .ShouldBe(expected: 0);
        Walk(root: root, direction: direction, stopX: free + direction, hostile: hostile, sprint: sprint)
                .ShouldBe(expected: free);
    }

    /// <summary>A stop beyond a portal does not carry a survivor through it.</summary>
    [Fact]
    public void CampaignSeam_StopBehindABarrier_KeepsTheBarrier()
    {
        RunPublication root = CampSeamTests.Root(session: Authored());
        decimal face = root.World.SurvivorBarriers.Min(selector: barrier => barrier.Minimum.X >= 0
                ? barrier.Minimum.X : long.MaxValue) - root.World.Origin.X;
        Walk(root: root, direction: 1, stopX: face + 5000, from: face - 100).ShouldBe(expected: face);
        Walk(root: root, direction: 1, stopX: face - 50, from: face - 100).ShouldBe(expected: face - 50);
    }

    /// <summary>
    /// An arrow meets a walking body at the place where its walk stops: the contact is the one of a standing body, not
    /// the one of a body that walks on.
    /// </summary>
    [Fact]
    public void CampaignSeam_StopPosition_AlsoCountsForArrows()
    {
        FoundationSession session = SurvivorsMeleeTests.Start();
        SurvivorsMeleeTests.Enemy(session: session, id: "walker", x: 20_000);
        RunPublication root = CampSeamTests.Root(session: session);
        (decimal x, decimal y) = RunCombat.Contact(world: root.World, survivor: SurvivorsMeleeTests.Survivor(
                session: session, id: "walker"));
        RunPublication shot = RunCampPolicy.Frame(root: root, bundle: new CampBundle(camp: root.Camp,
                population: root.Population, inventory: root.Inventory, world: root.World,
                combat: root.Combat.WithArrow(arrow: Arrow(position: (x - 5000, y + 1000)))));
        var intent = new FoundationHeldIntent(sequence: 1, direction: -1);
        decimal standing = Contact(root: shot, control: (null, 0, null));
        Contact(root: shot, control: (intent, 0, 20_000)).ShouldBe(expected: standing);
        Contact(root: shot, control: (intent, 0, null)).ShouldBeLessThan(expected: standing);
    }

    /// <summary>After a defeat a step changes nothing: the root stays the same instance.</summary>
    [Fact]
    public void CampaignSeam_AfterADefeat_AStepKeepsTheRoot()
    {
        FoundationSession session = Authored();
        session.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            JsonObject outcome = Section(root: root)["Outcome"].ShouldNotBeNull().AsObject();
            outcome["DefeatAt"] = 1000;
            outcome["DefeatDay"] = 1;
            outcome["MainDestroyed"] = true;
        });
        RunPublication lost = CampSeamTests.Root(session: session);
        lost.Campaign.Ended.ShouldBeTrue();
        session.Step(elapsedMilliseconds: 1000);
        CampSeamTests.Root(session: session).ShouldBeSameAs(expected: lost);
        Should.Throw<ArgumentOutOfRangeException>(actual: () => session.Step(elapsedMilliseconds: -1));
    }

    /// <summary>
    /// A snapshot with impossible portals is refused as a whole. A living portal with an inactive territory row is
    /// accepted.
    /// </summary>
    [Fact]
    public void CampaignChecks_ImpossiblePortals_AreRefused()
    {
        FoundationSession session = Authored();
        byte[] baseline = session.CaptureRunSnapshot();
        Action<JsonObject>[] edits =
        [
            root => Rows(root: root, name: "Portals").RemoveAt(index: 5),
            root => Rows(root: root, name: "Portals").Add(item: Row(root: root, name: "Portals", index: 5).DeepClone()),
            root => Row(root: root, name: "Portals", index: 0)["Id"] = "left.portal.9",
            root => Rows(root: root, name: "Portals").Insert(index: 0, item: Taken(rows: Rows(root: root,
                    name: "Portals"), index: 1)),
            root => Row(root: root, name: "Portals", index: 0)["Health"] = -0.001m,
            root => Row(root: root, name: "Portals", index: 0)["Health"] = 1_000_000.001m,
            root => Row(root: root, name: "Portals", index: 0)["Health"] = 0,
            root => Row(root: root, name: "Portals", index: 0)["DestroyedAt"] = 0,
            root => Destroy(row: Row(root: root, name: "Portals", index: 0)),
        ];
        foreach (Action<JsonObject> edit in edits)
        {
            CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: edit,
                    problem: "RUN_SNAPSHOT_CAMPAIGN_PORTALS");
        }

        CampOrderTests.Seed(session: session, edit: root => CampSeamTests.Rows(root: root, section: "Territory",
                name: "Portals")[0].ShouldNotBeNull()["Active"] = false);
        CampSeamTests.Root(session: session).Campaign.Portals[0].Health.ShouldBe(expected: 2500);
        CampOrderTests.Seed(session: session, edit: root => Destroy(row: Row(root: root, name: "Portals", index: 0)));
        CampSeamTests.Root(session: session).Campaign.Portals[0].DestroyedAt.ShouldBe(expected: 0);
    }

    /// <summary>Gets the campaign section of a captured snapshot.</summary>
    internal static JsonObject Section(JsonObject root)
    {
        return root["Campaign"].ShouldNotBeNull().AsObject();
    }

    /// <summary>Gets one list of the campaign section, for example <c>Waves</c>.</summary>
    internal static JsonArray Rows(JsonObject root, string name)
    {
        return Section(root: root)[name].ShouldNotBeNull().AsArray();
    }

    /// <summary>Gets one row of a list of the campaign section.</summary>
    internal static JsonObject Row(JsonObject root, string name, int index)
    {
        return Rows(root: root, name: name)[index].ShouldNotBeNull().AsObject();
    }

    /// <summary>Takes a row out of its list, so it can be put back at another place.</summary>
    internal static JsonNode Taken(JsonArray rows, int index)
    {
        JsonNode row = rows[index].ShouldNotBeNull();
        rows.RemoveAt(index: index);
        return row;
    }

    /// <summary>Starts an authored run with the survivors at the main building.</summary>
    internal static FoundationSession Authored(IEnumerable<string>? destroyed = null)
    {
        return CampOrderTests.Authored(contactX: 0, destroyedPortals: destroyed);
    }

    /// <summary>Builds the moment of a step of the given length by hand. Without a candidate nothing changed.</summary>
    internal static CampaignMoment Moment(RunPublication root, long duration, CampBundle? candidate = null,
            RunCampaign? campaign = null)
    {
        return new CampaignMoment(previous: root, interval: SessionRevisions.TickInterval(current: root,
                now: root.ElapsedMilliseconds + duration), campaign: campaign ?? root.Campaign,
                candidate: candidate ?? RunCampPolicy.Of(root: root), loot: root.Loot);
    }

    /// <summary>
    /// Walks a body for one second and gives its place at the end. The traced motion must end there too.
    /// </summary>
    private static decimal Walk(RunPublication root, int direction, decimal? stopX, bool hostile = false,
            bool sprint = false, decimal from = 0)
    {
        var intent = new FoundationHeldIntent(sequence: 1, direction: direction, sprint: sprint);
        var walker = new RunSurvivor(id: "walker", positionSubunits: 0, facing: 1, health: 100, stamina: 100,
                role: "unassigned")
        {
            PositionSubunitsExact = from,
            Hostile = hostile,
        };
        LocomotionMotion last = RunLocomotion.Trace(survivor: walker, definitions: root.Definitions,
                inventory: root.Inventory, intent: intent, generation: 0, previous: 0, until: 1000, world: root.World,
                stopX: stopX).Last();
        decimal end = RunLocomotion.Advance(survivor: walker, definitions: root.Definitions,
                inventory: root.Inventory, world: root.World, intent: intent, generation: 0, previous: 0,
                current: 1000, stopX: stopX).PositionSubunitsExact;
        (last.X + last.Velocity * (last.To - last.From)).ShouldBe(expected: end);
        return end;
    }

    /// <summary>Flies the arrows for one second against bodies that all move by one control answer.</summary>
    private static decimal Contact(RunPublication root,
            (FoundationHeldIntent? intent, long generation, decimal? stopX) control)
    {
        ProjectileFrame flight = RunProjectiles.Advance(current: root, now: root.ElapsedMilliseconds + 1000,
                advance: (frame, _, _) => frame.Population, control: _ => control);
        return flight.Combat.Impacts.ShouldHaveSingleItem().At;
    }

    /// <summary>Builds a friendly arrow that flies level to the right with 10 u in a second.</summary>
    private static ProjectileArrow Arrow((decimal x, decimal y) position)
    {
        return new ProjectileArrow(id: 1, sourceId: "survivor-01", hostile: false, damage: 1, launchedAt: 0,
                expiresAt: 5000, position: position, velocity: (10, 0), aim: new CombatAim(x: 0, y: 0));
    }

    private static void Destroy(JsonObject row)
    {
        row["Health"] = 0;
        row["DestroyedAt"] = 0;
    }

    private static FoundationSession Restored(byte[] data)
    {
        return CampSeamTests.Load(data: data);
    }

    private static (long trigger, long zombie, long order, int night, int dawn, long mark) Numbers(
            RunCampaign campaign)
    {
        return (campaign.NextTrigger, campaign.LastZombie, campaign.LastOrder, campaign.LastNightDay,
                campaign.LastDawnDay, campaign.LastMark);
    }

    /// <summary>Counts the rows of every list except the portals.</summary>
    private static int Lists(RunCampaign campaign)
    {
        return campaign.Waves.Length + campaign.Zombies.Length + campaign.Warriors.Length + campaign.Orders.Length
                + campaign.Explored.Length;
    }
}
