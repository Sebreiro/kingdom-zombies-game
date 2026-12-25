using System;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Verifies how long the memory of the camp trials (<see cref="CampTrials"/>) keeps an answer.</summary>
[Trait("Tier", "1")]
public sealed class CampTrialMemoryTests
{
    /// <summary>
    /// A run that is restored into a living session starts with an empty memory. In the saved run the full stack of a
    /// gatherer comes from an older game, where a stack held less, so no more food fits. Its things and its clock are
    /// those that the session remembers. It must leave its plant, as in a session that remembers nothing.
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
        Restored(session: session, data: older).Inventory.Items.SequenceEqual(second: remembered.Items)
                .ShouldBeTrue();
        CampCoherenceTests.LockStep(first: session, second: fresh, steps: Enumerable.Repeat(element: 250L, count: 8));
        same.Step(elapsedMilliseconds: 250);
        Activity(session: same, id: picker.SurvivorId).ShouldBe(expected: (picker.Kind, picker.TargetId));
        Activity(session: session, id: picker.SurvivorId).ShouldNotBe(expected: (picker.Kind, picker.TargetId));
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
