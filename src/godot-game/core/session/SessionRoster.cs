using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Keeps the participants of one <see cref="FoundationSession"/> under its lock: reserving, readying and
/// removing bindings, their held movement intents, actor contact points and closing acceptance.
/// </summary>
internal sealed class SessionRoster
{
    internal SessionRoster(FoundationSession owner)
    {
        _owner = owner;
    }

    /// <summary>Gets whether a player number is free. Without a free survivor the new player watches first.</summary>
    internal bool HasPlace => Active && !IsFull;

    /// <summary>Gets whether all player numbers are taken.</summary>
    internal bool IsFull => Publication is { } current
            && current.Snapshot.Participants.Length >= current.Definitions.PlayerLimit;

    /// <summary>
    /// Lets a player in, in one revision. It gets a free survivor or waits for one. False means that the run is lost
    /// or closed, no player number is free, or the binding or the player is already there.
    /// </summary>
    internal bool AddParticipant(string bindingId, string playerId, string actorId, string label)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            if (!HasPlace || current.Campaign.Ended || current.Snapshot.Participants.Any(predicate: participant =>
                    StringComparer.Ordinal.Equals(x: participant.Actor.PlayerId, y: playerId)))
            {
                return false;
            }

            var seat = SessionSeat.Find(current: current, known: _owner.Persistence.Links.Find(player: playerId),
                    playerId: playerId, bindingId: bindingId, actorId: actorId, label: label);
            if (seat is null || !_owner.Revisions.TryPublish(
                    participants: current.Snapshot.Participants.Add(item: seat.Participant),
                    population: seat.Population, succession: seat.Succession))
            {
                return false;
            }

            _entries[key: bindingId] = seat.Kind;
            return true;
        }
    }

    /// <summary>
    /// Moves the survivor of a silent player to its new connection, see <see cref="SessionEntry.Replace"/>. What the
    /// old connection held ends with its lease: the bag closes and the bow goes down. The run remembers the survivor in
    /// the same step, because the new connection can end before it plays, and then nothing else would tell it.
    /// </summary>
    internal bool Replace(string oldBindingId, string bindingId, string actorId, string label)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            FoundationParticipantState? old = Find(snapshot: current.Snapshot, bindingId: oldBindingId);
            ControlLease? held = current.Population.FindLivingControl(bindingId: oldBindingId);
            if (!Active || current.Campaign.Ended || old is null || held is null || oldBindingId is "local")
            {
                return false;
            }

            RunPopulation? population = current.Population.Release(bindingId: oldBindingId,
                    now: current.ElapsedMilliseconds).Reserve(sessionId: current.Snapshot.SessionId,
                            playerId: old.Actor.PlayerId, bindingId: bindingId, slot: old.Slot,
                            survivorId: held.SurvivorId);
            if (population?.Leases[^1] is not { } lease
                    || !StringComparer.Ordinal.Equals(x: lease.SurvivorId, y: held.SurvivorId)
                    || !_owner.Revisions.TryPublish(participants: current.Snapshot.Participants.Replace(oldValue: old,
                            newValue: SessionSeat.Of(lease: lease, survivor: population.ForLease(lease: lease),
                                    actorId: actorId, label: label)), population: population))
            {
                return false;
            }

            if (old.Ready)
            {
                _owner.Persistence.Links = _owner.Persistence.Links.With(player: old.Actor.PlayerId,
                        survivor: held.SurvivorId);
            }

            Forget(bindingId: oldBindingId);
            _entries[key: bindingId] = EntryKind.Returned;
            return true;
        }
    }

    /// <summary>Keeps what the player got who opened a saved run.</summary>
    internal void Welcome(string bindingId, EntryKind kind)
    {
        lock (Gate)
        {
            _entries[key: bindingId] = kind;
        }
    }

    /// <summary>Gets what a present player got at its entry, or null.</summary>
    internal EntryKind? Entry(string bindingId)
    {
        lock (Gate)
        {
            return _entries.TryGetValue(key: bindingId, value: out EntryKind kind) ? kind : null;
        }
    }

    internal bool MarkReady(string bindingId)
    {
        lock (Gate)
        {
            FoundationParticipantState? participant = Find(snapshot: _owner.Snapshot, bindingId: bindingId);
            if (!Active || participant is null || participant.Ready)
            {
                return false;
            }

            return _owner.Revisions.TryPublish(
                    participants: _owner.Snapshot.Participants.Select(selector: current => current == participant
                            ? new FoundationParticipantState(bindingId: current.BindingId, label: current.Label,
                                    slot: current.Slot, ready: true, actor: current.Actor) : current));
        }
    }

    /// <summary>
    /// Takes a player out of the run. The run remembers its survivor in the same step: the living one, else the last
    /// one that died under this player. A player who gave up before the first moment in the run controlled nobody, so
    /// the run remembers what it knew before.
    /// </summary>
    internal bool RemoveParticipant(string bindingId)
    {
        lock (Gate)
        {
            FoundationParticipantState? participant = Find(snapshot: _owner.Snapshot, bindingId: bindingId);
            if (!Active || participant is null || bindingId is "local")
            {
                return false;
            }

            string? last = _owner.Population.FindLivingControl(bindingId: bindingId)?.SurvivorId
                    ?? RunSuccession.LatestDeath(loot: Publication.Loot, binding: bindingId)?.SurvivorId;
            if (!_owner.Revisions.TryPublish(
                    participants: _owner.Snapshot.Participants.Where(predicate: p => p != participant),
                    population: _owner.Population.Release(bindingId: bindingId,
                            now: _owner.Publication.ElapsedMilliseconds)))
            {
                return false;
            }

            if (participant.Ready && last is not null)
            {
                _owner.Persistence.Links = _owner.Persistence.Links.With(player: participant.Actor.PlayerId,
                        survivor: last);
            }

            Forget(bindingId: bindingId);
            return true;
        }
    }

    internal void StopHeldMovement(string bindingId)
    {
        lock (Gate)
        {
            if (Intents.TryGetValue(key: bindingId, value: out (long generation, FoundationHeldIntent intent) held)
                    && (held.intent.Direction != 0 || held.intent.Sprint))
            {
                Intents[bindingId] = (held.generation, new FoundationHeldIntent(sequence: held.intent.Sequence,
                        direction: 0));
            }

            _owner.Postures.Rest(bindingId: bindingId);
        }
    }

    internal bool TryAccept(FoundationMovementCommand command, string trustedBinding, string trustedPlayer,
            string trustedActor)
    {
        ArgumentNullException.ThrowIfNull(argument: command);
        lock (Gate)
        {
            FoundationParticipantState? participant = Find(snapshot: _owner.Snapshot, bindingId: trustedBinding);
            ControlLease? lease = _owner.Population.FindLivingControl(bindingId: trustedBinding);
            if (!Active || participant is null || !participant.Ready || lease is null || lease.Reassigned
                    || command.Direction is < -1 or > 1
                    || !Matches(command: command, participant: participant, trustedPlayer: trustedPlayer,
                            trustedActor: trustedActor)
                    || !FreshIntent(lease: lease, sequence: command.Sequence))
            {
                return false;
            }

            Intents[trustedBinding] = (lease.Generation, new FoundationHeldIntent(sequence: command.Sequence,
                    direction: command.Direction));
            return true;
        }
    }

    internal void Close()
    {
        lock (Gate)
        {
            Active = false;
            Intents.Clear();
            FoodRequests.Clear();
            AttackRequests.Clear();
            CampRequests.Clear();
            RespawnReceipts = RespawnReceipts.Clear();
        }
    }

    internal static WorldPoint ActorContact(RunPublication current, FoundationParticipantState participant)
    {
        return current.Population.FindLease(bindingId: participant.BindingId) is { } lease
                ? current.World.ActorContact(survivor: current.Population.ForLease(lease: lease))
                : current.World.ActorContact(actor: participant.Actor);
    }

    internal bool FreshIntent(ControlLease lease, long sequence)
    {
        return sequence > 0 && (!Intents.TryGetValue(key: lease.BindingId,
                value: out (long generation, FoundationHeldIntent intent) previous)
                || previous.generation != lease.Generation || sequence > previous.intent.Sequence);
    }

    internal static FoundationParticipantState? Find(FoundationSnapshot snapshot, string bindingId)
    {
        return snapshot.Participants.FirstOrDefault(predicate: participant => StringComparer.Ordinal.Equals(
                x: participant.BindingId, y: bindingId));
    }

    internal void RequireActive()
    {
        if (!Active)
        {
            throw new InvalidOperationException(message: "FOUNDATION_CLOSED");
        }
    }

    private readonly FoundationSession _owner;

    /// <summary>What each present player got at its entry. The host of a new run has no row.</summary>
    private readonly Dictionary<string, EntryKind> _entries = new(comparer: StringComparer.Ordinal);
    private Lock Gate => _owner.Gate;
    private Dictionary<string, (long generation, FoundationHeldIntent intent)> Intents => _owner.Intents;
    private Dictionary<string, (long generation, long sequence, FoodStatus status)> FoodRequests => _owner.FoodRequests;
    private Dictionary<(string id, long generation), (long sequence, CombatStatus status)> AttackRequests =>
            _owner.AttackRequests;
    private Dictionary<string, (long generation, long sequence, string kind, CampActionStatus status)> CampRequests =>
            _owner.CampRequests;
    private ref ImmutableDictionary<(string binding, long epoch), SuccessionAck> RespawnReceipts =>
            ref _owner.RespawnReceipts;
    private RunPublication Publication => _owner.Publication;
    private bool Active { get => _owner.Active; set => _owner.Active = value; }

    /// <summary>Drops everything that a binding asked for, so nothing of it can reach the run any more.</summary>
    private void Forget(string bindingId)
    {
        _entries.Remove(key: bindingId);
        Intents.Remove(key: bindingId);
        FoodRequests.Remove(key: bindingId);
        CampRequests.Remove(key: bindingId);
        RespawnReceipts = RespawnReceipts.RemoveRange(keys: RespawnReceipts.Keys.Where(
                predicate: key => StringComparer.Ordinal.Equals(x: key.binding, y: bindingId)));
    }

    private static bool Matches(FoundationMovementCommand command, FoundationParticipantState participant,
            string trustedPlayer, string trustedActor)
    {
        return StringComparer.Ordinal.Equals(x: command.SessionId, y: participant.Actor.SessionId)
                && StringComparer.Ordinal.Equals(x: command.BindingId, y: participant.BindingId)
                && StringComparer.Ordinal.Equals(x: command.PlayerId, y: trustedPlayer)
                && StringComparer.Ordinal.Equals(x: command.ActorId, y: trustedActor)
                && StringComparer.Ordinal.Equals(x: trustedPlayer, y: participant.Actor.PlayerId)
                && StringComparer.Ordinal.Equals(x: trustedActor, y: participant.Actor.ActorId);
    }
}
