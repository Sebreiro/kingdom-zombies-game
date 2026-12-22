using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Campaign.Portals;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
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
