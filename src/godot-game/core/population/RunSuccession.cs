using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Population;

/// <summary>
/// Orders the players who wait, after a death by their request and without a survivor from their join, and leases
/// untouched existing survivors.
/// </summary>
internal static class RunSuccession
{
    internal static SuccessionState Start(string secret)
    {
        uint hash = 2166136261;
        foreach (char unit in secret)
        {
            hash = unchecked((hash ^ unit) * 16777619);
        }

        return new SuccessionState(waiting: [], seed: unchecked((int)hash), drawPosition: 0);
    }

    internal static SuccessionBatch Prepare(RunPublication current, ImmutableArray<SuccessionRequest> requests,
            ImmutableDictionary<(string binding, long epoch), SuccessionAck> acknowledgments)
    {
        SuccessionState state = current.Succession;
        ImmutableArray<SuccessionAttempt>.Builder attempts =
                ImmutableArray.CreateBuilder<SuccessionAttempt>(initialCapacity: requests.Length);
        foreach (SuccessionRequest request in requests)
        {
            (SuccessionAttempt attempt, SuccessionWait? ticket) = Check(current: current, state: state,
                    request: request, acks: acknowledgments);
            attempts.Add(item: attempt);
            if (ticket is not null)
            {
                state = state.WithWaiting(waiting: state.Waiting.Add(item: ticket));
            }

            if (attempt.Stamp)
            {
                acknowledgments = acknowledgments.SetItem(key: (request.BindingId, request.DeathGeneration),
                        value: new SuccessionAck(sequence: request.Sequence, status: attempt.Status));
            }
        }

        return new SuccessionBatch(state: state, attempts: attempts.MoveToImmutable(),
                acknowledgments: acknowledgments);
    }

    /// <summary>
    /// Empties the waiting requests of a lost run. Its last players may still leave, and no freed survivor may go to
    /// somebody who waits.
    /// </summary>
    internal static SuccessionState WhileOpen(SuccessionState state, bool ended)
    {
        return ended && !state.Waiting.IsEmpty ? state.WithWaiting(waiting: []) : state;
    }

    internal static SuccessionFrame Settle(RunPopulation population,
            ImmutableArray<FoundationParticipantState> participants, LootState loot, SuccessionState state)
    {
        if (state.Waiting.IsEmpty)
        {
            return new SuccessionFrame(population: population, participants: participants, state: state);
        }

        ImmutableArray<SuccessionWait>.Builder waiting = ImmutableArray.CreateBuilder<SuccessionWait>();
        foreach (SuccessionWait ticket in state.Waiting.OrderBy(keySelector: ticket => (ticket.At, ticket.Slot)))
        {
            if (Claim(participants: participants, loot: loot, ticket: ticket) is not var (participant, retired)
                    || population.FindLivingControl(bindingId: ticket.BindingId) is not null
                    || Defeated(population: population))
            {
                continue;
            }

            ImmutableArray<RunSurvivor> candidates = population.Candidates();
            if (candidates.IsEmpty || population.LastControlGeneration == long.MaxValue)
            {
                waiting.Add(item: ticket);
                continue;
            }

            (RunSurvivor chosen, state) = Draw(candidates: candidates, state: state);
            population = population.AssignSuccessor(retired: retired, successor: chosen);
            participants = participants.Replace(oldValue: participant, newValue: participant.FollowControl(
                    survivor: chosen));
        }

        return new SuccessionFrame(population: population, participants: participants,
                state: state.WithWaiting(waiting: waiting.ToImmutable()));
    }

    /// <summary>
    /// Chooses one of the free survivors with the saved stream, and gives the stream behind the draw. The caller
    /// publishes it with the choice. One survivor needs no draw. When the stream is used up it is the first one, so no
    /// guest can stop the run by coming and going.
    /// </summary>
    internal static (RunSurvivor chosen, SuccessionState state) Draw(ImmutableArray<RunSurvivor> candidates,
            SuccessionState state)
    {
        if (candidates.Length == 1 || state.DrawPosition >= ReplayRandom.MaxDrawPosition)
        {
            return (candidates[0], state);
        }

        var random = new ReplayRandom(seed: state.Seed, runtimeContract: ReplayRandom.PinnedRuntimeContract,
                drawPosition: state.DrawPosition);
        long limit = long.MaxValue - long.MaxValue % candidates.Length;
        long draw;
        do
        {
            draw = random.Draw();
        }
        while (draw >= limit);
        return (candidates[(int)(draw % candidates.Length)], new SuccessionState(waiting: state.Waiting,
                seed: state.Seed, drawPosition: random.DrawPosition));
    }

    /// <summary>Gets the last death of a survivor under the control of a binding, or null.</summary>
    internal static LootDeath? LatestDeath(LootState loot, string binding)
    {
        return loot.Deaths.Values.Where(predicate: death => death.Lease is { } lease
                && StringComparer.Ordinal.Equals(x: lease.BindingId, y: binding))
                .MaxBy(keySelector: death => death.Lease?.Generation ?? 0);
    }

    internal static SuccessionView? Read(RunPublication current, string binding)
    {
        ImmutableArray<FoundationParticipantState> participants = current.Snapshot.Participants;
        if (Find(participants: participants, binding: binding) is null)
        {
            return null;
        }

        ControlLease? lease = current.Population.FindLivingControl(bindingId: binding);
        LootDeath? death = LatestDeath(loot: current.Loot, binding: binding);
        decimal? opensAt = death?.At + current.Definitions.RespawnDelay;
        SuccessionStatus status = ViewStatus(current: current, binding: binding, lease: lease, opensAt: opensAt);
        return new SuccessionView(status: status, survivorId: lease?.SurvivorId, generation: lease?.Generation,
                deathGeneration: death?.Lease?.Generation, opensAt: opensAt, deathContact: death?.Contact,
                teammates: Teammates(current: current, binding: binding));
    }

    internal static ImmutableArray<SuccessionOutcome> Complete(RunPublication current,
            ImmutableArray<SuccessionRequest> requests, SuccessionBatch batch, bool published,
            ref ImmutableDictionary<(string binding, long epoch), SuccessionAck> receipts)
    {
        if (published)
        {
            receipts = batch.Acknowledgments;
        }

        ImmutableArray<SuccessionOutcome>.Builder results =
                ImmutableArray.CreateBuilder<SuccessionOutcome>(initialCapacity: requests.Length);
        for (int index = 0; index < requests.Length; index++)
        {
            SuccessionRequest request = requests[index];
            SuccessionAttempt attempt = batch.Attempts[index];
            SuccessionView? view = attempt.Status == SuccessionStatus.AccessLost ? null : Read(current: current,
                    binding: request.BindingId);
            SuccessionStatus status = attempt.Status;
            if (status == SuccessionStatus.Waiting && !published)
            {
                status = SuccessionStatus.Rejected;
            }
            else if (status == SuccessionStatus.Waiting && view?.Status == SuccessionStatus.Active)
            {
                status = SuccessionStatus.Assigned;
                (string binding, long epoch) key = (request.BindingId, request.DeathGeneration);
                if (receipts.TryGetValue(key: key, value: out SuccessionAck? ack) && ack.Sequence == request.Sequence)
                {
                    receipts = receipts.SetItem(key: key,
                            value: new SuccessionAck(sequence: ack.Sequence, status: status));
                }
            }

            results.Add(item: new SuccessionOutcome(status: status, view: view, replayed: attempt.Replayed));
        }

        return results.MoveToImmutable();
    }

    /// <summary>
    /// Gets who waits with a ticket, and the control that the new one follows. A player who never had a survivor needs
    /// no death and can still load the world; its control has the number 0. Null drops the ticket: the player left, or
    /// the ticket belongs to an older death.
    /// </summary>
    private static (FoundationParticipantState participant, ControlLease retired)? Claim(
            ImmutableArray<FoundationParticipantState> participants, LootState loot, SuccessionWait ticket)
    {
        if (ticket.Epoch == SuccessionWait.NeverControlled)
        {
            FoundationParticipantState? watcher = participants.FirstOrDefault(predicate: participant =>
                    StringComparer.Ordinal.Equals(x: participant.BindingId, y: ticket.BindingId));
            return watcher is null ? null : (watcher, new ControlLease(sessionId: watcher.Actor.SessionId,
                    playerId: watcher.Actor.PlayerId, bindingId: watcher.BindingId, slot: watcher.Slot,
                    survivorId: "", generation: SuccessionWait.NeverControlled));
        }

        return Find(participants: participants, binding: ticket.BindingId) is { } dead
                && LatestDeath(loot: loot, binding: ticket.BindingId)?.Lease is { } retired
                && retired.Generation == ticket.Epoch ? (dead, retired) : null;
    }

    private static (SuccessionAttempt attempt, SuccessionWait? ticket) Check(RunPublication current,
            SuccessionState state, SuccessionRequest request,
            ImmutableDictionary<(string binding, long epoch), SuccessionAck> acks)
    {
        FoundationParticipantState? participant = Find(participants: current.Snapshot.Participants,
                binding: request.BindingId);
        if (participant is null || !StringComparer.Ordinal.Equals(x: current.Snapshot.SessionId, y: request.SessionId))
        {
            return (new SuccessionAttempt(status: SuccessionStatus.AccessLost), null);
        }

        LootDeath? death = LatestDeath(loot: current.Loot, binding: request.BindingId);
        if (death is not { Lease: { } retired } || retired.Generation != request.DeathGeneration)
        {
            return (new SuccessionAttempt(status: SuccessionStatus.StaleDeath), null);
        }

        if (request.Sequence <= 0)
        {
            return (new SuccessionAttempt(status: SuccessionStatus.StaleRequest), null);
        }

        if (acks.TryGetValue(key: (request.BindingId, request.DeathGeneration), value: out SuccessionAck? old)
                && request.Sequence <= old.Sequence)
        {
            bool replay = request.Sequence == old.Sequence;
            return (new SuccessionAttempt(status: replay ? old.Status : SuccessionStatus.StaleRequest,
                    replayed: replay), null);
        }

        decimal opensAt = death.At + current.Definitions.RespawnDelay;
        ControlLease? lease = current.Population.FindLivingControl(bindingId: request.BindingId);
        SuccessionStatus status = ViewStatus(current: current, binding: request.BindingId, lease: lease,
                opensAt: opensAt);
        if (status != SuccessionStatus.Ready)
        {
            return (new SuccessionAttempt(status: status, stamp: true), null);
        }

        bool pending = state.Waiting.Any(predicate: ticket => StringComparer.Ordinal.Equals(
                x: ticket.BindingId, y: request.BindingId));
        var queued = new SuccessionWait(bindingId: request.BindingId, epoch: request.DeathGeneration,
                slot: participant.Slot, at: current.ElapsedMilliseconds);
        return (new SuccessionAttempt(status: SuccessionStatus.Waiting, stamp: true), pending ? null : queued);
    }

    private static SuccessionStatus ViewStatus(RunPublication current, string binding,
            ControlLease? lease, decimal? opensAt)
    {
        if (lease is not null)
        {
            return SuccessionStatus.Active;
        }

        if (Defeated(population: current.Population))
        {
            return SuccessionStatus.Defeated;
        }

        if (current.Succession.Waiting.Any(predicate: wait => StringComparer.Ordinal.Equals(
                x: wait.BindingId, y: binding)))
        {
            return SuccessionStatus.Waiting;
        }

        return opensAt is null ? SuccessionStatus.StaleDeath : current.ElapsedMilliseconds < opensAt
                ? SuccessionStatus.Early : SuccessionStatus.Ready;
    }

    private static ImmutableArray<SuccessionTeammate> Teammates(RunPublication current, string binding)
    {
        ImmutableArray<SuccessionTeammate>.Builder teammates = ImmutableArray.CreateBuilder<SuccessionTeammate>();
        foreach (FoundationParticipantState participant in current.Snapshot.Participants.OrderBy(
                keySelector: participant => participant.Slot))
        {
            if (participant.Ready && !StringComparer.Ordinal.Equals(x: participant.BindingId, y: binding)
                    && current.Population.FindLivingControl(bindingId: participant.BindingId) is { } lease)
            {
                teammates.Add(item: new SuccessionTeammate(bindingId: participant.BindingId, slot: participant.Slot,
                        survivorId: lease.SurvivorId));
            }
        }

        return teammates.ToImmutable();
    }

    private static FoundationParticipantState? Find(ImmutableArray<FoundationParticipantState> participants,
            string binding)
    {
        return participants.FirstOrDefault(predicate: participant => participant.Ready
                && StringComparer.Ordinal.Equals(x: participant.BindingId, y: binding));
    }

    private static bool Defeated(RunPopulation population)
    {
        return !population.Survivors.Any(predicate: survivor => survivor.EligibleForControl);
    }
}
