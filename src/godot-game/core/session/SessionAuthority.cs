using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Reads and replaces run state of one <see cref="FoundationSession"/> under its lock: succession and
/// respawns, reach and safety, added hostiles, survivor vitals, world replacement and the debug fixture placement.
/// </summary>
internal sealed class SessionAuthority
{
    internal SessionAuthority(FoundationSession owner)
    {
        _owner = owner;
    }

#if DEBUG
    internal bool PlaceFixtureSuccessors(decimal position)
    {
        lock (Gate)
        {
            if (_owner.FixtureMode is not "far")
            {
                return false;
            }

            RunPublication current = Publication;
            RunPopulation population = current.Population;
            foreach (RunSurvivor row in population.Candidates())
            {
                population = population.Replace(previous: row, current: row with { PositionSubunitsExact = position });
            }

            return _owner.Revisions.TryPublish(participants: current.Snapshot.Participants, population: population);
        }
    }
#endif

    internal SuccessionView? ReadSuccession(string bindingId)
    {
        return UnderInventoryAuthority(action: current => current is null ? null : RunSuccession.Read(
                current: current, binding: bindingId));
    }

    internal ImmutableArray<SuccessionOutcome> RequestRespawns(ImmutableArray<SuccessionRequest> requests)
    {
        lock (Gate)
        {
            if (requests.IsDefaultOrEmpty)
            {
                return [];
            }

            if (!Active)
            {
                return [.. requests.Select(selector: _ => new SuccessionOutcome(
                        status: SuccessionStatus.AccessLost, view: null))];
            }

            RunPublication current = Publication;
            SuccessionBatch batch = RunSuccession.Prepare(current: current, requests: requests,
                    acknowledgments: RespawnReceipts);
            bool published = ReferenceEquals(objA: current.Succession, objB: batch.State)
                    || _owner.Revisions.TryPublish(participants: current.Snapshot.Participants,
                            succession: batch.State);
            return RunSuccession.Complete(current: Publication, requests: requests, batch: batch,
                    published: published, receipts: ref RespawnReceipts);
        }
    }

    internal bool TryAddHostile(string id, decimal position, int facing, decimal health)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            if (!Active || position < -RunWorld.TravelLimitSubunits || position > RunWorld.TravelLimitSubunits
                    || facing is not (-1 or 1)
                    || health <= 0 || health > current.Definitions.MaximumHealth
                    || current.Population.Survivors.Any(predicate: item => StringComparer.Ordinal.Equals(
                            x: item.Id, y: id)))
            {
                return false;
            }

            var hostile = new RunSurvivor(id: id, positionSubunits: 0, facing: facing, health: health,
                    stamina: current.Definitions.MaximumStamina, role: "hostile")
            {
                Hostile = true,
                PositionSubunitsExact = position,
            };
            RunWorld world = current.World.WithHostiles(hostiles: current.World.Hostiles.Add(item:
                    new RunWorld.Hostile(id: id, contact: current.World.ActorContact(survivor: hostile))));
            return _owner.Revisions.TryPublish(participants: current.Snapshot.Participants, world: world,
                    population: current.Population.Add(survivor: hostile));
        }
    }

    internal T UnderInventoryAuthority<T>(Func<RunPublication?, T> action)
    {
        lock (Gate)
        {
            return action(arg: Active ? Publication : null);
        }
    }

    internal bool TryUpdateVitals(string survivorId, decimal health, decimal stamina)
    {
        lock (Gate)
        {
            RunPublication current = Publication;
            RunSurvivor? survivor = current.Population.Survivors.FirstOrDefault(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.Id, y: survivorId));
            if (!Active || survivor is null || survivor.Health <= 0 || health <= 0
                    || health > current.Definitions.MaximumHealth || stamina < 0
                    || stamina > current.Definitions.MaximumStamina
                    || health == survivor.Health && stamina == survivor.Stamina)
            {
                return false;
            }

            RunPopulation updated = current.Population.Replace(previous: survivor, current: survivor with
            {
                Health = health,
                Stamina = stamina,
            });
            return _owner.Revisions.TryPublish(participants: current.Snapshot.Participants, population: updated);
        }
    }

    internal bool CanReach(string bindingId, RunWorld.Access kind, string targetId)
    {
        RunPublication current = Publication;
        FoundationParticipantState? participant = ReadyActor(current: current, bindingId: bindingId);
        return participant is not null && current.World.Reachable(
                actor: FoundationSession.ActorContact(current: current, participant: participant), kind: kind,
                id: targetId);
    }

    internal (bool insideCamp, bool safeDistance)? SafetyFor(string bindingId)
    {
        RunPublication current = Publication;
        FoundationParticipantState? participant = ReadyActor(current: current, bindingId: bindingId);
        return participant is null ? null : current.World.Safety(actor: FoundationSession.ActorContact(current: current,
                participant: participant));
    }

    internal bool TryReplaceRunWorld(RunWorld? candidate)
    {
        lock (Gate)
        {
            return Active && candidate is not null && _owner.Revisions.TryPublish(
                    participants: _owner.Snapshot.Participants, world: candidate);
        }
    }

    private readonly FoundationSession _owner;
    private Lock Gate => _owner.Gate;
    private ref ImmutableDictionary<(string binding, long epoch), SuccessionAck> RespawnReceipts =>
            ref _owner.RespawnReceipts;
    private RunPublication Publication => _owner.Publication;
    private bool Active => _owner.Active;

    private FoundationParticipantState? ReadyActor(RunPublication current, string bindingId)
    {
        return Active && FoundationSession.Find(snapshot: current.Snapshot,
                bindingId: bindingId) is { Ready: true } participant
                && current.Population.FindLivingControl(bindingId: bindingId) is not null
                ? participant : null;
    }
}
