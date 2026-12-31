using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the counters of a changed save cannot stop a run. The run shoots, recruits, moves, loses a survivor to a
/// zombie and gives a dead player a new one, so every counter is used.
/// </summary>
[Trait("Tier", "1")]
public sealed class SavedCounterTests
{
    /// <summary>A save with a counter at its end is refused, or its run goes on and can be saved again.</summary>
    [Theory]
    [InlineData("Revision")]
    [InlineData("Elapsed")]
    [InlineData("Camp/NextEventSequence")]
    [InlineData("Camp/People/NextRecruitOrdinal")]
    [InlineData("Population/LastControlGeneration")]
    [InlineData("Inventory/NextItemId")]
    [InlineData("Combat/LastArrowId")]
    [InlineData("Loot/LastTargetId")]
    [InlineData("Intents/0/Sequence")]
    [InlineData("Inventory/StashPageCount", int.MaxValue)]
    [InlineData("Succession/DrawPosition", 1_000_000)]
    [InlineData("Camp/Resources/WildlifeDraw", 1_000_000)]
    public void CounterAtItsEnd_NeverStopsTheRun(string counter, long end = long.MaxValue)
    {
        for (int below = 0; below < 3; below++)
        {
            byte[] data = Changed(counter: counter, value: end - below);
            FoundationSession run = CampaignRootTests.Authored();
            if (run.TryRestoreRunSnapshot(data: data, error: out string? error))
            {
                _ = Played(run: run);
                CampOrderTests.RoundTrip(session: run);
            }
            else
            {
                error.ShouldStartWith(expected: "RUN_SNAPSHOT_COUNTER_");
            }
        }
    }

    /// <summary>
    /// A counter that a run cannot go on without keeps half of its numbers free. The last value with this room loads,
    /// and every action and step goes on from there.
    /// </summary>
    [Theory]
    [InlineData("Revision", "REVISION")]
    [InlineData("Elapsed", "ELAPSED")]
    [InlineData("Camp/NextEventSequence", "CAMP_EVENT")]
    [InlineData("Loot/LastTargetId", "LOOT_TARGET")]
    [InlineData("Intents/0/Sequence", "INTENT")]
    public void CounterWithRoom_LoadsAndGoesOn(string counter, string name)
    {
        const long Limit = long.MaxValue / 2;
        FoundationSession run = CampaignRootTests.Authored();
        CampCoherenceTests.Rejects(session: run, data: Changed(counter: counter, value: Limit + 1)).ShouldBe(
                expected: "RUN_SNAPSHOT_COUNTER_" + name);
        run.TryRestoreRunSnapshot(data: Changed(counter: counter, value: Limit), error: out string? error).ShouldBeTrue(
                customMessage: error);
        Played(run: run).ShouldBe(expected: ["Accepted", "Accepted", "Assigned"]);
        Value(root: Parsed(data: run.CaptureRunSnapshot()), path: counter).GetValue<long>().ShouldBeGreaterThan(
                expected: Limit);
        run.Population.Survivors.Single(predicate: row => row.Id is Victim).Health.ShouldBe(expected: 0);
    }

    /// <summary>
    /// Guests who come and go can use up the draws for a survivor. Every save of the run still loads, and a number
    /// above the last one is refused.
    /// </summary>
    [Fact]
    public void Draws_UsedUpByGuests_KeepEverySave()
    {
        FoundationSession run = CampaignRootTests.Authored();
        foreach (long draws in new[] { 500_000L, 500_001L, 999_999L, 1_000_000L })
        {
            run.TryRestoreRunSnapshot(data: Changed(counter: "Succession/DrawPosition", value: draws),
                    error: out string? error).ShouldBeTrue(customMessage: error);
            CampOrderTests.RoundTrip(session: run);
        }

        run.TryRestoreRunSnapshot(data: Changed(counter: "Succession/DrawPosition", value: 1_000_001),
                error: out _).ShouldBeFalse();
    }

    /// <summary>
    /// A guest chooses the number of its own movement, and the host takes any that is higher than the one before. The
    /// save of the host loads with each such number, and the run goes on: only the guest runs out of numbers.
    /// </summary>
    [Theory]
    [InlineData(5)]
    [InlineData((long.MaxValue / 2) + 1)]
    [InlineData(long.MaxValue)]
    public void NumberOfAGuest_NeverSpoilsTheSave(long sequence)
    {
        FoundationSession run = CampaignRootTests.Authored();
        ItemActionController guest = SurvivorsDeathTests.Join(session: run);
        run.TryAcceptMotion(controller: guest, sequence: sequence, input: new LocomotionInput(right: true))
                .accepted.ShouldBeTrue();
        run.Step(elapsedMilliseconds: 250);
        run.Step(elapsedMilliseconds: 250);
        FoundationSession next = CampaignRootTests.Authored();
        next.TryRestoreRunSnapshot(data: run.CaptureRunSnapshot(), error: out string? error).ShouldBeTrue(
                customMessage: error);
        next.CaptureRunSnapshot().ShouldBe(expected: run.CaptureRunSnapshot());
        Walk(run: next);
        next.Step(elapsedMilliseconds: 250);
        CampOrderTests.RoundTrip(session: next);
    }

    private const string Victim = "survivor-04";
    private static readonly ImmutableArray<string> _actions = ["camp", "attack", "respawn"];

    /// <summary>A run with three players at the main building, and a zombie at a survivor with one health.</summary>
    private static readonly Lazy<ImmutableArray<byte>> _start = new(valueFactory: Prepare);

    private static ImmutableArray<byte> Prepare()
    {
        FoundationSession run = CampDefeatTests.Room(bag: false);
        Walk(run: run);
        _ = ZombieArchetypeTests.Zombie(session: run, archetype: "runner", x: CampOrderTests.Relative(session: run,
                x: 1500));
        CampOrderTests.Seed(session: run, edit: root =>
        {
            CampSafetyTests.Survivor(root: root, id: Victim)["Health"] = 1;
            CampSafetyTests.Move(root: root, id: Victim, x: CampOrderTests.Relative(session: run, x: 1400));
        });
        return [.. run.CaptureRunSnapshot()];
    }

    /// <summary>
    /// Recruits, shoots, replaces a dead player, moves and steps until the zombie has killed. Its victim lies on the
    /// ground, so it cannot step away from the blow.
    /// </summary>
    private static ImmutableArray<string> Played(FoundationSession run)
    {
        ImmutableArray<string> answers = [.. _actions.Select(selector: action => CampDefeatTests.Act(session: run,
                entry: action))];
        Walk(run: run);
        FightDriver.Throw(session: run, id: Victim);
        for (int second = 0; second < 4; second++)
        {
            run.Step(elapsedMilliseconds: 1000);
        }

        return answers;
    }

    private static void Walk(FoundationSession run)
    {
        run.Advance(command: new FoundationMovementCommand(sessionId: "combat", playerId: "host", actorId: "actor",
                direction: 1), elapsedMilliseconds: 16);
    }

    /// <summary>Changes one counter. The time of the run takes its day with it.</summary>
    private static byte[] Changed(string counter, long value)
    {
        JsonNode root = Parsed(data: [.. _start.Value]);
        int last = counter.LastIndexOf(value: '/');
        Value(root: root, path: counter[..Math.Max(val1: last, val2: 0)])[counter[(last + 1)..]] = value;
        if (counter is "Elapsed")
        {
            JsonNode clock = Value(root: root, path: "Camp/Clock");
            clock["PhaseStartedAt"] = value - 1000;
            clock["PhaseEndsAt"] = long.MaxValue;
        }

        return Encoding.UTF8.GetBytes(s: root.ToJsonString());
    }

    private static JsonNode Parsed(byte[] data)
    {
        return JsonNode.Parse(utf8Json: data).ShouldNotBeNull();
    }

    private static JsonNode Value(JsonNode root, string path)
    {
        IEnumerable<string> steps = path.Split(separator: '/').Where(predicate: step => step.Length > 0);
        return steps.Aggregate(seed: root, func: (node, step) => (int.TryParse(s: step,
                provider: CultureInfo.InvariantCulture, result: out int index) ? node[index] : node[step])
                .ShouldNotBeNull());
    }
}
