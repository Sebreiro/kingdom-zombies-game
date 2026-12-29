using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Campaign;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the release of the waves: the exact spawn times, one wave at a time for each portal, the priority of the
/// kinds, and the same result for every step length.
/// </summary>
[Trait("Tier", "1")]
public sealed class ReleaseQueueTests
{
    /// <summary>
    /// E080: a source is free at the end of the window and not at the last spawn. Six zombies in 10,000 ms spawn last
    /// after 8,333 ms, and the next wave starts after 10,000 ms, not one millisecond earlier.
    /// </summary>
    [Fact]
    public void Phase08_E080_Source_IsFreeAtTheEndOfTheWindow()
    {
        RunPublication root = Queued(waves:
        [
            Wave(kind: WaveKind.Defense, trigger: 1, count: 6, window: 10_000, number: 1),
            Wave(kind: WaveKind.Defense, trigger: 2, count: 6, window: 10_000, number: 2),
        ]);
        (long at, string wave)[] times = Times(root: root, duration: 20_000);
        times.Take(count: 7).ShouldBe(expected:
        [
            (0, First), (1666, First), (3333, First), (5000, First), (6666, First),
            (8333, First), (10_000, Second),
        ]);
        times.Length.ShouldBe(expected: 12);
        RunPublication before = Settle(root: root, now: Noon + 9999);
        before.Campaign.Waves.Select(selector: wave => (wave.Id, wave.StartedAt, wave.Released)).ShouldBe(expected:
        [
            (First, Noon, 6), (Second, null, 0),
        ]);
        CampaignWave next = Settle(root: before, now: Noon + 10_000).Campaign.Waves.ShouldHaveSingleItem();
        (next.Id, next.StartedAt, next.Released).ShouldBe(expected: (Second, Noon + 10_000, 1));
    }

    /// <summary>
    /// E081: waves of one kind that are ready together start in the order of their triggers, whatever their IDs say. A
    /// defense wave that is ready 1 ms after the source became free holds back no ready regular wave.
    /// </summary>
    [Fact]
    public void Phase08_E081_EqualWaves_StartInTriggerOrder()
    {
        RunPublication equal = Queued(waves:
        [
            Wave(kind: WaveKind.Defense, trigger: 3, count: 1, window: 1000, number: 1),
            Wave(kind: WaveKind.Defense, trigger: 1, count: 1, window: 1000, number: 3),
            Wave(kind: WaveKind.Defense, trigger: 2, count: 1, window: 1000, number: 2),
        ]);
        Times(root: equal, duration: 5000).ShouldBe(expected:
        [
            (0, Third), (1000, Second), (2000, First),
        ]);
        RunPublication late = Queued(waves:
        [
            Wave(kind: WaveKind.Retaliation, trigger: 1, count: 1, window: 1000),
            Wave(kind: WaveKind.Regular, trigger: 2, count: 1, window: 1000),
            Wave(kind: WaveKind.Defense, trigger: 3, count: 1, window: 1000, ready: 1001),
        ]);
        Times(root: late, duration: 5000).ShouldBe(expected: [(0, Retaliation), (1000, Regular), (2000, First)]);
        RunPublication ready = Queued(waves:
        [
            Wave(kind: WaveKind.Retaliation, trigger: 1, count: 1, window: 1000),
            Wave(kind: WaveKind.Regular, trigger: 2, count: 1, window: 1000),
            Wave(kind: WaveKind.Defense, trigger: 3, count: 1, window: 1000, ready: 1000),
        ]);
        Times(root: ready, duration: 5000).ShouldBe(expected: [(0, Retaliation), (1000, First), (2000, Regular)]);
    }

    /// <summary>E082: without a wave, or when nothing is due, the queue gives back the same instances.</summary>
    [Fact]
    public void Phase08_E082_NothingDue_KeepsEveryInstance()
    {
        RunPublication empty = Start(at: Noon);
        RunPublication waiting = Queued(waves: [Wave(kind: WaveKind.Defense, trigger: 1, count: 6, window: 10_000,
                ready: 2000)]);
        RunPublication running = Settle(root: Queued(waves: [Wave(kind: WaveKind.Defense, trigger: 1, count: 6,
                window: 10_000)]), now: Noon + 1);
        running.Campaign.Waves.Single().Released.ShouldBe(expected: 1);
        foreach ((RunPublication root, long until) in new[]
        {
            (empty, Noon + 1000), (waiting, Noon + 1999), (running, Noon + 1665),
        })
        {
            CampaignFrame frame = Frame(root: root);
            ReleaseQueue.Release(frame: frame, until: until, inclusive: true).ShouldBeSameAs(expected: frame);
            ReleaseQueue.Release(frame: frame, until: until + 1, inclusive: false).ShouldBeSameAs(expected: frame);
            RunPublication after = Settle(root: root, now: until);
            after.Campaign.Waves.ShouldBe(expected: root.Campaign.Waves);
            after.Population.ShouldBeSameAs(expected: root.Population);
            after.Inventory.ShouldBeSameAs(expected: root.Inventory);
            after.World.Hostiles.ShouldBe(expected: root.World.Hostiles);
        }

        CampaignFrame same = Frame(root: running);
        ZombieSpawner.Spawn(frame: same, due: []).ShouldBeSameAs(expected: same);
        CampaignFrame due = ReleaseQueue.Release(frame: Frame(root: waiting), until: Noon + 2000, inclusive: true);
        due.Campaign.LastZombie.ShouldBe(expected: 1);
    }

    /// <summary>
    /// E083: a regular release that is under way finishes. Then its source takes the defense wave, the retaliation and
    /// the next regular wave, although their triggers have the opposite order.
    /// </summary>
    [Fact]
    public void Phase08_E083_RunningRelease_FinishesBeforeThePriority()
    {
        RunPublication root = Queued(waves:
        [
            Wave(kind: WaveKind.Regular, trigger: 1, count: 6, window: 90_000, day: 1) with { StartedAt = Noon },
            Wave(kind: WaveKind.Regular, trigger: 2, count: 6, window: 90_000, ready: 10),
            Wave(kind: WaveKind.Retaliation, trigger: 3, count: 6, window: 60_000, ready: 20),
            Wave(kind: WaveKind.Defense, trigger: 4, count: 6, window: 10_000, ready: 30),
        ]);
        (long at, string wave)[] times = Times(root: root, duration: 250_000);
        times.Select(selector: row => row.wave).ShouldBe(expected: Enumerable.Repeat(element: 6, count: 4)
                .SelectMany(selector: (count, index) => Enumerable.Repeat(element: ((string[])[RegularOf(day: 1),
                    First, Retaliation, Regular])[index], count: count)));
        times.Where(predicate: (_, index) => index % 6 is 0 or 5).Select(selector: row => row.at).ShouldBe(expected:
                [0, 75_000, 90_000, 98_333, 100_000, 150_000, 160_000, 235_000]);
    }

    /// <summary>
    /// E084: fourteen spawns in 10,000 ms come at whole milliseconds, rounded down, and one step over all of them gives
    /// the same run as steps of 1 ms.
    /// </summary>
    [Fact]
    public void Phase08_E084_SpawnTimes_AreRoundedDown()
    {
        RunPublication root = Queued(waves: [Wave(kind: WaveKind.Defense, trigger: 1, count: 14, window: 10_000)]);
        Times(root: root, duration: 10_000).Select(selector: row => row.at).ShouldBe(expected:
        [
            0, 714, 1428, 2142, 2857, 3571, 4285, 5000, 5714, 6428, 7142, 7857, 8571, 9285,
        ]);
        CampaignFrame frame = Frame(root: root);
        for (long at = Noon; at <= Noon + 10_000; at++)
        {
            frame = ReleaseQueue.Release(frame: frame, until: at, inclusive: true);
        }

        Same(first: Settle(root: root, now: Noon + 10_000), second: Settle(root: Publish(root: root, frame: frame,
                now: Noon + 9999), now: Noon + 10_000));
    }

    // Every item of these runs comes from a zombie. The span has no dawn: the camp makes its own items there first, and
    // then the item numbers of the zombies would depend on work that this test does not drive.

    /// <summary>
    /// E085: one step of 90 s, ninety steps of 1 s, steps of 16 ms around every event, and a restore after 37,500 ms
    /// give the same run to the last item number.
    /// </summary>
    [Fact]
    public void Phase08_E085_PartitionAndRestoreGiveTheSameRun()
    {
        const long Dusk = RegularWaveTests.Dusk;
        const long End = Dusk + 90_000;
        RunPublication start = With(root: Start(at: Dusk - 1), waves:
        [
            Wave(kind: WaveKind.Defense, trigger: 1, count: 14, window: 10_000, ready: 1, source: "left.portal.1",
                    at: Dusk - 1),
            Wave(kind: WaveKind.Retaliation, trigger: 2, count: 6, window: 60_000, ready: 2000, at: Dusk - 1),
        ]);
        start = Settle(root: start, now: Dusk);
        RunPublication whole = Settle(root: start, now: End);
        whole.Campaign.Zombies.CountBy(keySelector: row => row.WaveId, keyComparer: StringComparer.Ordinal)
                .Select(selector: row => (row.Key, row.Value)).Order().ShouldBe(expected:
                [
                    ("wave.defense.left.portal.1.1", 14), (RegularWaveTests.Left, 6), (RegularWaveTests.Right, 6),
                    (Retaliation, 1),
                ]);
        Same(first: Split(root: start, times: Enumerable.Range(start: 1, count: 90).Select(selector: second =>
                Dusk + (second * 1000L))), second: whole);

        long[] events = [.. Times(root: start, duration: 90_000).Select(selector: row => row.at).Distinct()];
        events.Length.ShouldBe(expected: 25);
        Same(first: Split(root: start, times: events.SelectMany(selector: at => Enumerable.Range(start: -6, count: 13)
                .Select(selector: step => Dusk + at + (step * 16))).Append(element: End).Where(predicate: at =>
                        at is > Dusk and <= End).Order()), second: whole);

        RunPublication half = Settle(root: start, now: Dusk + 37_500);
        RunPublication restored = Restored(data: Bytes(root: half));
        Same(first: restored, second: half);
        Same(first: Settle(root: restored, now: End), second: whole);
    }

    /// <summary>
    /// E086: two portals release at the same time and one portal never mixes two waves. A crowd of 301 living zombies,
    /// 90 living defenders and 20 corpses changes no spawn time and stays as it is.
    /// </summary>
    [Fact]
    public void Phase08_E086_Crowd_ChangesNoSpawnTime()
    {
        RunPublication root = Queued(waves:
        [
            Wave(kind: WaveKind.Defense, trigger: 1, count: 14, window: 10_000),
            Wave(kind: WaveKind.Retaliation, trigger: 2, count: 6, window: 60_000),
            Wave(kind: WaveKind.Regular, trigger: 3, count: 6, window: 90_000, source: "left.portal.1"),
        ]);
        (long at, string wave)[] expected = Times(root: root, duration: 100_000);
        expected.Length.ShouldBe(expected: 26);
        expected.Where(predicate: row => row.wave is not "wave.regular.2.left.portal.1")
                .Select(selector: row => row.wave).ShouldBe(expected:
                        [.. Enumerable.Repeat(element: First, count: 14),
                            .. Enumerable.Repeat(element: Retaliation, count: 6)]);
        expected.Where(predicate: row => row.wave is "wave.regular.2.left.portal.1")
                .Select(selector: row => row.at).ShouldBe(expected: [0, 15_000, 30_000, 45_000, 60_000, 75_000]);
        RunPublication crowded = Restored(data: Bytes(root: Crowded(root: root)));
        crowded.Population.Survivors.Count(predicate: row => row.Hostile && row.Health > 0).ShouldBe(expected: 391);
        crowded.Loot.Deaths.Count.ShouldBe(expected: 20);
        Times(root: crowded, duration: 100_000).ShouldBe(expected: expected);
        RunPublication after = Settle(root: crowded, now: Noon + 100_000);
        after.Campaign.LastZombie.ShouldBe(expected: 26);
        after.Population.Survivors.Take(count: crowded.Population.Survivors.Length).ShouldBe(
                expected: crowded.Population.Survivors);
        after.Inventory.Items.Take(count: crowded.Inventory.Items.Length).ShouldBe(expected: crowded.Inventory.Items);
        after.Loot.Deaths.Count.ShouldBe(expected: 20);
    }

    /// <summary>
    /// A wave of the highest accepted size that started long ago ends in one step. A wave whose source does not live or
    /// does not exist is dropped without a zombie, and its neighbours go on.
    /// </summary>
    [Fact]
    public void Release_ForgedWaves_EndWithoutAnError()
    {
        RunPublication root = Restored(data: Bytes(root: Queued(waves:
        [
            Wave(kind: WaveKind.Defense, trigger: 1, count: 1000, window: 1) with
            {
                TriggeredAt = 0,
                ReadyAt = 0,
                StartedAt = 0,
            },
        ])));
        RunPublication after = Settle(root: root, now: Noon + 1);
        after.Campaign.Waves.ShouldBeEmpty();
        after.Campaign.LastZombie.ShouldBe(expected: 1000);
        after.Campaign.Zombies.Length.ShouldBe(expected: 1000);

        RunPublication lost = Queued(waves:
        [
            Wave(kind: WaveKind.Defense, trigger: 1, count: 6, window: 10_000),
            Wave(kind: WaveKind.Defense, trigger: 2, count: 6, window: 10_000, source: "right.portal.9"),
            Wave(kind: WaveKind.Defense, trigger: 3, count: 1, window: 10_000, source: "left.portal.1"),
        ]);
        RunCampaign broken = lost.Campaign.WithPortals(portals: [.. lost.Campaign.Portals.Select(selector: portal =>
                portal.Id is Source ? portal with { Health = 0, DestroyedAt = Noon } : portal)]);
        RunPublication rest = Settle(root: lost, now: Noon + 1, campaign: broken);
        rest.Campaign.Waves.ShouldHaveSingleItem().SourceId.ShouldBe(expected: "left.portal.1");
        rest.Campaign.Zombies.ShouldHaveSingleItem().SourceId.ShouldBe(expected: "left.portal.1");
    }

    /// <summary>
    /// The most zombies that the packaged tables let wait at one time: in the first dusk of the last stage four portals
    /// fall together, and the last one of each side is hit in every second of the night. Each save of this night loads,
    /// and the limit of a save is more than ten times as high.
    /// </summary>
    [Fact]
    public void Release_LargestQueueOfTheTables_CanBeSaved()
    {
        string[] last = ["left.portal.3", "right.portal.3"];
        long dusk = (12 * 900_000) + 600_000;
        RunPublication root = Start(at: dusk - 1000);
        root.Campaign.Portals.Length.ShouldBe(expected: 6);
        string[] fallen = [.. root.Campaign.Portals.Select(selector: portal => portal.Id).Except(second: last,
                comparer: StringComparer.Ordinal)];
        int most = 0;
        for (int second = 0; second <= 180; second++)
        {
            PortalHit[] hits = [.. last.Select(selector: portal => PortalDefenseTests.Hit(portal: portal, damage: 1)),
                .. second == 1 ? fallen.Select(selector: portal => PortalDefenseTests.Hit(portal: portal,
                        damage: 8000)) : []];
            root = PortalDefenseTests.Struck(root: root, now: dusk - 1000 + (second * 1000), hits: hits);
            int waiting = root.Campaign.Waves.Sum(selector: wave => wave.Inputs.Count - wave.Released);
            if (waiting > most || second == 180)
            {
                most = Math.Max(val1: most, val2: waiting);
                Bytes(root: Restored(data: Bytes(root: root))).ShouldBe(expected: Bytes(root: root));
            }
        }

        most.ShouldBeInRange(from: 356, to: WaveLimits.MaximumWaiting / 10);
    }

    /// <summary>
    /// A queue at its limit takes no wave of a hit, a destruction or a dusk, whether zombies or waves fill it, so its
    /// save still loads. With room for exactly the defenders of the hit portal they come.
    /// </summary>
    [Fact]
    public void Queue_WithoutRoom_TakesNoWave()
    {
        foreach ((int waves, int count, int first, int total) in new[]
        {
            (10, 1000, 1000, 10), (10, 1000, 995, 10), (10, 1000, 994, 11), (256, 1, 1, 256), (255, 1, 1, 256),
        })
        {
            RunPublication root = Queued(waves: [.. Enumerable.Range(start: 1, count: waves).Select(selector: number =>
                    Wave(kind: WaveKind.Defense, trigger: number, count: number == 1 ? first : count, window: 1,
                            ready: 600_000, source: "left.portal.1", number: number))]);
            RunPublication hit = PortalDefenseTests.Struck(root: root, now: Noon + 1, hits:
                    [PortalDefenseTests.Hit(portal: Source, damage: 1)]);
            hit.Campaign.Waves.Length.ShouldBe(expected: total);
            Bytes(root: Restored(data: Bytes(root: hit))).ShouldBe(expected: Bytes(root: hit));
        }

        RunPublication full = Queued(waves: [.. Enumerable.Range(start: 1, count: 10).Select(selector: number =>
                Wave(kind: WaveKind.Defense, trigger: number, count: 1000, window: 1, ready: 600_000,
                        source: "left.portal.1", number: number))]);
        RunPublication fallen = PortalDefenseTests.Struck(root: full, now: Noon + 1, hits:
                [PortalDefenseTests.Hit(portal: Source, damage: 8000)]);
        PortalDefenseTests.Portal(root: fallen, id: Source).DestroyedAt.ShouldBe(expected: Noon + 1);
        RunPublication night = Settle(root: fallen, now: 1_500_000);
        night.Campaign.LastNightDay.ShouldBe(expected: 2);
        foreach (RunPublication root in new[] { fallen, night })
        {
            root.Campaign.Waves.Length.ShouldBe(expected: 10);
            Bytes(root: Restored(data: Bytes(root: root))).ShouldBe(expected: Bytes(root: root));
        }
    }

    /// <summary>A number that a body without a record already has is left out, so no two bodies share an ID.</summary>
    [Fact]
    public void Spawn_TakenNumber_IsLeftOut()
    {
        RunPublication root = Queued(waves: [Wave(kind: WaveKind.Defense, trigger: 1, count: 2, window: 1)]);
        root = Publish(root: root, frame: Frame(root: root).WithCandidate(candidate: With(root: root, bodies:
                [Body(id: "zombie-000002", role: "shambler", health: 1)])), now: Noon);
        RunPublication after = Settle(root: Restored(data: Bytes(root: root)), now: Noon + 1);
        after.Campaign.Zombies.Select(selector: row => row.Id).ShouldBe(expected: ["zombie-000001", "zombie-000003"]);
        after.Campaign.LastZombie.ShouldBe(expected: 3);
        after.Population.Survivors.Select(selector: row => row.Id).ShouldBeUnique(
                comparer: StringComparer.Ordinal);
        _ = Restored(data: Bytes(root: after));
    }

    /// <summary>The source of a hand-built wave when a test names none.</summary>
    internal const string Source = "right.portal.1";

    /// <summary>The start of a hand-driven run: 100 s after the dawn of day 2, far from every dusk and dawn.</summary>
    internal const long Noon = 1_000_000;

    internal static string Retaliation => "wave.retaliation.right.portal.2.right.portal.1";
    internal static string Regular => RegularOf(day: 2);

    /// <summary>
    /// Gives the root of an authored run at an instant, as if the run had come there by play: every earlier dusk and
    /// dawn acted. At a dusk or dawn itself, that one acted too.
    /// </summary>
    internal static RunPublication Start(long at, IEnumerable<string>? destroyed = null)
    {
        FoundationSession session = CampaignRootTests.Authored(destroyed: destroyed);
        session.Step(elapsedMilliseconds: 1);
        CampClockState clock = ClockAt(now: at);
        CampOrderTests.Seed(session: session, edit: root =>
        {
            root["Elapsed"] = at;
            JsonObject section = CampSeamTests.Section(root: root, name: "Clock");
            section["Day"] = clock.Day;
            section["Night"] = clock.Night;
            section["PhaseStartedAt"] = clock.PhaseStartedAt;
            section["PhaseEndsAt"] = clock.PhaseEndsAt;
            section["Processed"] = new JsonArray();
            JsonObject campaign = CampaignRootTests.Section(root: root);
            campaign["LastNightDay"] = clock.Night ? clock.Day : clock.Day - 1;
            campaign["LastDawnDay"] = clock.Day;
        });
        return CampSeamTests.Root(session: session);
    }

    /// <summary>Gives a run at <see cref="Noon"/> with these waves in the queue.</summary>
    internal static RunPublication Queued(params CampaignWave[] waves)
    {
        return With(root: Start(at: Noon), waves: waves);
    }

    /// <summary>
    /// Puts these waves into the queue of a root. Each portal has counted the defenses that are now its waves.
    /// </summary>
    internal static RunPublication With(RunPublication root, params CampaignWave[] waves)
    {
        CampaignFrame frame = Frame(root: root);
        RunCampaign campaign = root.Campaign.WithPortals(portals: [.. root.Campaign.Portals.Select(selector: portal =>
                portal with
                {
                    Defenses = Math.Max(val1: portal.Defenses, val2: waves.Count(predicate: wave => wave.Kind
                            == WaveKind.Defense && StringComparer.Ordinal.Equals(x: wave.SourceId, y: portal.Id))),
                })]);
        return Publish(root: root, frame: frame.WithCampaign(campaign: campaign.WithWaves(waves: [.. waves
                .OrderBy(keySelector: wave => wave.Id, comparer: StringComparer.Ordinal)]).WithIssued(
                        nextTrigger: waves.Max(selector: wave => wave.Trigger) + 1,
                        lastZombie: root.Campaign.LastZombie, lastOrder: root.Campaign.LastOrder)),
                now: root.ElapsedMilliseconds);
    }

    /// <summary>Builds a waiting wave of stage 0. The ready time counts from the trigger time.</summary>
    internal static CampaignWave Wave(WaveKind kind, long trigger, int count, long window, long ready = 0,
            string source = Source, int number = 1, int day = 2, long at = Noon)
    {
        return new CampaignWave
        {
            Id = kind switch
            {
                WaveKind.Defense => FormattableString.Invariant(formattable: $"wave.defense.{source}.{number}"),
                WaveKind.Retaliation => "wave.retaliation." + (source is Source ? "right.portal.2" : Source) + "."
                        + source,
                _ => FormattableString.Invariant(formattable: $"wave.regular.{day}.{source}"),
            },
            Kind = kind,
            SourceId = source,
            Trigger = trigger,
            TriggeredAt = at,
            ReadyAt = at + ready,
            Inputs = new WaveInputs
            {
                Stage = 0,
                Count = count,
                WindowMs = window,
                Weights = [75, 20, 0, 0, 0, 5, 0],
                Quality = "Q0",
            },
            StartedAt = null,
            Released = 0,
        };
    }

    /// <summary>
    /// Settles the campaign of one step by hand. The camp clock turns, but the camp does no work of its own.
    /// </summary>
    internal static RunPublication Settle(RunPublication root, long now, RunCampaign? campaign = null)
    {
        CampaignFrame frame = RunCampaign.Settle(moment: MomentOf(root: root, now: now, campaign: campaign));
        return Publish(root: root, frame: frame, now: now);
    }

    /// <summary>Builds the moment of a step by hand. Only the camp clock changed.</summary>
    internal static CampaignMoment MomentOf(RunPublication root, long now, RunCampaign? campaign = null)
    {
        CampBundle candidate = RunCampPolicy.Of(root: root);
        return CampaignRootTests.Moment(root: root, duration: now - root.ElapsedMilliseconds, campaign: campaign,
                candidate: candidate.WithCamp(camp: candidate.Camp.WithClock(clock: ClockAt(now: now))));
    }

    /// <summary>Makes a root of a settled frame.</summary>
    internal static RunPublication Publish(RunPublication root, CampaignFrame frame, long now)
    {
        CampBundle candidate = frame.Candidate;
        return new RunPublication(snapshot: root.Snapshot, world: candidate.World, elapsedMilliseconds: now,
                definitions: root.Definitions, population: candidate.Population, inventory: candidate.Inventory,
                combat: candidate.Combat, loot: frame.Loot, succession: root.Succession, camp: candidate.Camp,
                campaign: frame.Campaign);
    }

    /// <summary>Writes the snapshot of a root without any request.</summary>
    internal static byte[] Bytes(RunPublication root)
    {
        return RunSnapshotCodec.Encode(document: RunSnapshotCodec.Capture(root: root, intents: [], foodReceipts: [],
                attackReceipts: [], respawnReceipts: [], itemReceipts: [], campReceipts: [],
                links: []));
    }

    /// <summary>Reads a snapshot, after an edit and with other tables when they are given.</summary>
    internal static RunPublication Restored(byte[] data, RunDefinitions? definitions = null,
            Action<JsonObject>? edit = null)
    {
        JsonObject root = JsonNode.Parse(utf8Json: data).ShouldNotBeNull().AsObject();
        edit?.Invoke(obj: root);
        return RunSnapshotCodec.Decode(data: edit is null ? data : Encoding.UTF8.GetBytes(s: root.ToJsonString()),
                definitions: definitions ?? RunDefinitions.Default).publication;
    }

    /// <summary>Compares two whole runs and names the first value that differs.</summary>
    internal static void Same(RunPublication first, RunPublication second)
    {
        byte[] left = Bytes(root: first);
        byte[] right = Bytes(root: second);
        (left.AsSpan().SequenceEqual(other: right) ? null : CampCoherenceTests.Difference(left: left, right: right))
                .ShouldBeNull();
    }

    /// <summary>
    /// Lets the queue run in steps of 1 ms and lists each zombie with its wave and its time after the root. Bodies and
    /// belongings are real, so the list has exactly what the queue released.
    /// </summary>
    internal static (long at, string wave)[] Times(RunPublication root, long duration)
    {
        List<(long at, string wave)> times = [];
        CampaignFrame frame = Frame(root: root);
        for (long passed = 0; passed <= duration; passed++)
        {
            int before = frame.Campaign.Zombies.Length;
            frame = ReleaseQueue.Release(frame: frame, until: root.ElapsedMilliseconds + passed, inclusive: true);
            times.AddRange(collection: frame.Campaign.Zombies.Skip(count: before).Select(selector: row =>
                    (passed, row.WaveId)));
        }

        return [.. times];
    }

    private const string First = "wave.defense.right.portal.1.1";
    private const string Second = "wave.defense.right.portal.1.2";
    private const string Third = "wave.defense.right.portal.1.3";

    private static RunPublication Split(RunPublication root, IEnumerable<long> times)
    {
        return times.Aggregate(seed: root, func: (run, now) => Settle(root: run, now: now));
    }

    private static string RegularOf(int day)
    {
        return FormattableString.Invariant(formattable: $"wave.regular.{day}.right.portal.1");
    }

    private static CampaignFrame Frame(RunPublication root)
    {
        return new CampaignFrame(moment: CampaignRootTests.Moment(root: root, duration: 0));
    }

    /// <summary>Gives the camp clock at an instant with the times of the packaged table.</summary>
    private static CampClockState ClockAt(long now)
    {
        long dawn = now / 900_000 * 900_000;
        bool night = now >= dawn + 600_000;
        return new CampClockState(day: (int)(now / 900_000) + 1, night: night,
                phaseStartedAt: night ? dawn + 600_000 : dawn, phaseEndsAt: dawn + (night ? 900_000 : 600_000),
                processed: []);
    }

    private static RunSurvivor Body(string id, string role, decimal health)
    {
        return new RunSurvivor(id: id, positionSubunits: 150_000, facing: -1, health: health, stamina: 1, role: role)
        {
            Hostile = true,
        };
    }

    private static CampBundle With(RunPublication root, RunSurvivor[] bodies)
    {
        RunPopulation people = root.Population;
        return new CampBundle(camp: root.Camp, population: new RunPopulation(survivors: [.. people.Survivors
                .Concat(second: bodies).OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)],
                leases: people.Leases, issuedBindings: people.IssuedBindings,
                lastControlGeneration: people.LastControlGeneration), inventory: root.Inventory,
                world: root.World.WithHostiles(hostiles: [.. root.World.Hostiles, .. bodies.Where(predicate: row =>
                        row.Health > 0).Select(selector: row => new WorldHostile(id: row.Id,
                                contact: root.World.ActorContact(survivor: row)))]), combat: root.Combat);
    }

    /// <summary>Adds 301 living stand-ins, 90 living defenders without a record and 20 corpses.</summary>
    private static RunPublication Crowded(RunPublication root)
    {
        RunSurvivor[] dead = [.. Enumerable.Range(start: 1, count: 20).Select(selector: number => Body(
                id: FormattableString.Invariant(formattable: $"corpse-{number:D3}"), role: "hostile", health: 0))];
        CampBundle candidate = With(root: root, bodies: [.. Enumerable.Range(start: 1, count: 391).Select(
                selector: number => Body(id: FormattableString.Invariant(formattable: $"crowd-{number:D3}"),
                        role: number > 301 ? "shambler" : "hostile", health: 50)), .. dead]);
        ImmutableArray<DamageHit> hits = [.. dead.Select(selector: row => new DamageHit(sourceId: "survivor-02",
                targetId: row.Id, raw: 65, damage: 65, healthBefore: 65, healthAfter: 0,
                at: root.ElapsedMilliseconds))];
        LootFrame loot = RunDeathAndLoot.ApplyDeaths(world: candidate.World, population: candidate.Population,
                inventory: candidate.Inventory, state: root.Loot, hits: hits);
        CampaignFrame frame = Frame(root: root).WithLoot(loot: loot.Loot).WithCandidate(candidate: new CampBundle(
                camp: root.Camp, population: loot.Population, inventory: loot.Inventory, world: loot.World,
                combat: root.Combat.WithHits(hits: hits)));
        return Publish(root: root, frame: frame, now: root.ElapsedMilliseconds);
    }
}
