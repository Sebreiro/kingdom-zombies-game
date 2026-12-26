using System;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Threading;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Reads and replaces run state of one <see cref="FoundationSession"/> under its lock: the run control,
/// public and private views and their access fence, action and respawn dispatch, succession and respawns, reach
/// and safety, added hostiles, survivor vitals, world replacement and the debug fixture placement.
/// </summary>
internal sealed class SessionAuthority
{
    internal SessionAuthority(FoundationSession owner)
    {
        _owner = owner;
    }

    internal (string survivorId, long generation, long deathGeneration)? ReadRunControl(
            (string session, string binding, string player) identity)
    {
        return UnderInventoryAuthority(action: current => RunProjections.Control(root: current,
                identity: identity));
    }

    /// <summary>
    /// Reads the public world of the current publication. A publication never changes, so it is built once for all
    /// that ask: a host sends it to its guests and draws it itself.
    /// </summary>
    internal (FoundationSnapshot roster, JsonElement world)? ReadRunPublic()
    {
        return UnderInventoryAuthority(action: root =>
        {
            if (root is null)
            {
                return null;
            }

            if (!ReferenceEquals(objA: _publicSource, objB: root))
            {
                _publicWorld = RunProjections.Public(root: root);
                _publicSource = root;
            }

            return _publicWorld;
        });
    }

    internal (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> views)? ReadRunViews(
                    (string session, string binding, string player) identity, long? ownGrid = null,
                    long? externalGrid = null, bool includeItems = true, ImmutableArray<long> ownWindows = default,
                    ImmutableArray<long> externalWindows = default, int nearbyPage = 1,
                    (long token, int page) externalPage = default, bool includeExternal = false,
                    bool includeCamp = false)
    {
        return UnderInventoryAuthority(action: current => RunProjections.Private(session: _owner, root: current,
                identity: identity, ownGrid: ownGrid, externalGrid: externalGrid, includeItems: includeItems,
                ownWindows: ownWindows, externalWindows: externalWindows, nearbyPage: nearbyPage,
                externalPage: externalPage, includeExternal: includeExternal, includeCamp: includeCamp));
    }

    internal (long revision, long epoch, long token, long inventoryVersion)? ReadRunViewFence(
            (string session, string binding, string player) identity, bool looseItemsOnly = false)
    {
        lock (Gate)
        {
            RunPublication root = Publication;
            if (RunProjections.Control(root: Active ? root : null, identity: identity) is not { } control)
            {
                return null;
            }

            if (!ReferenceEquals(objA: _announcedInventory, objB: root.Inventory))
            {
                _announcedInventoryVersion = checked(_announcedInventoryVersion + 1);
                _announcedInventory = root.Inventory;
            }

            ExternalAccessSelection? selection = control.generation == 0 ? null : _owner.ItemActions.SelectionFor(
                    controller: new ItemActionController(sessionId: identity.session, bindingId: identity.binding,
                            generation: control.generation));
            long token = selection is not null && (!looseItemsOnly
                    || selection.Target.Kind is WorldAccess.Pile or WorldAccess.Corpse) ? selection.Token : 0;
            return (root.Snapshot.Revision, control.generation, token, _announcedInventoryVersion);
        }
    }

    internal (string status, bool replayed, long revision) DispatchRunAction(
            (string session, string binding, string player) identity, (string survivor, long epoch, long sequence) key,
            string kind, JsonElement request)
    {
        lock (Gate)
        {
            RunPublication root = Publication;
            (string survivorId, long generation, long deathGeneration)? control = RunProjections.Control(
                    root: Open ? root : null, identity: identity);
            if (control is not { generation: > 0 } lease || lease.generation != key.epoch
                    || !StringComparer.Ordinal.Equals(x: lease.survivorId, y: key.survivor))
            {
                return ("AccessLost", false, root.Snapshot.Revision);
            }

            var controller = new ItemActionController(sessionId: identity.session, bindingId: identity.binding,
                    generation: lease.generation);
            (string status, bool replayed) = RunProjections.Dispatch(session: _owner, root: root,
                    controller: controller, sequence: key.sequence, kind: kind, request: request);
            return (status, replayed, Publication.Snapshot.Revision);
        }
    }

    internal ImmutableArray<(string status, bool replayed)> DispatchRunRespawns(string session,
            ImmutableArray<(string binding, string player, long epoch, long sequence)> requests)
    {
        lock (Gate)
        {
            RunPublication? root = Active ? Publication : null;
            ImmutableArray<SuccessionRequest> batch = [.. requests.Select(selector: row =>
            {
                (string, string, string) identity = (session, row.binding, row.player);
                bool ready = RunProjections.Control(root: root, identity: identity).HasValue;
                return new SuccessionRequest(sessionId: session, bindingId: ready ? row.binding : "",
                        deathGeneration: row.epoch, sequence: row.sequence);
            })];
            return [.. RequestRespawns(requests: batch).Select(selector: outcome =>
                    (outcome.Status.ToString(), outcome.Replayed))];
        }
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
            if (current.Campaign.Ended)
            {
                return [.. requests.Select(selector: request => new SuccessionOutcome(
                        status: SuccessionStatus.Defeated, view: RunSuccession.Read(current: current,
                                binding: request.BindingId)))];
            }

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
            var hostile = new RunSurvivor(id: id, positionSubunits: 0, facing: facing, health: health,
                    stamina: current.Definitions.MaximumStamina, role: "hostile")
            {
                Hostile = true,
                PositionSubunitsExact = position,
            };
            if (!Open || position < -RunWorld.TravelLimitSubunits || position > RunWorld.TravelLimitSubunits
                    || facing is not (-1 or 1)
                    || health <= 0 || health > ActorProfile.Of(definitions: current.Definitions, survivor: hostile)
                            .MaximumHealth
                    || current.Population.Survivors.Any(predicate: item => StringComparer.Ordinal.Equals(
                            x: item.Id, y: id)))
            {
                return false;
            }

            RunWorld world = current.World.WithHostiles(hostiles: current.World.Hostiles.Add(item:
                    new WorldHostile(id: id, contact: current.World.ActorContact(survivor: hostile))));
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
            if (!Open || survivor is null || survivor.Health <= 0)
            {
                return false;
            }

            var profile = ActorProfile.Of(definitions: current.Definitions, survivor: survivor);
            if (health <= 0 || health > profile.MaximumHealth || stamina < 0 || stamina > profile.MaximumStamina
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

    internal bool CanReach(string bindingId, WorldAccess kind, string targetId)
    {
        RunPublication current = Publication;
        FoundationParticipantState? participant = ReadyActor(current: current, bindingId: bindingId);
        return participant is not null && current.World.Reachable(
                actor: SessionRoster.ActorContact(current: current, participant: participant), kind: kind,
                id: targetId);
    }

    internal (bool insideCamp, bool safeDistance)? SafetyFor(string bindingId)
    {
        RunPublication current = Publication;
        FoundationParticipantState? participant = ReadyActor(current: current, bindingId: bindingId);
        return participant is null ? null : current.World.Safety(actor: SessionRoster.ActorContact(current: current,
                participant: participant));
    }

    internal bool TryReplaceRunWorld(RunWorld? candidate)
    {
        lock (Gate)
        {
            return Open && candidate is not null && _owner.Revisions.TryPublish(
                    participants: _owner.Snapshot.Participants, world: candidate);
        }
    }

    private readonly FoundationSession _owner;
    private RunInventory? _announcedInventory;
    private long _announcedInventoryVersion;
    private RunPublication? _publicSource;
    private (FoundationSnapshot roster, JsonElement world)? _publicWorld;
    private Lock Gate => _owner.Gate;
    private ref ImmutableDictionary<(string binding, long epoch), SuccessionAck> RespawnReceipts =>
            ref _owner.RespawnReceipts;
    private RunPublication Publication => _owner.Publication;
    private bool Active => _owner.Active;

    /// <summary>Is true while the session is active and the run has not ended.</summary>
    private bool Open => _owner.Active && !_owner.Publication.Campaign.Ended;

    private FoundationParticipantState? ReadyActor(RunPublication current, string bindingId)
    {
        return Active && SessionRoster.Find(snapshot: current.Snapshot,
                bindingId: bindingId) is { Ready: true } participant
                && current.Population.FindLivingControl(bindingId: bindingId) is not null
                ? participant : null;
    }
}
