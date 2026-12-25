using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Duty;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that a gatherer decides the same with the remembered answers of <see cref="CampTrials"/> as when it tries
/// each time again whether the food fits.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampGatherTrialTests
{
    /// <summary>
    /// The six gatherers of a full camp work for a minute. In each step one memory for the whole time and an empty
    /// one give the same decision: for the camp as it is, and for the same gatherer with a full pack and with a pack
    /// that has room for one thing.
    /// </summary>
    [Fact]
    public void Decide_WithRememberedAnswers_EqualsAFreshTrial()
    {
        FoundationSession session = CampJobsFixtureTests.Camp();
        var trials = new CampTrials();
        var kinds = new Dictionary<string, HashSet<CampActivityKind>>(comparer: StringComparer.Ordinal);
        for (int step = 0; step < 120; step++)
        {
            session.Step(elapsedMilliseconds: 500);
            RunPublication root = CampSafetyTests.Root(session: session);
            RunSurvivor[] gatherers = [.. root.Population.Ordinary().Where(predicate: row => row.Role is "gatherer")];
            gatherers.Length.ShouldBe(expected: 6);
            RunSurvivor person = gatherers[step % gatherers.Length];
            RunInventory full = Full(root: root, survivorId: person.Id);
            (string name, RunInventory inventory)[] cases =
            [
                ("as it is", root.Inventory), ("full", full), ("again", root.Inventory),
                ("one place", full.WithItems(items: full.Items.RemoveAt(index: full.Items.Length - 1))),
                ("full again", full),
            ];
            foreach ((string name, RunInventory inventory) in cases)
            {
                CampPolicyOutcome? known = Decide(root: root, inventory: inventory, person: person, trials: trials);
                CampPolicyOutcome? tried = Decide(root: root, inventory: inventory, person: person,
                        trials: new CampTrials());
                Same(known: known, tried: tried, name: $"step {step}, {person.Id}, {name}");
                if (!kinds.TryGetValue(key: name, value: out HashSet<CampActivityKind>? seen))
                {
                    seen = [];
                    kinds.Add(key: name, value: seen);
                }

                _ = seen.Add(item: known?.Activity.Kind ?? CampActivityKind.Idle);
            }
        }

        kinds["as it is"].ShouldContain(expected: CampActivityKind.Gathering);
        kinds["one place"].ShouldContain(expected: CampActivityKind.Gathering);
        kinds["full"].ShouldContain(expected: CampActivityKind.Hauling);
    }

    /// <summary>Puts gloves into the pack of the survivor until nothing fits any more.</summary>
    private static RunInventory Full(RunPublication root, string survivorId)
    {
        RunInventory full = root.Inventory;
        while (RunStash.PlaceNewCarried(inventory: full, definitions: root.Definitions, population: root.Population,
                survivorId: survivorId, definitionId: "IT-16", quantity: 1) is { } more)
        {
            full = more;
        }

        return full;
    }

    private static CampPolicyOutcome? Decide(RunPublication root, RunInventory inventory, RunSurvivor person,
            CampTrials trials)
    {
        CampBundle bundle = RunCampPolicy.Of(root: root).WithInventory(inventory: inventory);
        var interval = new CampInterval(previous: root.ElapsedMilliseconds - 500, now: root.ElapsedMilliseconds,
                definitions: root.Definitions, trials: trials);
        return GatherDuty.Decide(context: new CampPolicyContext(candidate: bundle, interval: interval, night: false,
                nightfallAt: null), survivor: person, activity: bundle.Camp.People.ActivityOf(survivorId: person.Id)
                        .ShouldNotBeNull());
    }

    private static void Same(CampPolicyOutcome? known, CampPolicyOutcome? tried, string name)
    {
        if (known is null || tried is null)
        {
            known.ShouldBe(expected: tried, customMessage: name);
            return;
        }

        (known.Activity.Kind, known.Activity.TargetId, known.Activity.Stage, known.TargetX, known.ReachSubunits)
                .ShouldBe(expected: (tried.Activity.Kind, tried.Activity.TargetId, tried.Activity.Stage, tried.TargetX,
                        tried.ReachSubunits), customMessage: name);
        known.Activity.Cargo.ShouldBe(expected: tried.Activity.Cargo, customMessage: name);
        known.Candidate.Inventory.Items.ShouldBe(expected: tried.Candidate.Inventory.Items, customMessage: name);
    }
}
