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
        string? nonce = Environment.GetEnvironmentVariable(variable: "KZ_LAN_NONCE");
        return seed is not null && StringComparer.Ordinal.Equals(x: seed, y: nonce)
                && Environment.GetEnvironmentVariable(variable: "KZ_LAN_ROLE") is "solo"
                && Environment.GetEnvironmentVariable(variable: "KZ_LAN_INPUT_DRIVER")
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

    /// <summary>Gets the hidden facts of the run, or null when the run does not live here.</summary>
    internal static JsonElement? ReadCampaignAudit(this FoundationCoordinator coordinator)
    {
        return coordinator.Session?.ReadCampaignAudit();
    }

    /// <summary>Closes the victory card like its button; false when nothing was closed.</summary>
    internal static bool ContinueAfterVictory(this FoundationCoordinator coordinator)
    {
        return coordinator.DismissVictory();
    }

    /// <summary>
    /// Runs one fixture request for the local survivor. False means that the driver asked for something impossible,
    /// and its request fails. Two hits are different, because a driver may want to see their refusal in the run action
    /// feedback: every answer to a portal hit counts as delivered, and "AccessLost" to a structure hit. A host without
    /// a living survivor gets "AccessLost" to both. A guest sends its portal hit to the host, which refuses it. Only a
    /// run that a fixture started takes hits; each run that lives here takes a step, also an ordinary or a loaded one.
    /// </summary>
    internal static bool FixtureAction(this FoundationCoordinator coordinator, string action, JsonElement request)
    {
        if (action is "fixture-portal-attack" && !coordinator.IsHost)
        {
            return coordinator.SubmitRunAction(kind: action, request: request).HasValue;
        }

        if (coordinator.Session is not { } session)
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

        if (coordinator.FixtureName is null)
        {
            return false;
        }

        bool refusable = action is "fixture-portal-attack" or "fixture-structure-attack";
        (string survivorId, long generation, long) owner = coordinator.LocalRunControl ?? default;
        if (owner.generation <= 0 && !refusable)
        {
            return false;
        }

        long sequence = checked(++coordinator.Requests.Sequence);
        (string status, bool replayed) = ("AccessLost", false);
        if (owner.generation > 0)
        {
            (status, replayed, _) = coordinator.Access.DispatchBoundRunAction(sender: 0,
                    key: (owner.survivorId, owner.generation, sequence), kind: action, request: request);
        }

        coordinator.Requests.RunActionFeedback = (sequence, action, status, replayed);
        return action is "fixture-portal-attack" || status is not ("AccessLost" or "InvalidAction")
                || (refusable && status is "AccessLost");
    }
#endif
}
