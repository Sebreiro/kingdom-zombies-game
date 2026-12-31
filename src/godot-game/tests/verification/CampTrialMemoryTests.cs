using System;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies how long the memory of the camp trials (<see cref="CampTrials"/>) keeps an answer.</summary>
[Trait("Tier", "1")]
public sealed class CampTrialMemoryTests
{
    /// <summary>
    /// A run that is restored into a living session starts with an empty memory. In the saved run the stack of a
    /// gatherer comes from an older game, where a stack held less. Its things and its clock are those that the session
    /// remembers. The present limit is the higher one, so the gatherer stays at its plant, and the session goes on like
    /// one that remembers nothing.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Restore_IntoALivingSession_ForgetsTheAnswers(int later)
    {
        FoundationSession session = CampJobsFixtureTests.Camp();
        CampHuntTests.Until(session: session, done: () => Picker(session: session) is not null, limit: 30);
        CampActivity picker = Picker(session: session).ShouldNotBeNull();
        session.Step(elapsedMilliseconds: 250);
        Activity(session: session, id: picker.SurvivorId).ShouldBe(expected: (picker.Kind, picker.TargetId));
        byte[] saved = session.CaptureRunSnapshot();
        JsonObject root = JsonNode.Parse(utf8Json: saved).ShouldNotBeNull().AsObject();
        JsonNode stack = root["Inventory"].ShouldNotBeNull()["Items"].ShouldNotBeNull().AsArray().Single(
                predicate: item => item.ShouldNotBeNull()["Id"].ShouldNotBeNull().GetValue<long>()
                        == picker.Cargo[0]).ShouldNotBeNull();
        JsonNode layout = stack["Layout"].ShouldNotBeNull();
        (layout["MaximumStack"], layout["Legacy"]) = (stack["Quantity"].ShouldNotBeNull().GetValue<int>(), true);
        byte[] older = Encoding.UTF8.GetBytes(s: root.ToJsonString());
        for (int step = 0; step < later; step++)
        {
            session.Step(elapsedMilliseconds: 250);
        }

        FoundationSession same = Restored(session: CampJobsFixtureTests.Camp(), data: saved);
        FoundationSession fresh = Restored(session: CampJobsFixtureTests.Camp(), data: older);
        RunInventory remembered = session.Inventory;
        CampTrials memory = Memory(session: session);
        Restored(session: session, data: older).Inventory.Items.SequenceEqual(second: remembered.Items)
                .ShouldBeTrue();
        Memory(session: session).ShouldNotBeSameAs(expected: memory);
        CampCoherenceTests.LockStep(first: session, second: fresh, steps: Enumerable.Repeat(element: 250L, count: 8));
        for (int step = 0; step < 8; step++)
        {
            same.Step(elapsedMilliseconds: 250);
        }

        Activity(session: session, id: picker.SurvivorId).ShouldBe(expected: Activity(session: same,
                id: picker.SurvivorId));
        Activity(session: session, id: picker.SurvivorId).ShouldBe(expected: (picker.Kind, picker.TargetId));
    }

    /// <summary>
    /// An answer that nobody asks for in a step is gone at the first question of the next step, also when every other
    /// question is answered from memory. So it cannot keep an old inventory. An answer that is asked in each step
    /// stays, also in steps that take no time.
    /// </summary>
    [Theory]
    [InlineData(250)]
    [InlineData(0)]
    public void Answer_NotAskedInAStep_IsDropped(int elapsed)
    {
        FoundationSession session = CampJobsFixtureTests.Camp();
        session.Step(elapsedMilliseconds: 250);
        RunPublication root = CampSafetyTests.Root(session: session);
        CampActivity activity = root.Camp.People.Activities[0];
        RunSurvivor person = SurvivorsMeleeTests.Survivor(session: session, id: activity.SurvivorId);
        var trials = new CampTrials();
        void Ask(int step, params (string question, bool tried)[] questions)
        {
            var interval = new CampInterval(previous: (step - 1) * elapsed, now: step * elapsed,
                    definitions: root.Definitions, trials: trials);
            foreach ((string question, bool tried) in questions)
            {
                bool ran = false;
                _ = trials.Ask(context: new CampPolicyContext(candidate: RunCampPolicy.Of(root: root),
                        interval: interval, night: false, nightfallAt: null), survivor: person, activity: activity,
                        question: question, trial: () => ran = true);
                ran.ShouldBe(expected: tried, customMessage: FormattableString.Invariant(
                        formattable: $"{question} in step {step}"));
            }
        }

        Ask(step: 1, ("always", true), ("sometimes", true), ("always", false));
        Ask(step: 2, ("sometimes", false), ("always", false));
        Ask(step: 3, ("always", false));
        Ask(step: 4, ("always", false), ("sometimes", true), ("sometimes", false));
        Ask(step: 5, ("sometimes", false));
        Ask(step: 6, ("sometimes", false), ("always", true));
    }

    /// <summary>
    /// Gets the memory of the session. No answer in it can differ from a new trial, so only the memory itself shows
    /// that a restore gives an empty one.
    /// </summary>
    private static CampTrials Memory(FoundationSession session)
    {
        return typeof(SessionRevisions).GetField(name: "_trials", bindingAttr: BindingFlags.NonPublic
                | BindingFlags.Instance).ShouldNotBeNull().GetValue(obj: session.Revisions)
                .ShouldBeOfType<CampTrials>();
    }

    /// <summary>Gets the record of a gatherer at a plant that has a stack with the food of this plant.</summary>
    private static CampActivity? Picker(FoundationSession session)
    {
        RunPublication root = CampSafetyTests.Root(session: session);
        return root.Camp.People.Activities.FirstOrDefault(predicate: row => row.Kind == CampActivityKind.Gathering
                && row.Cargo.Length == 1 && root.Camp.Resources.Plants.Any(predicate: plant => plant.Stock > 1
                        && StringComparer.Ordinal.Equals(x: plant.Id, y: row.TargetId)
                        && StringComparer.Ordinal.Equals(x: plant.Food, y: root.Inventory.Find(
                                itemId: row.Cargo[0])?.DefinitionId)));
    }

    private static (CampActivityKind kind, string? target) Activity(FoundationSession session, string id)
    {
        CampActivity activity = CampSafetyTests.Root(session: session).Camp.People.ActivityOf(survivorId: id)
                .ShouldNotBeNull();
        return (activity.Kind, activity.TargetId);
    }

    private static FoundationSession Restored(FoundationSession session, byte[] data)
    {
        session.TryRestoreRunSnapshot(data: data, error: out string? error).ShouldBeTrue(customMessage: error);
        return session;
    }
}
