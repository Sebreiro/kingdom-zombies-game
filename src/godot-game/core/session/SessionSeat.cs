using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Session;

/// <summary>
/// The place that a player gets at its entry: with a survivor, or in the queue for the next free one. It is a plan
/// only. <see cref="SessionRoster"/> publishes all of it in one revision.
/// </summary>
internal sealed record SessionSeat
{
    internal required FoundationParticipantState Participant { get; init; }
    internal required RunPopulation Population { get; init; }
    internal required SuccessionState Succession { get; init; }

    /// <summary>Gets what the player learns about its entry.</summary>
    internal required EntryKind Kind { get; init; }

    /// <summary>
    /// Decides the place of a new player. The survivor that the run remembers for it comes first, then a drawn free
    /// one. When nobody is free the player stands at the main building and waits. Null means that the binding cannot be
    /// used.
    /// </summary>
    internal static SessionSeat? Find(RunPublication current, string? known, string playerId, string bindingId,
            string actorId, string label)
    {
        int slot = Enumerable.Range(start: 1, count: current.Definitions.PlayerLimit)
                .First(predicate: candidate => !current.Snapshot.Participants.Any(
                        predicate: participant => participant.Slot == candidate));
        string sessionId = current.Snapshot.SessionId;
        ImmutableArray<RunSurvivor> free = current.Population.LastControlGeneration == long.MaxValue ? []
                : current.Population.Candidates();
        if (free.IsEmpty)
        {
            return Wait(current: current, slot: slot, bindingId: bindingId, label: label,
                    actor: new FoundationActorState(sessionId: sessionId, playerId: playerId, actorId: actorId,
                            positionSubunits: current.World.MainBuilding.X - current.World.Origin.X, facing: 1,
                            elapsedMilliseconds: 0));
        }

        (RunSurvivor chosen, SuccessionState succession) = free.FirstOrDefault(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: known)) is { } own ? (own, current.Succession)
                : RunSuccession.Draw(candidates: free, state: current.Succession);
        RunPopulation? population = current.Population.Reserve(sessionId: sessionId, playerId: playerId,
                bindingId: bindingId, slot: slot, survivorId: chosen.Id);
        return population?.Leases[^1] is not { } lease ? null : new SessionSeat
        {
            Participant = Of(lease: lease, survivor: chosen, actorId: actorId, label: label),
            Population = population,
            Succession = succession,
            Kind = Judge(population: current.Population, known: known, given: lease.SurvivorId),
        };
    }

    /// <summary>Gives the place of a player that has just come in. It stands where its survivor stands.</summary>
    internal static FoundationParticipantState Of(ControlLease lease, RunSurvivor survivor, string actorId,
            string label)
    {
        return new FoundationParticipantState(bindingId: lease.BindingId, label: label, slot: lease.Slot, ready: false,
                actor: new FoundationActorState(sessionId: lease.SessionId, playerId: lease.PlayerId, actorId: actorId,
                        positionSubunits: survivor.PositionSubunits, facing: survivor.Facing,
                        elapsedMilliseconds: 0));
    }

    /// <summary>Puts a player without a survivor at the end of the queue. It has to press nothing.</summary>
    private static SessionSeat? Wait(RunPublication current, int slot, string bindingId, string label,
            FoundationActorState actor)
    {
        return current.Population.Issue(bindingId: bindingId) is not { } population ? null : new SessionSeat
        {
            Participant = new FoundationParticipantState(bindingId: bindingId, label: label, slot: slot, ready: false,
                    actor: actor),
            Population = population,
            Succession = current.Succession.WithWaiting(waiting: current.Succession.Waiting.Add(
                    item: new SuccessionWait(bindingId: bindingId, epoch: SuccessionWait.NeverControlled, slot: slot,
                            at: current.ElapsedMilliseconds))),
            Kind = EntryKind.Waiting,
        };
    }

    /// <summary>
    /// Compares the survivor that a player gets with the one that the run remembers for it. A survivor that is no
    /// longer on the side of the camp counts as dead.
    /// </summary>
    private static EntryKind Judge(RunPopulation population, string? known, string given)
    {
        if (known is null)
        {
            return EntryKind.Assigned;
        }

        if (StringComparer.Ordinal.Equals(x: known, y: given))
        {
            return EntryKind.Returned;
        }

        return population.Survivors.Any(predicate: survivor => survivor.EligibleForControl
                && StringComparer.Ordinal.Equals(x: survivor.Id, y: known)) ? EntryKind.AssignedTaken
                : EntryKind.AssignedDead;
    }
}
