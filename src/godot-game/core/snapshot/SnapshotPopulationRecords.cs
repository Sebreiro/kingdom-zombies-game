using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Snapshot;

/// <summary>
/// Captures and restores the participant, population, survivor, control lease and succession rows of a run
/// snapshot.
/// </summary>
internal static class SnapshotPopulationRecords
{
    internal static SnapshotParticipantData Capture(FoundationParticipantState row)
    {
        return new SnapshotParticipantData
        {
            BindingId = row.BindingId,
            Label = row.Label,
            Slot = row.Slot,
            Ready = row.Ready,
            PlayerId = row.Actor.PlayerId,
            ActorId = row.Actor.ActorId,
            Position = row.Actor.PositionSubunits,
            Facing = row.Actor.Facing,
            Elapsed = row.Actor.ElapsedMilliseconds,
        };
    }

    internal static FoundationParticipantState RestoreParticipant(SnapshotParticipantData row, string sessionId)
    {
        var actor = new FoundationActorState(sessionId: sessionId, playerId: row.PlayerId, actorId: row.ActorId,
                positionSubunits: row.Position, facing: row.Facing, elapsedMilliseconds: row.Elapsed);
        return new FoundationParticipantState(bindingId: row.BindingId, label: row.Label, slot: row.Slot,
                ready: row.Ready, actor: actor);
    }

    internal static SnapshotPopulationData Capture(RunPopulation row)
    {
        return new SnapshotPopulationData
        {
            Survivors = [.. row.Survivors.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: Capture)],
            Leases = [.. row.Leases.OrderBy(keySelector: item => item.Slot)
                    .Select(selector: Capture)],
            IssuedBindings = [.. row.IssuedBindings.Order(comparer: StringComparer.Ordinal)],
            LastControlGeneration = row.LastControlGeneration,
        };
    }

    internal static RunPopulation Restore(SnapshotPopulationData row)
    {
        return new RunPopulation(survivors: [.. row.Survivors.OrderBy(keySelector: survivor => survivor.Id,
                comparer: StringComparer.Ordinal).Select(selector: Restore)],
                leases: [.. row.Leases.OrderBy(keySelector: lease => lease.Slot).Select(selector: Restore)],
                issuedBindings: row.IssuedBindings.ToImmutableHashSet(equalityComparer: StringComparer.Ordinal),
                lastControlGeneration: row.LastControlGeneration);
    }

    internal static SnapshotLeaseData Capture(ControlLease row)
    {
        return new SnapshotLeaseData
        {
            SessionId = row.SessionId,
            PlayerId = row.PlayerId,
            BindingId = row.BindingId,
            Slot = row.Slot,
            SurvivorId = row.SurvivorId,
            Generation = row.Generation,
            Reassigned = row.Reassigned,
        };
    }

    internal static ControlLease Restore(SnapshotLeaseData row)
    {
        return new ControlLease(sessionId: row.SessionId, playerId: row.PlayerId,
                bindingId: row.BindingId, slot: row.Slot, survivorId: row.SurvivorId, generation: row.Generation,
                reassigned: row.Reassigned);
    }

    internal static SnapshotSuccessionData Capture(SuccessionState row)
    {
        return new SnapshotSuccessionData
        {
            Waiting = [.. row.Waiting.OrderBy(keySelector: item => (item.At, item.Slot))
                    .Select(selector: Capture)],
            Seed = row.Seed,
            DrawPosition = row.DrawPosition,
            RuntimeContract = ReplayRandom.PinnedRuntimeContract,
        };
    }

    internal static SuccessionState Restore(SnapshotSuccessionData row)
    {
        return new SuccessionState(waiting: [.. row.Waiting.OrderBy(keySelector: ticket => (ticket.At, ticket.Slot))
                .Select(selector: Restore)], seed: row.Seed,
                drawPosition: row.DrawPosition);
    }

    private static SnapshotSurvivorData Capture(RunSurvivor row)
    {
        return new SnapshotSurvivorData
        {
            Id = row.Id,
            Position = row.PositionSubunitsExact,
            Facing = row.Facing,
            Health = row.Health,
            Stamina = row.Stamina,
            Role = row.Role,
            Height = row.HeightSubunits,
            LastStaminaSpend = row.LastStaminaSpend,
            JumpStartedAt = row.JumpStartedAt,
            SprintFence = row.SprintFence is { } fence
                    ? new SnapshotFenceData { Generation = fence.generation, Sequence = fence.sequence } : null,
            SprintBlock = row.SprintBlock,
            RestStartedAt = row.RestStartedAt,
            FoodAvailableAt = row.FoodAvailableAt,
            AttackAvailableAt = row.AttackAvailableAt,
            MovementPose = row.MovementPose,
            MovementAt = row.MovementAt,
            StrikeAt = row.StrikeAt,
            Strikes = row.Strikes,
            StrikeAim = row.StrikeAim is { } aim ? SnapshotCombatRecords.Capture(row: aim) : null,
            StruckId = row.StruckId,
            StrikeHand = row.StrikeHand,
            LeftStrike = Capture(row: row.LeftStrike),
            RightStrike = Capture(row: row.RightStrike),
            FlinchAt = row.FlinchAt,
            EatAt = row.EatAt,
            ReachAt = row.ReachAt,
            Fight = SnapshotFightRecords.Capture(row: row),
            Hostile = row.Hostile,
            InsideId = row.InsideId,
        };
    }

    private static RunSurvivor Restore(SnapshotSurvivorData row)
    {
        var survivor = new RunSurvivor(id: row.Id, positionSubunits: 0, facing: row.Facing,
                health: row.Health, stamina: row.Stamina, role: row.Role)
        {
            PositionSubunitsExact = row.Position,
            HeightSubunits = row.Height,
            LastStaminaSpend = row.LastStaminaSpend,
            JumpStartedAt = row.JumpStartedAt,
            SprintFence = row.SprintFence is { } fence ? (fence.Generation, fence.Sequence) : null,
            SprintBlock = row.SprintBlock,
            RestStartedAt = row.RestStartedAt,
            FoodAvailableAt = row.FoodAvailableAt,
            AttackAvailableAt = row.AttackAvailableAt,
            MovementPose = row.MovementPose,
            MovementAt = row.MovementAt,
            StrikeAt = row.StrikeAt,
            Strikes = row.Strikes,
            StrikeAim = row.StrikeAim is { } aim ? SnapshotCombatRecords.Restore(row: aim) : null,
            StruckId = row.StruckId,
            StrikeHand = row.StrikeHand,
            LeftStrike = Restore(row: row.LeftStrike),
            RightStrike = Restore(row: row.RightStrike),
            FlinchAt = row.FlinchAt,
            EatAt = row.EatAt,
            ReachAt = row.ReachAt,
            Hostile = row.Hostile,
            InsideId = row.InsideId,
        };
        return SnapshotFightRecords.Restore(survivor: survivor, row: row.Fight);
    }

    private static SnapshotHandStrikeData? Capture(HandStrike? row)
    {
        return row is null ? null : new SnapshotHandStrikeData
        {
            At = row.At,
            ReadyAt = row.ReadyAt,
            Turn = row.Turn,
            Item = row.Item,
            Heavy = row.Heavy,
        };
    }

    private static HandStrike? Restore(SnapshotHandStrikeData? row)
    {
        return row is null ? null : new HandStrike(at: row.At, readyAt: row.ReadyAt, turn: row.Turn, item: row.Item,
                heavy: row.Heavy);
    }

    private static SnapshotWaitData Capture(SuccessionWait row)
    {
        return new SnapshotWaitData
        {
            BindingId = row.BindingId,
            Epoch = row.Epoch,
            Slot = row.Slot,
            At = row.At,
        };
    }

    private static SuccessionWait Restore(SnapshotWaitData row)
    {
        return new SuccessionWait(bindingId: row.BindingId, epoch: row.Epoch, slot: row.Slot, at: row.At);
    }
}
