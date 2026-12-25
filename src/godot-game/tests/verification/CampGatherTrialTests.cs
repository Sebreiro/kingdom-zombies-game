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
/// each time again whether the food fits, and that it really uses the answers of earlier steps.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampGatherTrialTests
{
    /// <summary>
    /// The six gatherers of a full camp work for a minute. Other people get things into their packs, and now and then
    /// the pack of a gatherer gets full. In each step one memory for the whole minute and an empty one give the same
    /// decision for each gatherer. For most of the questions the first memory has the answer of an earlier step, also
    /// when the inventory is another one since.
    /// </summary>
    [Fact]
    public void Decide_WithAnswersOfEarlierSteps_EqualsAFreshTrial()
    {
        FoundationSession session = CampJobsFixtureTests.Camp();
        var trials = new CampTrials();
        RunInventory last = session.Inventory;
        (int asked, int known, int changed) = (0, 0, 0);
        for (int step = 0; step < 120; step++)
        {
            if (step % 5 == 4)
            {
                string other = session.Population.Ordinary().Where(predicate: row => row.Role is "unassigned")
                        .ElementAt(index: step / 5).Id;
                session.TryEditInventory(edit: (inventory, definitions, population) => RunStash.PlaceNewCarried(
                        inventory: inventory, definitions: definitions, population: population, survivorId: other,
                        definitionId: "IT-16", quantity: 1)).ShouldBeTrue();
            }

            if (step % 20 == 2)
            {
                RunPublication before = CampSafetyTests.Root(session: session);
                string gatherer = Gatherers(root: before)[step / 20].Id;
                session.TryEditInventory(edit: (inventory, _, _) => Full(root: before, inventory: inventory,
                        survivorId: gatherer)).ShouldBeTrue();
            }

            session.Step(elapsedMilliseconds: 500);
            RunPublication root = CampSafetyTests.Root(session: session);
            CampInterval interval = Interval(root: root, trials: trials);
            foreach (RunSurvivor person in Gatherers(root: root))
            {
                CampPolicyContext context = Context(root: root, inventory: root.Inventory, interval: interval);
                CampActivity activity = Activity(root: root, person: person);
                string? food = activity.Kind == CampActivityKind.Gathering ? Food(root: root, activity: activity)
                        : null;
                bool earlier = food is not null && Knows(context: context, person: person, activity: activity,
                        food: food);
                CampPolicyContext empty = Context(root: root, inventory: root.Inventory, interval: Interval(
                        root: root, trials: new CampTrials()));
                Same(known: GatherDuty.Decide(context: context, survivor: person, activity: activity),
                        tried: GatherDuty.Decide(context: empty, survivor: person, activity: activity),
                        name: $"step {step}, {person.Id}");
                if (food is not null)
                {
                    Knows(context: empty, person: person, activity: activity, food: food).ShouldBeTrue();
                    asked++;
                    known += earlier ? 1 : 0;
                    changed += earlier && !ReferenceEquals(objA: last, objB: root.Inventory) ? 1 : 0;
                }
            }

            last = root.Inventory;
        }

        asked.ShouldBeGreaterThan(expected: 100);
        known.ShouldBeGreaterThan(expected: asked / 2);
        changed.ShouldBeGreaterThan(expected: 50);
    }

    /// <summary>
    /// In one step a gatherer decides for the camp as it is, with a full pack and with a pack that has room for one
    /// thing, each also after another one. One memory and an empty one give the same decision.
    /// </summary>
    [Fact]
    public void Decide_WithOtherPacksInOneStep_EqualsAFreshTrial()
    {
        FoundationSession session = CampJobsFixtureTests.Camp();
        var trials = new CampTrials();
        var kinds = new Dictionary<string, HashSet<CampActivityKind>>(comparer: StringComparer.Ordinal);
        for (int step = 0; step < 120; step++)
        {
            session.Step(elapsedMilliseconds: 500);
            RunPublication root = CampSafetyTests.Root(session: session);
            RunSurvivor[] gatherers = Gatherers(root: root);
            RunSurvivor person = gatherers[step % gatherers.Length];
            CampInterval interval = Interval(root: root, trials: trials);
            RunInventory full = Full(root: root, inventory: root.Inventory, survivorId: person.Id);
            (string name, RunInventory inventory)[] cases =
            [
                ("as it is", root.Inventory), ("full", full), ("again", root.Inventory),
                ("one place", full.WithItems(items: full.Items.RemoveAt(index: full.Items.Length - 1))),
                ("full again", full),
            ];
            foreach ((string name, RunInventory inventory) in cases)
            {
                CampActivity activity = Activity(root: root, person: person);
                CampPolicyOutcome? known = GatherDuty.Decide(context: Context(root: root, inventory: inventory,
                        interval: interval), survivor: person, activity: activity);
                CampPolicyOutcome? tried = GatherDuty.Decide(context: Context(root: root, inventory: inventory,
                        interval: Interval(root: root, trials: new CampTrials())), survivor: person,
                        activity: activity);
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

    /// <summary>
    /// Only the cargo of the gatherer changes. In its full pack a stack of the food has room, and the food may go only
    /// on a stack of the cargo. So the same things give another answer for another cargo, and back again.
    /// </summary>
    [Fact]
    public void Decide_OnlyTheCargoChanges_TriesAgain()
    {
        RunPublication root = Working(person: out RunSurvivor person, activity: out CampActivity activity);
        string food = Food(root: root, activity: activity).ShouldNotBeNull();
        long stack = root.Inventory.NextItemId;
        RunInventory full = Full(root: root, survivorId: person.Id, inventory: RunStash.PlaceNewCarried(
                inventory: root.Inventory, definitions: root.Definitions, population: root.Population,
                survivorId: person.Id, definitionId: food, quantity: 1, topUp: []).ShouldNotBeNull());
        full.Find(itemId: stack).ShouldNotBeNull().Quantity.ShouldBe(expected: 1);
        var trials = new CampTrials();
        for (int step = 0; step < 6; step++)
        {
            CampPolicyContext context = Context(root: root, inventory: full, interval: Interval(root: root,
                    trials: trials, step: step));
            bool listed = step % 4 < 2;
            CampActivity asked = With(activity: activity, cargo: listed ? [stack] : []);
            Knows(context: context, person: person, activity: asked, food: food).ShouldBe(expected: step % 2 == 1);
            CampPolicyOutcome? decided = GatherDuty.Decide(context: context, survivor: person, activity: asked);
            (decided?.Activity.Kind == CampActivityKind.Gathering).ShouldBe(expected: listed);
        }
    }

    /// <summary>
    /// Only the stash changes. The food fits, but the memory holds the planted answer that it does not. The gatherer
    /// believes it as long as nothing changes, so it uses the answer of an earlier step. A new thing in the stash
    /// brings a new trial and so the right answer.
    /// </summary>
    [Fact]
    public void Decide_OnlyTheStashChanges_TriesAgain()
    {
        RunPublication root = Working(person: out RunSurvivor person, activity: out CampActivity activity);
        string food = Food(root: root, activity: activity).ShouldNotBeNull();
        RunInventory stocked = RunStash.DepositNew(inventory: root.Inventory, definitions: root.Definitions,
                definitionId: "IT-16", quantity: 1).ShouldNotBeNull();
        stocked.CarriedBy(survivorId: person.Id).ShouldBe(expected: root.Inventory.CarriedBy(survivorId: person.Id));
        var trials = new CampTrials();
        CampPolicyContext planted = Context(root: root, inventory: root.Inventory, interval: Interval(root: root,
                trials: trials));
        foreach (string kind in root.Camp.Resources.Plants.Select(selector: plant => plant.Food).Distinct(
                comparer: StringComparer.Ordinal))
        {
            _ = trials.Ask(context: planted, survivor: person, activity: activity, question: Question(food: kind),
                    trial: () => false);
        }

        void Expect(int step, RunInventory inventory, bool known, bool gathers)
        {
            CampPolicyContext context = Context(root: root, inventory: inventory, interval: Interval(root: root,
                    trials: trials, step: step));
            Knows(context: context, person: person, activity: activity, food: food).ShouldBe(expected: known);
            CampPolicyOutcome? decided = GatherDuty.Decide(context: context, survivor: person, activity: activity);
            (decided?.Activity.Kind == CampActivityKind.Gathering).ShouldBe(expected: gathers);
        }

        Expect(step: 1, inventory: root.Inventory, known: true, gathers: false);
        Expect(step: 2, inventory: stocked, known: false, gathers: true);
        Expect(step: 3, inventory: stocked, known: true, gathers: true);
        Expect(step: 4, inventory: root.Inventory, known: false, gathers: true);
    }

    /// <summary>Steps a full camp until a gatherer without cargo is on its way to a plant.</summary>
    private static RunPublication Working(out RunSurvivor person, out CampActivity activity)
    {
        FoundationSession session = CampJobsFixtureTests.Camp();
        for (int step = 0; step < 120; step++)
        {
            session.Step(elapsedMilliseconds: 500);
            RunPublication root = CampSafetyTests.Root(session: session);
            RunSurvivor? found = Gatherers(root: root).FirstOrDefault(predicate: row => Activity(root: root,
                    person: row) is { Kind: CampActivityKind.Gathering, Cargo.IsEmpty: true });
            if (found is not null)
            {
                (person, activity) = (found, Activity(root: root, person: found));
                return root;
            }
        }

        throw new InvalidOperationException(message: "NO_GATHERER_WITH_A_PLANT");
    }

    private static RunSurvivor[] Gatherers(RunPublication root)
    {
        RunSurvivor[] gatherers = [.. root.Population.Ordinary().Where(predicate: row => row.Role is "gatherer")];
        gatherers.Length.ShouldBe(expected: 6);
        return gatherers;
    }

    private static CampActivity Activity(RunPublication root, RunSurvivor person)
    {
        return root.Camp.People.ActivityOf(survivorId: person.Id).ShouldNotBeNull();
    }

    private static CampActivity With(CampActivity activity, params long[] cargo)
    {
        return new CampActivity(survivorId: activity.SurvivorId, kind: activity.Kind, targetId: activity.TargetId,
                stage: activity.Stage, reason: activity.Reason, cargo: [.. cargo], decidedAt: activity.DecidedAt);
    }

    /// <summary>Gets the food of the plant where the gatherer works, or null when the plant is empty.</summary>
    private static string? Food(RunPublication root, CampActivity activity)
    {
        return root.Camp.Resources.Plants.FirstOrDefault(predicate: plant => plant.Stock > 0
                && StringComparer.Ordinal.Equals(x: plant.Id, y: activity.TargetId))?.Food;
    }

    /// <summary>The question of <see cref="GatherDuty"/> for a food.</summary>
    private static string Question(string food)
    {
        return "gather " + food;
    }

    /// <summary>
    /// Is true when the memory answers whether the food fits without a trial. The trial of this question fails, so the
    /// memory stays as it is.
    /// </summary>
    private static bool Knows(CampPolicyContext context, RunSurvivor person, CampActivity activity, string food)
    {
        try
        {
            _ = context.Interval.Trials.Ask<bool>(context: context, survivor: person, activity: activity,
                    question: Question(food: food), trial: () => throw new NotSupportedException());
            return true;
        }
        catch (NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Puts gloves into the pack of the survivor until nothing fits any more.</summary>
    private static RunInventory Full(RunPublication root, RunInventory inventory, string survivorId)
    {
        RunInventory full = inventory;
        while (RunStash.PlaceNewCarried(inventory: full, definitions: root.Definitions, population: root.Population,
                survivorId: survivorId, definitionId: "IT-16", quantity: 1) is { } more)
        {
            full = more;
        }

        return full;
    }

    /// <summary>Makes the step that ends at the time of the run, or one that comes some steps later.</summary>
    private static CampInterval Interval(RunPublication root, CampTrials trials, int step = 0)
    {
        long now = root.ElapsedMilliseconds + (step * 500);
        return new CampInterval(previous: now - 500, now: now, definitions: root.Definitions, trials: trials);
    }

    private static CampPolicyContext Context(RunPublication root, RunInventory inventory, CampInterval interval)
    {
        return new CampPolicyContext(candidate: RunCampPolicy.Of(root: root).WithInventory(inventory: inventory),
                interval: interval, night: false, nightfallAt: null);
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
