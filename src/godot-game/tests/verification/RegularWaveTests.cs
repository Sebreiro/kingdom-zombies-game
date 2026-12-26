using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json.Nodes;
using KingdomZombies.Core;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Campaign.Loadout;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the waves of the night: which portals send one, when its zombies come, and what a dawn or the loss of the
/// portal does to it.
/// </summary>
[Trait("Tier", "1")]
public sealed class RegularWaveTests
{
    /// <summary>
    /// A played run gets its first zombies at the second dusk: one wave on each side, six zombies in 90 s, each with
    /// its body, contact, record and belongings. A restore in the middle ends with the same run. The first ones fight
    /// at the camp before the end, so each one is checked 15 s after its release.
    /// </summary>
    [Fact]
    public void NightTwo_Tracer_ReleasesOneWavePerSide()
    {
        FoundationSession session = CampaignRootTests.Authored();
        Walk(session: session, to: 900_000);
        Walk(session: session, to: Dusk - 1);
        RunCampaign quiet = Root(session: session).Campaign;
        (quiet.Waves.Length, quiet.Zombies.Length).ShouldBe(expected: (0, 0));
        session.Step(elapsedMilliseconds: 1);
        RunPublication root = Root(session: session);
        root.Campaign.Waves.Select(selector: wave => (wave.Id, wave.StartedAt, wave.Released)).ShouldBe(expected:
                [(Left, Dusk, 1), (Right, Dusk, 1)]);
        root.Campaign.Zombies.Select(selector: row => (row.Id, row.WaveId, row.SourceId)).ShouldBe(expected:
                [("zombie-000001", Left, "left.portal.1"), ("zombie-000002", Right, "right.portal.1")]);
        foreach (ZombieRecord record in root.Campaign.Zombies)
        {
            Complete(root: root, record: record, index: 0, released: true);
        }

        Valid(root: root);
        Follow(session: session, index: 0);
        Root(session: session).Campaign.Zombies.Length.ShouldBe(expected: 4);
        Follow(session: session, index: 1);
        byte[] captured = session.CaptureRunSnapshot();
        FoundationSession restored = CampSeamTests.Load(data: captured);
        restored.CaptureRunSnapshot().ShouldBe(expected: captured);
        foreach (FoundationSession run in new[] { session, restored })
        {
            Follow(session: run, index: 2);
            Follow(session: run, index: 3);
            Follow(session: run, index: 4);
            Root(session: run).Campaign.Zombies.Length.ShouldBe(expected: 12);
            Root(session: run).Campaign.Waves.Length.ShouldBe(expected: 2);
            Follow(session: run, index: 5);
        }

        root = Root(session: session);
        root.Campaign.Waves.ShouldBeEmpty();
        root.Campaign.Zombies.Length.ShouldBe(expected: 12);
        foreach (ZombieRecord record in root.Campaign.Zombies)
        {
            Placed(root: root, record: record, released: false);
        }

        Valid(root: root);
        restored.CaptureRunSnapshot().ShouldBe(expected: session.CaptureRunSnapshot());
    }

    /// <summary>
    /// The nearest living portal of each side counts, the nearest first. Equal distances are decided by the ID, and
    /// the place of the main building or of a zombie decides what is near.
    /// </summary>
    [Fact]
    public void NearestPortals_EachCase_PicksOnePerSide()
    {
        RunPublication root = ReleaseQueueTests.Start(at: ReleaseQueueTests.Noon);
        CampTerritoryState map = root.Camp.Territory;
        string[] Of(long mainX, params string[] destroyed)
        {
            return [.. NearestPortals.Of(campaign: Destroyed(campaign: root.Campaign, ids: destroyed), territory: map,
                    mainX: mainX)];
        }

        Of(mainX: 0).ShouldBe(expected: ["left.portal.1", "right.portal.1"]);
        Of(mainX: 1).ShouldBe(expected: ["right.portal.1", "left.portal.1"]);
        Of(mainX: 0, destroyed: "left.portal.1").ShouldBe(expected: ["right.portal.1", "left.portal.2"]);
        Of(mainX: 0, destroyed: ["right.portal.1", "right.portal.2"]).ShouldBe(expected:
                ["left.portal.1", "right.portal.3"]);
        Of(mainX: 0, destroyed: ["left.portal.1", "left.portal.2", "left.portal.3"]).ShouldBe(expected:
                ["right.portal.1"]);
        Of(mainX: 0, destroyed: [.. map.Portals.Select(selector: portal => portal.Id)]).ShouldBeEmpty();
        var twins = new CampTerritoryState(portals: [.. map.Portals.Reverse().Select(selector: portal =>
                new TerritoryPortal(id: portal.Id, side: portal.Side, x: portal.Side == SiteSide.Left ? -5 : 5,
                        active: portal.Active))], clearings: map.Clearings);
        NearestPortals.Of(campaign: root.Campaign, territory: twins, mainX: 0).ShouldBe(expected:
                ["left.portal.1", "right.portal.1"]);

        long middle = map.Portals.Single(predicate: portal => portal.Id is "left.portal.2").X;
        string? On(SiteSide side, decimal x, params string[] destroyed)
        {
            return NearestPortals.On(campaign: Destroyed(campaign: root.Campaign, ids: destroyed), territory: map,
                    side: side, x: x);
        }

        On(side: SiteSide.Left, x: 0).ShouldBe(expected: "left.portal.1");
        On(side: SiteSide.Left, x: middle + 0.5m).ShouldBe(expected: "left.portal.2");
        On(side: SiteSide.Right, x: middle).ShouldBe(expected: "right.portal.1");
        On(side: SiteSide.Left, x: middle, destroyed: "left.portal.2").ShouldBe(expected: "left.portal.1");
        On(side: SiteSide.Left, x: 0, destroyed: ["left.portal.1", "left.portal.2", "left.portal.3"]).ShouldBeNull();
    }

    /// <summary>
    /// E058: the first night has no wave. One millisecond before the second dusk there is none; at the dusk the nearest
    /// portal of each side has one with the values of the stage row, and the four farther portals have none.
    /// </summary>
    [Fact]
    public void Phase08_E058_FirstWaves_ComeInTheSecondNight()
    {
        RunPublication first = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: 599_999), now: 600_000);
        (first.Campaign.LastNightDay, first.Campaign.Waves.Length, first.Campaign.LastZombie).ShouldBe(
                expected: (1, 0, 0));
        RunPublication before = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: Dusk - 1000),
                now: Dusk - 1);
        before.Campaign.Waves.ShouldBeEmpty();
        RunPublication root = ReleaseQueueTests.Settle(root: before, now: Dusk);
        root.Campaign.Waves.Select(selector: wave => (wave.Id, wave.Kind, wave.SourceId, wave.Trigger)).ShouldBe(
                expected:
                [
                    (Left, WaveKind.Regular, "left.portal.1", 1), (Right, WaveKind.Regular, "right.portal.1", 2),
                ]);
        root.Campaign.NextTrigger.ShouldBe(expected: 3);
        foreach (CampaignWave wave in root.Campaign.Waves)
        {
            (wave.TriggeredAt, wave.ReadyAt, wave.StartedAt).ShouldBe(expected: (Dusk, Dusk, Dusk));
            (wave.Inputs.Stage, wave.Inputs.Count, wave.Inputs.WindowMs, wave.Inputs.Quality).ShouldBe(
                    expected: (0, 6, 90_000, "Q0"));
            wave.Inputs.Weights.ShouldBe(expected: [75, 20, 0, 0, 0, 5, 0]);
        }
    }

    /// <summary>
    /// E059: without the first right portal the right wave comes from the second one. The two nearest portals are 100 u
    /// away on both sides, and they are still two waves.
    /// </summary>
    [Fact]
    public void Phase08_E059_NextPortalOfASide_TakesOver()
    {
        RunPublication root = ReleaseQueueTests.Start(at: Dusk - 1);
        root.Camp.Territory.Portals.Where(predicate: portal => portal.Id is "left.portal.1" or "right.portal.1")
                .Select(selector: portal => portal.X).Order().ShouldBe(expected: [-100_000L, 100_000L]);
        Sources(root: ReleaseQueueTests.Settle(root: root, now: Dusk)).ShouldBe(expected:
                ["left.portal.1", "right.portal.1"]);
        Sources(root: ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: Dusk - 1,
                destroyed: ["right.portal.1"]), now: Dusk)).ShouldBe(expected: ["left.portal.1", "right.portal.2"]);
    }

    /// <summary>
    /// E060: a side without a living portal sends nothing, no portal at all sends nothing, and the night still counts.
    /// A run without an authored camp keeps its empty campaign.
    /// </summary>
    [Fact]
    public void Phase08_E060_NoLivingPortal_SendsNothing()
    {
        string[] right = ["right.portal.1", "right.portal.2", "right.portal.3"];
        RunPublication side = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: Dusk - 1, destroyed: right),
                now: Dusk);
        Sources(root: side).ShouldBe(expected: ["left.portal.1"]);
        side.Campaign.LastNightDay.ShouldBe(expected: 2);
        RunPublication none = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: Dusk - 1,
                destroyed: [.. right, "left.portal.1", "left.portal.2", "left.portal.3"]), now: Dusk + 90_000);
        (none.Campaign.Waves.Length, none.Campaign.LastZombie, none.Campaign.NextTrigger, none.Campaign.LastNightDay)
                .ShouldBe(expected: (0, 0, 1, 2));

        FoundationSession plain = SurvivorsMeleeTests.Start();
        plain.Step(elapsedMilliseconds: Dusk + 1);
        Root(session: plain).Campaign.ShouldBeSameAs(expected: RunCampaign.Empty);
        Root(session: plain).Population.Survivors.ShouldAllBe(elementPredicate: row => !row.Hostile);
        var frame = new CampaignFrame(moment: CampaignRootTests.Moment(root: Root(session: plain), duration: 0));
        RegularWaves.Nightfall(frame: frame, day: 2, at: Dusk).ShouldBeSameAs(expected: frame);
    }

    /// <summary>
    /// E061: a portal that falls after three of six spawns sends no more. The three living zombies keep everything, no
    /// other portal takes the rest, and in the next night the next living portal of that side sends the wave.
    /// </summary>
    [Fact]
    public void Phase08_E061_LostSource_SendsNoMore()
    {
        RunPublication root = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: Dusk - 1),
                now: Dusk + 30_000);
        string[] living = [.. root.Campaign.Zombies.Where(predicate: row => row.WaveId is Right).Select(
                selector: row => row.Id)];
        living.ShouldBe(expected: ["zombie-000002", "zombie-000004", "zombie-000006"]);
        RunPublication lost = ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(root: root), edit: json =>
        {
            JsonObject portal = CampaignRootTests.Row(root: json, name: "Portals", index: 3);
            portal["Id"].ShouldNotBeNull().GetValue<string>().ShouldBe(expected: "right.portal.1");
            portal["Health"] = 0;
            portal["DestroyedAt"] = Dusk + 30_000;
            _ = CampaignRootTests.Taken(rows: CampaignRootTests.Rows(root: json, name: "Waves"), index: 1);
            CampSeamTests.Rows(root: json, section: "Territory", name: "Portals").Single(predicate: row =>
                    row.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<string>() is "right.portal.1")
                    .ShouldNotBeNull()["Active"] = false;
        });
        RunPublication night = ReleaseQueueTests.Settle(root: lost, now: Dusk + 90_000);
        night.Campaign.Waves.ShouldBeEmpty();
        night.Campaign.Zombies.CountBy(keySelector: row => row.WaveId, keyComparer: StringComparer.Ordinal)
                .ToDictionary(comparer: StringComparer.Ordinal).ShouldBe(expected: new Dictionary<string, int>(
                        comparer: StringComparer.Ordinal)
                {
                    [Left] = 6,
                    [Right] = 3,
                }, ignoreOrder: true);
        foreach (string id in living)
        {
            night.Population.Survivors.Single(predicate: row => Equal(left: row.Id, right: id)).ShouldBe(
                    expected: root.Population.Survivors.Single(predicate: row => Equal(left: row.Id, right: id)));
            Belongings(inventory: night.Inventory, id: id).ShouldBe(expected: Belongings(inventory: root.Inventory,
                    id: id));
        }

        RunPublication next = ReleaseQueueTests.Settle(root: night, now: Dusk + 900_000);
        next.Campaign.Waves.Select(selector: wave => wave.Id).ShouldBe(expected:
                ["wave.regular.3.left.portal.1", "wave.regular.3.right.portal.2"]);
    }

    /// <summary>
    /// E062: the zombies of a wave come at start + i * window / count, rounded down. A step that crosses the dusk
    /// starts the wave at the dusk and not at an end of the step.
    /// </summary>
    [Fact]
    public void Phase08_E062_SpawnTimes_AreExact()
    {
        RunPublication root = ReleaseQueueTests.Settle(root: ReleaseQueueTests.Start(at: Dusk - 10), now: Dusk + 6);
        root.Campaign.Waves.Select(selector: wave => (wave.StartedAt, wave.Released)).ShouldBe(expected:
                [(Dusk, 1), (Dusk, 1)]);
        ReleaseQueueTests.Times(root: root, duration: 90_000).Where(predicate: row => row.wave is Left).Select(
                selector: row => row.at + 6).ShouldBe(expected: [15_000, 30_000, 45_000, 60_000, 75_000]);
        RunPublication seven = ReleaseQueueTests.Queued(waves: [ReleaseQueueTests.Wave(kind: WaveKind.Regular,
                trigger: 1, count: 7, window: 90_000)]);
        ReleaseQueueTests.Times(root: seven, duration: 90_000).Select(selector: row => row.at).ShouldBe(expected:
                [0, 12_857, 25_714, 38_571, 51_428, 64_285, 77_142]);
    }

    /// <summary>
    /// E063: the same dusk settled again, the rule called again, a step of 0 ms and a restore exactly at the dusk give
    /// no second wave for that day and portal.
    /// </summary>
    [Fact]
    public void Phase08_E063_RepeatedDusk_StartsNoSecondWave()
    {
        RunPublication before = ReleaseQueueTests.Start(at: Dusk - 1);
        RunPublication root = ReleaseQueueTests.Settle(root: before, now: Dusk);
        var frame = new CampaignFrame(moment: ReleaseQueueTests.MomentOf(root: root, now: Dusk));
        RegularWaves.Nightfall(frame: frame, day: 2, at: Dusk).ShouldBeSameAs(expected: frame);
        CampaignMoment again = ReleaseQueueTests.MomentOf(root: before, now: Dusk, campaign: root.Campaign);
        CampaignClock.Cross(frame: new CampaignFrame(moment: again)).Campaign.ShouldBeSameAs(expected: root.Campaign);
        ReleaseQueueTests.Same(first: ReleaseQueueTests.Settle(root: root, now: Dusk), second: root);
        RunPublication restored = ReleaseQueueTests.Restored(data: ReleaseQueueTests.Bytes(root: root));
        foreach (RunPublication run in new[] { root, restored })
        {
            RunPublication after = ReleaseQueueTests.Settle(root: run, now: Dusk + 200_000);
            after.Campaign.LastZombie.ShouldBe(expected: 12);
            after.Campaign.NextTrigger.ShouldBe(expected: 3);
            after.Campaign.Waves.ShouldBeEmpty();
        }
    }

    /// <summary>
    /// E064: when both sides spawn at the same instant, the left portal comes first by its ID. The numbers are the same
    /// for one step and for many.
    /// </summary>
    [Fact]
    public void Phase08_E064_EqualInstants_FollowThePortalId()
    {
        RunPublication start = ReleaseQueueTests.Start(at: Dusk - 1);
        RunPublication whole = ReleaseQueueTests.Settle(root: start, now: Dusk + 90_000);
        whole.Campaign.Zombies.Select(selector: row => row.WaveId).ShouldBe(expected: Enumerable.Repeat(
                element: (string[])[Left, Right], count: 6).SelectMany(selector: pair => pair));
        foreach (long length in new long[] { 7_013, 15_000, 45_000 })
        {
            RunPublication split = start;
            while (split.ElapsedMilliseconds < Dusk + 90_000)
            {
                split = ReleaseQueueTests.Settle(root: split, now: Math.Min(val1: split.ElapsedMilliseconds + length,
                        val2: Dusk + 90_000));
            }

            ReleaseQueueTests.Same(first: split, second: whole);
        }
    }

    /// <summary>
    /// A regular wave that has two of six zombies out at the dawn ends there, and they stay. The source is free at the
    /// dawn, so the waiting defense wave starts exactly then and the retaliation after it. A spawn that is due exactly
    /// at the dawn does not happen.
    /// </summary>
    [Theory]
    [InlineData(1_775_000)]
    [InlineData(1_770_000)]
    public void Dawn_UnspawnedRegularWork_Expires(long started)
    {
        RunPublication root = ReleaseQueueTests.With(root: ReleaseQueueTests.Start(at: started - 10_000), waves:
        [
            ReleaseQueueTests.Wave(kind: WaveKind.Regular, trigger: 1, count: 6, window: 90_000, at: Dusk),
            Wave(kind: WaveKind.Defense, trigger: 2, ready: started - 10_000, window: 10_000) with
            {
                StartedAt = started - 10_000,
            },
            Wave(kind: WaveKind.Defense, trigger: 3, ready: 1_795_000, window: 10_000, number: 2),
            Wave(kind: WaveKind.Retaliation, trigger: 4, ready: 1_780_000, window: 60_000),
        ]);
        RunPublication before = ReleaseQueueTests.Settle(root: root, now: Dawn - 1);
        before.Campaign.Waves.Single(predicate: wave => wave.Kind == WaveKind.Regular).StartedAt.ShouldBe(
                expected: started);
        Released(root: before, wave: Right).ShouldBe(expected: 2);
        foreach (RunPublication run in new[] { before, root })
        {
            RunPublication dawn = ReleaseQueueTests.Settle(root: run, now: Dawn);
            Released(root: dawn, wave: Right).ShouldBe(expected: 2);
            dawn.Campaign.Waves.Select(selector: wave => (wave.Id, wave.StartedAt)).ShouldBe(expected:
            [
                ("wave.defense.right.portal.1.2", Dawn), (ReleaseQueueTests.Retaliation, null),
            ]);
            RunPublication day = ReleaseQueueTests.Settle(root: dawn, now: Dawn + 10_000);
            day.Campaign.Waves.ShouldHaveSingleItem().StartedAt.ShouldBe(expected: Dawn + 10_000);
            RunPublication end = ReleaseQueueTests.Settle(root: day, now: Dawn + 70_000);
            Released(root: end, wave: Right).ShouldBe(expected: 2);
            end.Campaign.Zombies.Length.ShouldBe(expected: 20);
            end.Campaign.Waves.ShouldBeEmpty();
            Valid(root: end);
        }
    }

    /// <summary>
    /// A regular wave that is still waiting at the dawn ends too, and the running defense wave goes on.
    /// </summary>
    [Fact]
    public void Dawn_WaitingRegularWave_ExpiresBehindARunningOne()
    {
        RunPublication root = ReleaseQueueTests.With(root: ReleaseQueueTests.Start(at: 1_795_000), waves:
        [
            ReleaseQueueTests.Wave(kind: WaveKind.Regular, trigger: 1, count: 6, window: 90_000, at: Dusk),
            Wave(kind: WaveKind.Defense, trigger: 2, ready: 1_795_000, window: 10_000) with { StartedAt = 1_795_000 },
            Wave(kind: WaveKind.Retaliation, trigger: 3, ready: 1_796_000, window: 60_000),
        ]);
        RunPublication dawn = ReleaseQueueTests.Settle(root: root, now: Dawn);
        dawn.Campaign.Waves.Select(selector: wave => (wave.Kind, wave.ReadyAt, wave.StartedAt)).ShouldBe(expected:
        [
            (WaveKind.Defense, 1_795_000, 1_795_000), (WaveKind.Retaliation, 1_796_000, null),
        ]);
        RunPublication after = ReleaseQueueTests.Settle(root: dawn, now: Dawn + 5000);
        after.Campaign.Waves.ShouldHaveSingleItem().StartedAt.ShouldBe(expected: Dawn + 5000);
        Released(root: after, wave: Right).ShouldBe(expected: 0);
    }

    /// <summary>A regular wave with all zombies out holds its source over the dawn until its window ends.</summary>
    [Fact]
    public void Dawn_ReleasedWave_StaysBusy()
    {
        RunPublication root = ReleaseQueueTests.With(root: ReleaseQueueTests.Start(at: 1_720_000), waves:
        [
            ReleaseQueueTests.Wave(kind: WaveKind.Regular, trigger: 1, count: 6, window: 90_000, at: 1_720_000),
            Wave(kind: WaveKind.Defense, trigger: 2, ready: 1_730_000, window: 10_000),
        ]);
        RunPublication dawn = ReleaseQueueTests.Settle(root: root, now: Dawn + 9999);
        dawn.Campaign.Waves.Select(selector: wave => (wave.Kind, wave.StartedAt, wave.Released)).ShouldBe(expected:
        [
            (WaveKind.Defense, null, 0), (WaveKind.Regular, 1_720_000, 6),
        ]);
        CampaignWave next = ReleaseQueueTests.Settle(root: dawn, now: Dawn + 10_000).Campaign.Waves
                .ShouldHaveSingleItem();
        (next.Kind, next.StartedAt).ShouldBe(expected: (WaveKind.Defense, Dawn + 10_000));
    }

    /// <summary>The dusk of day 2, which brings the first waves.</summary>
    internal const long Dusk = 1_500_000;

    /// <summary>The dawn after <see cref="Dusk"/>.</summary>
    internal const long Dawn = 1_800_000;

    internal const string Left = "wave.regular.2.left.portal.1";
    internal const string Right = "wave.regular.2.right.portal.1";

    /// <summary>
    /// Describes everything that a survivor wears and carries, in the order of the item IDs. A cell names the place of
    /// its container in this list, so the text does not depend on the IDs.
    /// </summary>
    internal static string[] Belongings(RunInventory inventory, string id)
    {
        List<InventoryItem> owned = [];
        foreach (InventoryItem item in inventory.Items.OrderBy(keySelector: item => item.Id))
        {
            if (item.Location is Equipment worn ? Equal(left: worn.SurvivorId, right: id) : item.Location
                    is ContainerCell cell && owned.Exists(match: row => row.Id == cell.ContainerId))
            {
                owned.Add(item: item);
            }
        }

        return [.. owned.Select(selector: item => FormattableString.Invariant(
                formattable: $"{item.DefinitionId}|{item.Quantity}|{item.Condition}|") + (item.Location switch
                {
                    Equipment worn => worn.Slot,
                    ContainerCell cell => FormattableString.Invariant(
                            formattable: $"{owned.FindIndex(match: row => row.Id == cell.ContainerId) + 1}:")
                            + FormattableString.Invariant(formattable: $"{cell.X},{cell.Y},{cell.Rotated}"),
                    _ => "?",
                }))];
    }

    /// <summary>Asserts that every item of a run is at an allowed place and belongs to one owner.</summary>
    internal static void Valid(RunPublication root)
    {
        RunInventoryRules.IsValid(inventory: root.Inventory, definitions: root.Definitions,
                population: root.Population).ShouldBeTrue();
    }

    /// <summary>
    /// Draws one zombie again: the first draw of its stream picks the type from the weights, and the rest gives its
    /// belongings of a quality. Asserts that the zombie has exactly these belongings, and gives the type.
    /// </summary>
    internal static string Drawn(RunPublication root, ZombieRecord record, int index, WeightTable weights,
            string quality)
    {
        ReplayRandom random = SpawnRandom.For(secret: root.Campaign.Secret,
                contract: ReplayRandom.PinnedRuntimeContract, waveId: record.WaveId, index: index);
        string archetype = root.Definitions.Campaign.Zombies.Order[weights.Pick(roll: (int)(random.Draw() % 100))];
        ImmutableArray<InventoryItem> lot = ZombieBelongings.Generate(definitions: root.Definitions,
                archetypeId: archetype, quality: quality, random: random, zombieId: record.Id);
        Belongings(inventory: root.Inventory, id: record.Id).ShouldBe(expected: Belongings(
                inventory: root.Inventory.WithItems(items: lot, nextItemId: lot.Length + 1), id: record.Id));
        return archetype;
    }

    private static CampaignWave Wave(WaveKind kind, long trigger, long ready, long window, int number = 1)
    {
        return ReleaseQueueTests.Wave(kind: kind, trigger: trigger, count: 6, window: window, number: number,
                at: Dusk) with
        { TriggeredAt = ready, ReadyAt = ready };
    }

    /// <summary>Steps a session to an instant with steps of at most 15 s.</summary>
    private static void Walk(FoundationSession session, long to)
    {
        while (Root(session: session).ElapsedMilliseconds < to)
        {
            session.Step(elapsedMilliseconds: Math.Min(val1: to - Root(session: session).ElapsedMilliseconds,
                    val2: 15_000));
        }
    }

    /// <summary>Steps to 15 s after the release of a pair of zombies, one of each side, and checks both.</summary>
    private static void Follow(FoundationSession session, int index)
    {
        Walk(session: session, to: Dusk + (index + 1) * 15_000);
        RunPublication root = Root(session: session);
        foreach (ZombieRecord record in root.Campaign.Zombies.Skip(count: index * 2).Take(count: 2))
        {
            Complete(root: root, record: record, index: index, released: false);
        }
    }

    /// <summary>
    /// Checks one zombie of the played run: the first draw of its stream is the type, and the rest gives exactly its
    /// belongings. It is rested and looks at the camp.
    /// </summary>
    private static void Complete(RunPublication root, ZombieRecord record, int index, bool released)
    {
        string archetype = Drawn(root: root, record: record, index: index, quality: "Q0",
                weights: root.Definitions.Campaign.Progression.Stages[0].Weights);
        RunSurvivor body = root.Population.Survivors.Single(predicate: row => Equal(left: row.Id, right: record.Id));
        int side = record.WaveId is Left ? -1 : 1;
        (body.Role, body.Hostile, body.Facing, body.Health, body.Stamina, body.HeightSubunits).ShouldBe(expected:
                (archetype, true, -side, root.Definitions.Campaign.Zombies.Archetypes[archetype].Health, 100, 0));
        Placed(root: root, record: record, released: released);
    }

    /// <summary>
    /// Checks that a zombie of the played run attacks, and its place: at its release it stands outside its portal, and
    /// later it is between there and the main building.
    /// </summary>
    private static void Placed(RunPublication root, ZombieRecord record, bool released)
    {
        RunSurvivor body = root.Population.Survivors.Single(predicate: row => Equal(left: row.Id, right: record.Id));
        int side = record.WaveId is Left ? -1 : 1;
        decimal away = side * (root.World.Origin.X + body.PositionSubunitsExact - root.World.MainBuilding.X);
        if (released)
        {
            away.ShouldBe(expected: 102_000);
        }
        else
        {
            away.ShouldBeGreaterThan(expected: 0);
            away.ShouldBeLessThan(expected: 102_000);
        }

        root.World.Hostiles.Single(predicate: row => Equal(left: row.Id, right: record.Id)).Contact.ShouldBe(
                expected: root.World.ActorContact(survivor: body));
        (record.Mode, record.DestinationId).ShouldBe(expected: (ZombieMode.Attack, null));
    }

    private static RunCampaign Destroyed(RunCampaign campaign, string[] ids)
    {
        return campaign.WithPortals(portals: [.. campaign.Portals.Select(selector: portal => ids.Contains(
                value: portal.Id, comparer: StringComparer.Ordinal) ? portal with { Health = 0, DestroyedAt = 1 }
                : portal)]);
    }

    private static string[] Sources(RunPublication root)
    {
        return [.. root.Campaign.Waves.Select(selector: wave => wave.SourceId)];
    }

    private static int Released(RunPublication root, string wave)
    {
        return root.Campaign.Zombies.Count(predicate: row => Equal(left: row.WaveId, right: wave));
    }

    private static bool Equal(string left, string right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }

    private static RunPublication Root(FoundationSession session)
    {
        return CampSeamTests.Root(session: session);
    }
}
