using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Campaign.Waves;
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

    /// <summary>
    /// The secret of the campaign and the seeds of the wildlife and of the succession follow from the secret of the run
    /// alone. Two runs with one session ID and different secrets share none, and another session ID changes none.
    /// </summary>
    [Fact]
    public void CampaignRoot_Seeds_FollowTheSecretAndNotTheSessionId()
    {
        (string campaign, int wildlife, int succession) = Seeds(session: "one", secret: "first");
        Seeds(session: "two", secret: "first").ShouldBe(expected: (campaign, wildlife, succession));
        foreach (string secret in new[] { "second", "one" })
        {
            (string campaign, int wildlife, int succession) other = Seeds(session: "one", secret: secret);
            StringComparer.Ordinal.Equals(x: other.campaign, y: campaign).ShouldBeFalse();
            other.wildlife.ShouldNotBe(expected: wildlife);
            other.succession.ShouldNotBe(expected: succession);
        }
    }

    /// <summary>No run starts without a secret, and nothing else takes its place.</summary>
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void CampaignRoot_NoSecret_StartsNoRun(string secret)
    {
        _ = Should.Throw<ArgumentException>(actual: () => Seeds(session: "one", secret: secret));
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
        Encoding.UTF8.GetString(bytes: captured).ShouldContain(expected: "\"Campaign\":{\"Secret\":");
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
        campaign.Secret.ShouldBeEmpty();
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
        CampRepairTests.Completed(session: session, id: RunCampSites.MainId, tier: 2);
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
        (after.Secret, after.RuntimeContract).ShouldBe(expected: (before.Secret, before.RuntimeContract));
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

    /// <summary>
    /// A state with every kind of row restores with the same bytes: a wave of each kind, a zombie with its record, two
    /// warrior sides, an order for each side and two spans. So does a won run whose card is closed. A second zombie has
    /// no record, and the wave of the first one may be gone.
    /// </summary>
    [Fact]
    public void CampaignChecks_FullState_RestoresByteIdentical()
    {
        FoundationSession full = Full();
        RunCampaign campaign = CampSeamTests.Root(session: full).Campaign;
        campaign.Waves.Select(selector: wave => wave.Kind).ShouldBe(expected: [WaveKind.Defense, WaveKind.Regular,
            WaveKind.Retaliation]);
        campaign.Waves[1].Inputs.Weights.ShouldBe(expected: [50, 20, 10, 10, 5, 5, 0]);
        campaign.Zombies.ShouldHaveSingleItem().StopX.ShouldBe(expected: 12.5m);
        campaign.Orders.Select(selector: order => (order.Id, order.Side, order.Phase, order.Members[0])).ShouldBe(
                expected:
                [
                    ("assault.left.2", SiteSide.Left, AssaultPhase.Returning, "survivor-02"),
                    ("assault.right.3", SiteSide.Right, AssaultPhase.Outbound, "survivor-03"),
                ]);
        Lists(campaign: campaign).ShouldBe(expected: 10);
        Repeats(session: full);
        CampOrderTests.Seed(session: full, edit: root => Rows(root: root, name: "Waves").RemoveAt(index: 1));
        Repeats(session: full);
        FoundationSession won = Won();
        CampSeamTests.Root(session: won).Campaign.Outcome.VictoryDay.ShouldBe(expected: 1);
        Repeats(session: won);
        CampOrderTests.Seed(session: won, edit: Outcome(("DefeatAt", 1000), ("DefeatDay", 1), ("NoSurvivors", true)));
        Repeats(session: won);
    }

    /// <summary>
    /// A wave is stored by value: a count, a window, a stage, a quality and weights that no table row has are no reason
    /// to refuse it. Every limit itself is still accepted.
    /// </summary>
    [Fact]
    public void CampaignChecks_ChangedTable_IsNoReason()
    {
        FoundationSession session = Full();
        CampOrderTests.Seed(session: session, edit: root =>
        {
            Input(index: 0, member: "Count", value: 1000)(obj: root);
            Input(index: 0, member: "WindowMs", value: 600_000)(obj: root);
            Input(index: 0, member: "Stage", value: 100)(obj: root);
            Input(index: 0, member: "Quality", value: "retired")(obj: root);
            Input(index: 0, member: "Weights", value: new JsonArray(0, 0, 0, 0, 0, 0, 100))(obj: root);
            Put(list: "Waves", index: 0, member: "ReadyAt", value: 601_000)(obj: root);
            Put(list: "Waves", index: 1, member: "Released", value: 10)(obj: root);
            Put(list: "Portals", index: 1, member: "Health", value: 1_000_000)(obj: root);
            Put(list: "Zombies", index: 0, member: "StopX", value: -320_000)(obj: root);
            Put(list: "Explored", index: 0, member: "From", value: -320_000)(obj: root);
            Put(list: "Explored", index: 1, member: "To", value: 320_000)(obj: root);
            Section(root: root)["LastMark"] = 1000;
        });
        WaveInputs inputs = CampSeamTests.Root(session: session).Campaign.Waves[0].Inputs;
        (inputs.Count, inputs.WindowMs, inputs.Stage, inputs.Quality).ShouldBe(expected: (1000, 600_000L, 100,
                "retired"));
        inputs.Weights.ShouldBe(expected: [0, 0, 0, 0, 0, 0, 100]);
        CampOrderTests.Seed(session: session, edit: root => Crowd(root: root, waves: 256, count: 39,
                spans: 64));
        Repeats(session: session);
    }

    /// <summary>
    /// Another random contract, a number below its first value, a day marker after the present day and a mark after the
    /// present time are refused. A campaign without portals has no entry and no number.
    /// </summary>
    [Fact]
    public void CampaignChecks_WrongCounters_AreRefused()
    {
        string[] lists = ["Waves", "Zombies", "Warriors", "Orders", "Explored"];
        JsonObject full = JsonNode.Parse(utf8Json: Full().CaptureRunSnapshot()).ShouldNotBeNull().AsObject();
        Refused(session: Full(), problem: "COUNTERS", edits:
        [
            Number(member: "RuntimeContract", value: "other"), Number(member: "NextTrigger", value: 0),
            Number(member: "NextTrigger", value: -1), Number(member: "LastZombie", value: -1),
            Number(member: "LastOrder", value: -1), Number(member: "LastNightDay", value: -1),
            Number(member: "LastNightDay", value: 2), Number(member: "LastDawnDay", value: -1),
            Number(member: "LastDawnDay", value: 2), Number(member: "LastMark", value: -1),
            Number(member: "LastMark", value: 1001), root => Rows(root: root, name: "Portals").Clear(),
        ]);
        Refused(session: SurvivorsMeleeTests.Start(), problem: "COUNTERS", edits:
        [
            Number(member: "NextTrigger", value: 1), Number(member: "LastZombie", value: 1),
            Number(member: "LastOrder", value: 1),
            Number(member: "LastDawnDay", value: 1), Number(member: "LastNightDay", value: 1),
            root =>
            {
                root["Elapsed"] = 1;
                CampSeamTests.Section(root: root, name: "Clock")["PhaseEndsAt"] = 600_000;
                Section(root: root)["LastMark"] = 1;
            },
            .. lists.Select(selector: name =>
                    (Action<JsonObject>)(root => Rows(root: root, name: name).Add(item: Row(root: full, name: name,
                            index: 0).DeepClone()))),
            Outcome(("DefeatAt", 0), ("DefeatDay", 1), ("NoSurvivors", true)),
        ]);
    }

    /// <summary>
    /// A secret in another form than the one of the game is refused, and so is one in a run without a campaign. The
    /// answer never repeats the secret.
    /// </summary>
    [Fact]
    public void CampaignChecks_WrongSecret_IsRefusedWithoutItsText()
    {
        FoundationSession full = Full();
        string secret = CampSeamTests.Root(session: full).Campaign.Secret;
        secret.Length.ShouldBe(expected: 64);
        Refused(session: full, problem: "SECRET", edits:
        [
            .. new[]
            {
                string.Empty, " ", secret[1..], secret + "0", secret.ToLowerInvariant(), secret[1..] + "G",
                secret[1..] + "|", secret[1..] + "\u0660",
            }.Select(selector: wrong => Number(member: "Secret", value: wrong)),
        ]);
        Refused(session: SurvivorsMeleeTests.Start(), problem: "SECRET", edits:
                [Number(member: "Secret", value: secret), Number(member: "Secret", value: " ")]);
        byte[] baseline = full.CaptureRunSnapshot();
        CampSeamTests.RejectEdit(session: full, baseline: baseline, edit: root => Section(root: root)["Secret"] = null);
        CampSeamTests.RejectEdit(session: full, baseline: baseline, edit: Number(member: "Secret", value: 7));
        CampSeamTests.RejectEdit(session: full, baseline: baseline, edit: root =>
                Section(root: root).Remove(propertyName: "Secret").ShouldBeTrue());
    }

    /// <summary>A portal with a time outside the run or a negative number of defenses is refused.</summary>
    [Fact]
    public void CampaignChecks_WrongPortalHistory_IsRefused()
    {
        Refused(session: Full(), problem: "PORTALS", edits:
        [
            Put(list: "Portals", index: 0, member: "DestroyedAt", value: 1001),
            Put(list: "Portals", index: 0, member: "DestroyedAt", value: -1),
            Put(list: "Portals", index: 1, member: "LastDefenseAt", value: 1001),
            Put(list: "Portals", index: 1, member: "LastDefenseAt", value: -1),
            Put(list: "Portals", index: 1, member: "Defenses", value: -1),
        ]);
    }

    /// <summary>The reader refuses a missing list inside a row, so no check sees an array that is not there.</summary>
    [Fact]
    public void CampaignChecks_NoWeightsOrMembers_AreRefused()
    {
        FoundationSession session = Full();
        byte[] baseline = session.CaptureRunSnapshot();
        CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: Input(index: 1, member: "Weights",
                value: null));
        CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: Put(list: "Orders", index: 0,
                member: "Members", value: null));
    }

    /// <summary>
    /// A wave with a wrong order, ID, kind, source, number, time or input is refused, and so are more waves than the
    /// limit.
    /// </summary>
    [Fact]
    public void CampaignChecks_ImpossibleWaves_AreRefused()
    {
        Refused(session: Full(), problem: "WAVES", edits:
        [
            root => Rows(root: root, name: "Waves").Add(item: Taken(rows: Rows(root: root, name: "Waves"), index: 0)),
            root =>
            {
                JsonNode twin = Row(root: root, name: "Waves", index: 0).DeepClone();
                twin["Trigger"] = 5;
                Rows(root: root, name: "Waves").Insert(index: 0, item: twin);
            },
            Put(list: "Waves", index: 0, member: "Kind", value: 3), Put(list: "Waves", index: 0, member: "Kind",
                    value: 2),
            Put(list: "Waves", index: 0, member: "Id", value: "wave.defense.left.portal.3.1"),
            Put(list: "Waves", index: 0, member: "Id", value: "wave.defense.left.portal.2.0"),
            Put(list: "Waves", index: 0, member: "Id", value: "wave.defense.left.portal.2.01"),
            Put(list: "Waves", index: 0, member: "Id", value: "wave.defense.left.portal.2."),
            Put(list: "Waves", index: 0, member: "Id", value: "wave.defense.left.portal.2.+1"),
            Put(list: "Waves", index: 0, member: "Id", value: "wave.defense.left.portal.2.2147483648"),
            Put(list: "Waves", index: 1, member: "Id", value: "wave.regular.x.right.portal.1"),
            Put(list: "Waves", index: 1, member: "Id", value: "wave.regular.1.right.portal.2"),
            Put(list: "Waves", index: 1, member: "Id", value: "wave.regular.right.portal.1"),
            Put(list: "Waves", index: 2, member: "Id", value: "wave.retaliation.left.portal.9.right.portal.1"),
            Put(list: "Waves", index: 2, member: "Id", value: "wave.retaliation.right.portal.1.right.portal.1"),
            Source(index: 0, source: "left.portal.9", id: "wave.defense.left.portal.9.1"),
            Source(index: 0, source: "left.portal.1", id: "wave.defense.left.portal.1.1"),
            Put(list: "Waves", index: 0, member: "Trigger", value: 1),
            Put(list: "Waves", index: 0, member: "Trigger", value: 6),
            Put(list: "Waves", index: 0, member: "Trigger", value: 0),
            Put(list: "Waves", index: 0, member: "TriggeredAt", value: 1001),
            Put(list: "Waves", index: 0, member: "TriggeredAt", value: -1),
            Put(list: "Waves", index: 0, member: "ReadyAt", value: 899),
            Put(list: "Waves", index: 0, member: "ReadyAt", value: 601_001),
            Put(list: "Waves", index: 0, member: "ReadyAt", value: long.MaxValue),
            Put(list: "Waves", index: 1, member: "StartedAt", value: 99),
            Put(list: "Waves", index: 1, member: "StartedAt", value: 1001),
            Put(list: "Waves", index: 1, member: "StartedAt", value: null),
            Put(list: "Waves", index: 1, member: "Released", value: 11),
            Put(list: "Waves", index: 1, member: "Released", value: -1),
            Input(index: 1, member: "Count", value: 0), Input(index: 1, member: "Count", value: 1001),
            Input(index: 1, member: "WindowMs", value: 0), Input(index: 1, member: "WindowMs", value: 600_001),
            Input(index: 1, member: "Stage", value: -1), Input(index: 1, member: "Stage", value: 101),
            Input(index: 1, member: "Quality", value: ""),
            Input(index: 1, member: "Weights", value: new JsonArray(50, 20, 10, 10, 5, 5)),
            Input(index: 1, member: "Weights", value: new JsonArray(50, 20, 10, 10, 5, 5, 0, 0)),
            Input(index: 1, member: "Weights", value: new JsonArray(50, 20, 10, 10, 5, 10, -5)),
            Input(index: 1, member: "Weights", value: new JsonArray(50, 20, 10, 10, 5, 5, 1)),
            Input(index: 1, member: "Weights", value: new JsonArray(int.MaxValue, int.MaxValue, 0, 0, 0, 0, 0)),
            root => Many(root: root, waves: 257, spans: 0),
            root => Crowd(root: root, waves: 11, count: 1000),
        ]);
        foreach (int released in new[] { 0, 1000 })
        {
            CampOrderTests.Seed(session: Full(), edit: root =>
            {
                Crowd(root: root, waves: 10 + (released / 1000), count: 1000);
                Put(list: "Waves", index: 0, member: "ReadyAt", value: 900)(obj: root);
                Put(list: "Waves", index: 0, member: "StartedAt", value: 900)(obj: root);
                Put(list: "Waves", index: 0, member: "Released", value: released)(obj: root);
            });
        }
    }

    /// <summary>
    /// A zombie record with a wrong order, number, body, mode, portal, direction or stop is refused.
    /// </summary>
    [Fact]
    public void CampaignChecks_ImpossibleZombies_AreRefused()
    {
        string[] wrong = ["zombie-1", "zombie-0000001", "zombie-000000", "zombie-000009", "zombie-000003",
            "zombie-000004", "survivor-02"];
        Refused(session: Full(), problem: "ZOMBIES", edits:
        [
            root => Twin(root: root, list: "Zombies", id: "zombie-000002", index: 0),
            root => Twin(root: root, list: "Zombies", id: "zombie-000001", index: 0),
            .. wrong.Select(selector: id => Put(list: "Zombies", index: 0, member: "Id", value: id)),
            Put(list: "Zombies", index: 0, member: "WaveId", value: ""),
            Put(list: "Zombies", index: 0, member: "SourceId", value: "left.portal.9"),
            Put(list: "Zombies", index: 0, member: "DestinationId", value: "left.portal.9"),
            Put(list: "Zombies", index: 0, member: "TargetId", value: ""),
            Put(list: "Zombies", index: 0, member: "Mode", value: 2),
            Put(list: "Zombies", index: 0, member: "Direction", value: 2),
            Put(list: "Zombies", index: 0, member: "Direction", value: -2),
            Put(list: "Zombies", index: 0, member: "StopX", value: 320_000.001m),
            Put(list: "Zombies", index: 0, member: "StopX", value: -320_000.001m),
        ]);
    }

    /// <summary>A side for nobody, for a zombie or in the middle is refused, and so is a wrong order.</summary>
    [Fact]
    public void CampaignChecks_ImpossibleWarriors_AreRefused()
    {
        Refused(session: Full(), problem: "WARRIORS", edits:
        [
            root => Rows(root: root, name: "Warriors").Add(item: Taken(rows: Rows(root: root, name: "Warriors"),
                    index: 0)),
            Put(list: "Warriors", index: 1, member: "SurvivorId", value: "survivor-02"),
            Put(list: "Warriors", index: 1, member: "SurvivorId", value: "survivor-99"),
            Put(list: "Warriors", index: 1, member: "SurvivorId", value: "zombie-000001"),
            Put(list: "Warriors", index: 0, member: "Side", value: 2),
            Put(list: "Warriors", index: 0, member: "Side", value: 3),
        ]);
    }

    /// <summary>
    /// A second order on a side, a wrong ID, portal, phase, member or time is refused.
    /// </summary>
    [Fact]
    public void CampaignChecks_ImpossibleOrders_AreRefused()
    {
        Refused(session: Full(), problem: "ORDERS", edits:
        [
            root =>
            {
                Twin(root: root, list: "Orders", id: "assault.left.1", index: 0);
                Row(root: root, name: "Orders", index: 0)["Members"] = new JsonArray("survivor-04");
            },
            root => Rows(root: root, name: "Orders").Add(item: Taken(rows: Rows(root: root, name: "Orders"),
                    index: 0)),
            Put(list: "Orders", index: 0, member: "Id", value: "assault.right.2"),
            Put(list: "Orders", index: 0, member: "Id", value: "assault.left.4"),
            Put(list: "Orders", index: 0, member: "Id", value: "assault.left.02"),
            Put(list: "Orders", index: 0, member: "Id", value: "assault.left.0"),
            Put(list: "Orders", index: 1, member: "Side", value: 2),
            Put(list: "Orders", index: 0, member: "PortalId", value: "left.portal.9"),
            Put(list: "Orders", index: 0, member: "PortalId", value: "right.portal.1"),
            Put(list: "Orders", index: 0, member: "Phase", value: 2),
            Put(list: "Orders", index: 0, member: "Members", value: new JsonArray()),
            Put(list: "Orders", index: 0, member: "Members", value: new JsonArray("survivor-02", "survivor-02")),
            Put(list: "Orders", index: 1, member: "Members", value: new JsonArray("survivor-02")),
            Put(list: "Orders", index: 0, member: "Members", value: new JsonArray("survivor-99")),
            Put(list: "Orders", index: 0, member: "Members", value: new JsonArray("zombie-000001")),
            Put(list: "Orders", index: 0, member: "Payer", value: ""),
            Put(list: "Orders", index: 0, member: "StartedAt", value: 1001),
            Put(list: "Orders", index: 0, member: "StartedAt", value: -1),
        ]);
    }

    /// <summary>Spans that are turned around, off the map, out of order, overlapping or too many are refused.</summary>
    [Fact]
    public void CampaignChecks_ImpossibleSpans_AreRefused()
    {
        Refused(session: Full(), problem: "EXPLORED", edits:
        [
            Put(list: "Explored", index: 0, member: "To", value: -1001),
            Put(list: "Explored", index: 0, member: "From", value: -320_001),
            Put(list: "Explored", index: 1, member: "To", value: 320_001),
            root => Rows(root: root, name: "Explored").Add(item: Taken(rows: Rows(root: root, name: "Explored"),
                    index: 0)),
            Put(list: "Explored", index: 1, member: "From", value: 5),
            root => Many(root: root, waves: 0, spans: 65),
        ]);
    }

    /// <summary>
    /// An end without its day, after the present time or without its reason is refused: a victory needs six destroyed
    /// portals, a closed card a victory, and a defeat a cause.
    /// </summary>
    [Fact]
    public void CampaignChecks_ImpossibleOutcomes_AreRefused()
    {
        Refused(session: Full(), problem: "OUTCOME", edits: [Outcome(("VictoryAt", 500), ("VictoryDay", 1))]);
        Refused(session: Won(), problem: "OUTCOME", edits:
        [
            Outcome(("VictoryDay", null)), Outcome(("VictoryAt", null)), Outcome(("VictoryAt", 1001)),
            Outcome(("VictoryAt", -1)), Outcome(("VictoryDay", 0)), Outcome(("VictoryDay", 2)),
            Outcome(("VictoryAt", null), ("VictoryDay", null)), Outcome(("DefeatAt", 1000), ("DefeatDay", 1)),
            Outcome(("DefeatAt", 1000), ("NoSurvivors", true)), Outcome(("DefeatDay", 1), ("NoSurvivors", true)),
            Outcome(("DefeatAt", 1001), ("DefeatDay", 1), ("NoSurvivors", true)),
            Outcome(("DefeatAt", 1000), ("DefeatDay", 2), ("NoSurvivors", true)),
            Outcome(("NoSurvivors", true)), Outcome(("MainDestroyed", true)),
        ]);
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
    /// Starts an ordinary run as the host does and gives the secret of its campaign and its two seeds.
    /// </summary>
    private static (string campaign, int wildlife, int succession) Seeds(string session, string secret)
    {
        RunPublication root = CampSeamTests.Root(session: FoundationSession.CreateFromResources(sessionId: session,
                playerId: "host", actorId: "actor", secret: secret, read: SurvivorsLoadTests.Resource));
        return (root.Campaign.Secret, root.Camp.Resources.WildlifeSeed, root.Succession.Seed);
    }

    /// <summary>
    /// Gives an authored run at 1,000 ms with a row in every list of the campaign. The first left portal is destroyed.
    /// The second left portal has counted the defense of its wave.
    /// Some zombie bodies have no record: they serve the edits that change an ID.
    /// </summary>
    private static FoundationSession Full()
    {
        FoundationSession session = Authored(destroyed: ["left.portal.1"]);
        session.Step(elapsedMilliseconds: 1000);
        string[] bodies = ["zombie-000000", "zombie-000001", "zombie-000002", "zombie-000009", "zombie-0000001",
            "zombie-1"];
        foreach (string id in bodies.Append(element: "zombie-000003"))
        {
            CampSafetyTests.Threat(session: session, id: id, x: 200_000, health: 1);
        }

        CampOrderTests.Seed(session: session, edit: root =>
        {
            foreach (string id in bodies)
            {
                CampSafetyTests.Survivor(root: root, id: id)["Role"] = "shambler";
            }

            JsonObject campaign = Section(root: root);
            campaign["NextTrigger"] = 6;
            campaign["LastZombie"] = 5;
            campaign["LastOrder"] = 3;
            Row(root: root, name: "Portals", index: 1)["Defenses"] = 1;
            foreach ((string name, JsonNode? rows) in JsonNode.Parse(json: """
                    {"Waves":[{"Id":"wave.defense.left.portal.2.1","Kind":0,"SourceId":"left.portal.2","Trigger":3,
                    "TriggeredAt":900,"ReadyAt":2900,"Inputs":{"Stage":0,"Count":4,"WindowMs":10000,
                    "Weights":[100,0,0,0,0,0,0],"Quality":"poor"},"StartedAt":null,"Released":0},
                    {"Id":"wave.regular.1.right.portal.1","Kind":2,"SourceId":"right.portal.1","Trigger":1,
                    "TriggeredAt":100,"ReadyAt":100,"Inputs":{"Stage":1,"Count":10,"WindowMs":180000,
                    "Weights":[50,20,10,10,5,5,0],"Quality":"poor"},"StartedAt":100,"Released":1},
                    {"Id":"wave.retaliation.left.portal.1.right.portal.1","Kind":1,"SourceId":"right.portal.1",
                    "Trigger":2,"TriggeredAt":100,"ReadyAt":100,"Inputs":{"Stage":1,"Count":10,"WindowMs":180000,
                    "Weights":[50,20,10,10,5,5,0],"Quality":"poor"},"StartedAt":null,"Released":0}],
                    "Zombies":[{"Id":"zombie-000001","WaveId":"wave.regular.1.right.portal.1",
                    "SourceId":"right.portal.1","Mode":1,"DestinationId":"left.portal.1","TargetId":"main",
                    "Direction":-1,"StopX":12.5}],
                    "Warriors":[{"SurvivorId":"survivor-02","Side":0},{"SurvivorId":"survivor-03","Side":1}],
                    "Orders":[{"Id":"assault.left.2","Side":0,"PortalId":"left.portal.1","Phase":1,
                    "Members":["survivor-02"],"Payer":"survivor-01","StartedAt":500},
                    {"Id":"assault.right.3","Side":1,"PortalId":"right.portal.1","Phase":0,
                    "Members":["survivor-03"],"Payer":"survivor-01","StartedAt":600}],
                    "Explored":[{"From":-1000,"To":5},{"From":7,"To":900}]}
                    """).ShouldNotBeNull().AsObject())
            {
                campaign[name] = rows.ShouldNotBeNull().DeepClone();
            }
        });
        return session;
    }

    /// <summary>Gives an authored run at 1,000 ms that is won, with a closed card.</summary>
    private static FoundationSession Won()
    {
        FoundationSession session = Authored(destroyed: ["left.portal.1", "left.portal.2", "left.portal.3",
            "right.portal.1", "right.portal.2", "right.portal.3"]);
        session.Step(elapsedMilliseconds: 1000);
        CampOrderTests.Seed(session: session, edit: Outcome(("VictoryAt", 500), ("VictoryDay", 1),
                ("Dismissed", true)));
        return session;
    }

    /// <summary>
    /// Tries each edit on the captured state of the session. Each one must be refused with this problem, and the
    /// session must keep its root and its bytes.
    /// </summary>
    private static void Refused(FoundationSession session, string problem, Action<JsonObject>[] edits)
    {
        byte[] baseline = session.CaptureRunSnapshot();
        foreach (Action<JsonObject> edit in edits)
        {
            CampSeamTests.RejectEdit(session: session, baseline: baseline, edit: edit,
                    problem: "RUN_SNAPSHOT_CAMPAIGN_" + problem);
        }
    }

    /// <summary>Restores the captured state into a new session and compares the bytes.</summary>
    private static void Repeats(FoundationSession session)
    {
        byte[] captured = session.CaptureRunSnapshot();
        Restored(data: captured).CaptureRunSnapshot().ShouldBe(expected: captured);
    }

    private static Action<JsonObject> Number(string member, JsonNode value)
    {
        return root => Section(root: root)[member] = value;
    }

    private static Action<JsonObject> Put(string list, int index, string member, JsonNode? value)
    {
        return root => Row(root: root, name: list, index: index)[member] = value;
    }

    private static Action<JsonObject> Input(int index, string member, JsonNode? value)
    {
        return root => Row(root: root, name: "Waves", index: index)["Inputs"].ShouldNotBeNull()[member] = value;
    }

    /// <summary>Moves a wave to another source together with its ID, so only the source is wrong.</summary>
    private static Action<JsonObject> Source(int index, string source, string id)
    {
        return root =>
        {
            Put(list: "Waves", index: index, member: "SourceId", value: source)(obj: root);
            Put(list: "Waves", index: index, member: "Id", value: id)(obj: root);
        };
    }

    private static Action<JsonObject> Outcome(params (string member, JsonNode? value)[] members)
    {
        return root =>
        {
            JsonNode outcome = Section(root: root)["Outcome"].ShouldNotBeNull();
            foreach ((string member, JsonNode? value) in members)
            {
                outcome[member] = value;
            }
        };
    }

    /// <summary>Puts a copy of the first row with another ID into its list.</summary>
    private static void Twin(JsonObject root, string list, string id, int index)
    {
        JsonNode twin = Row(root: root, name: list, index: 0).DeepClone();
        twin["Id"] = id;
        Rows(root: root, name: list).Insert(index: index, item: twin);
    }

    /// <summary>Replaces the waves and the spans by the given numbers of valid ones.</summary>
    private static void Many(JsonObject root, int waves, int spans)
    {
        JsonNode wave = Row(root: root, name: "Waves", index: 0).DeepClone();
        Section(root: root)["NextTrigger"] = waves + 1;
        Row(root: root, name: "Portals", index: 1)["Defenses"] = waves;
        Section(root: root)["Waves"] = new JsonArray(items: [.. Enumerable.Range(start: 1, count: waves)
                .Select(selector: number => (number, id: "wave.defense.left.portal.2." + number.ToString(
                        provider: CultureInfo.InvariantCulture)))
                .OrderBy(keySelector: row => row.id, comparer: StringComparer.Ordinal).Select(selector: row =>
                {
                    JsonNode next = wave.DeepClone();
                    next["Id"] = row.id;
                    next["Trigger"] = row.number;
                    return next;
                })]);
        Section(root: root)["Explored"] = new JsonArray(items: [.. Enumerable.Range(start: 0, count: spans)
                .Select(selector: number => new JsonObject { ["From"] = number * 10, ["To"] = (number * 10) + 5 })]);
    }

    /// <summary>Replaces the waves by valid ones of one size.</summary>
    private static void Crowd(JsonObject root, int waves, int count, int spans = 0)
    {
        Many(root: root, waves: waves, spans: spans);
        for (int index = 0; index < waves; index++)
        {
            Input(index: index, member: "Count", value: count)(obj: root);
        }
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
