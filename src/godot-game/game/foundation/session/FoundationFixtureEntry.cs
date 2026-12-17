#if DEBUG
using System;
using System.Text.Json;
using KingdomZombies.Foundation.Automation;
#endif

namespace KingdomZombies.Foundation.Session;

/// <summary>The proof entry points: the observed-world proof switch and the debug fixture actions.</summary>
internal static class FoundationFixtureEntry
{
    internal static bool HasObservedWorldProof()
    {
#if DEBUG
        string? seed = Environment.GetEnvironmentVariable(variable: "KZ_RUN_WORLD_PROOF");
        string? nonce = Environment.GetEnvironmentVariable(variable: "PHASE3_NONCE");
        return seed is not null && StringComparer.Ordinal.Equals(x: seed, y: nonce)
                && Environment.GetEnvironmentVariable(variable: "PHASE3_ROLE") is "solo"
                && Environment.GetEnvironmentVariable(variable: "PHASE3_INPUT_DRIVER")
                        is "synthetic-native-ParseInputEvent"
                && FoundationObservationScope.Directory() is not null;
#else
        return false;
#endif
    }

#if DEBUG
    internal static bool ObserveLethalAttack(this FoundationCoordinator coordinator)
    {
        return HasObservedWorldProof() && coordinator.Session is { } session
                && coordinator.Access.RunIdentity(sender: 0) is { } identity
                && coordinator.Access.ReadBoundRunControl(sender: 0) is { generation: > 0 } owner
                && session.DispatchRunAction(identity: identity, key: (owner.survivorId, owner.generation,
                        checked(++coordinator.Requests.Sequence)), kind: "proof-lethal",
                        request: JsonSerializer.SerializeToElement(value: new object())).status is "Applied";
    }

    internal static bool FixtureAction(this FoundationCoordinator coordinator, string action, JsonElement request)
    {
        if (coordinator.FixtureName is null || coordinator.Session is not { } session)
        {
            return false;
        }

        if (action is "fixture-step")
        {
            long elapsed = request.GetProperty(propertyName: "Elapsed").GetInt64();
            if (elapsed is <= 0 or > 180000)
            {
                return false;
            }

            session.Step(elapsedMilliseconds: elapsed);
            return true;
        }

        if (coordinator.LocalRunControl is not { generation: > 0 } owner)
        {
            return false;
        }

        long sequence = checked(++coordinator.Requests.Sequence);
        (string status, bool replayed, _) = coordinator.Access.DispatchBoundRunAction(sender: 0,
                key: (owner.survivorId, owner.generation, sequence), kind: action, request: request);
        coordinator.Requests.RunActionFeedback = (sequence, action, status, replayed);
        return status is not ("AccessLost" or "InvalidAction");
    }
#endif
}
