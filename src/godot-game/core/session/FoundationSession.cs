using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Camp.Territory;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Session;

/// <summary>Owns identified participants and is the single writer of the run and its camp.</summary>
/// <remarks>Camp features extend this writer through the step tick, publish reconcile and fenced commands.</remarks>
public sealed class FoundationSession
{
    /// <summary>The number of authorized target identities shown in one nearby selector page.</summary>
    public const int NearbyPageSize = 32;

    /// <summary>Maximum loose item rows in one selected nearby inventory page.</summary>
    public const int ExternalItemsPageSize = 64;

    /// <summary>Creates a fresh configured run with one ready local participant and a legacy actor token.</summary>
    public FoundationSession(string sessionId, string playerId, string actorId)
            : this(sessionId: sessionId, playerId: playerId, actorId: actorId, world: RunWorld.Foundation)
    {
    }

    /// <summary>Gets the inherited view of the host actor from the common publication.</summary>
    public FoundationActorState Actor => Snapshot.Participants[0].Actor;
    /// <summary>Gets one complete immutable publication.</summary>
    public FoundationSnapshot Snapshot => _publication.Snapshot;
    /// <summary>Gets the exact resource paths and per-file size limit used by the guarded native reader.</summary>
    public static (ImmutableArray<string> paths, int maximumBytes) RequiredRunResources =>
            (RunDefinitions.DocumentPaths, RunDefinitions.MaximumDocumentBytes);

    /// <summary>Gets the local host actor's current safety and shared stash access at the committed run time.</summary>
    public (long elapsedMilliseconds, bool insideCamp, bool safeDistance, bool stashReachable) LocalWorld
    {
        get
        {
            RunPublication current = _publication;
            RunWorld.Point contact = ActorContact(current: current, participant: current.Snapshot.Participants[0]);
            (bool insideCamp, bool safeDistance) = current.World.Safety(actor: contact);
            bool stashReachable = current.World.Reachable(actor: contact, kind: RunWorld.Access.Stash,
                    id: RunWorld.StashId);
            return (current.ElapsedMilliseconds, insideCamp, safeDistance, stashReachable);
        }
    }

    /// <summary>Reads a ready binding's current survivor or most recent death epoch.</summary>
    public (string survivorId, long generation, long deathGeneration)? ReadRunControl(
            (string session, string binding, string player) identity)
    {
        return Authority.UnderInventoryAuthority(action: current => RunProjections.Control(root: current,
                identity: identity));
    }

    /// <summary>Captures the public gameplay data and matching roster from one authority revision.</summary>
    public (FoundationSnapshot roster, JsonElement world)? ReadRunPublic()
    {
        return Authority.UnderInventoryAuthority(action: RunProjections.Public);
    }

    /// <summary>
    /// Captures the bound recipient status and requested permitted inventory windows, plus the private camp scope
    /// when <paramref name="includeCamp"/> is set and the recipient holds living control.
    /// </summary>
    public (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> views)? ReadRunViews(
                    (string session, string binding, string player) identity, long? ownGrid = null,
                    long? externalGrid = null, bool includeItems = true, ImmutableArray<long> ownWindows = default,
                    ImmutableArray<long> externalWindows = default, int nearbyPage = 1,
                    (long token, int page) externalPage = default, bool includeExternal = false,
                    bool includeCamp = false)
    {
        return Authority.UnderInventoryAuthority(action: current => RunProjections.Private(session: this, root: current,
                identity: identity, ownGrid: ownGrid, externalGrid: externalGrid, includeItems: includeItems,
                ownWindows: ownWindows, externalWindows: externalWindows, nearbyPage: nearbyPage,
                externalPage: externalPage, includeExternal: includeExternal, includeCamp: includeCamp));
    }

    /// <summary>Reads the access fence and identifies immutable inventory changes for publication.</summary>
    public (long revision, long epoch, long token, long inventoryVersion)? ReadRunViewFence(
            (string session, string binding, string player) identity, bool looseItemsOnly = false)
    {
        lock (_gate)
        {
            RunPublication root = _publication;
            if (RunProjections.Control(root: _active ? root : null, identity: identity) is not { } control)
            {
                return null;
            }

            if (!ReferenceEquals(objA: _announcedInventory, objB: root.Inventory))
            {
                _announcedInventoryVersion = checked(_announcedInventoryVersion + 1);
                _announcedInventory = root.Inventory;
            }

            ExternalAccessSelection? selection = control.generation == 0 ? null : ItemActions.SelectionFor(
                    controller: new ItemActionController(sessionId: identity.session, bindingId: identity.binding,
                            generation: control.generation));
            long token = selection is not null && (!looseItemsOnly
                    || selection.Target.Kind is RunWorld.Access.Pile or RunWorld.Access.Corpse) ? selection.Token : 0;
            return (root.Snapshot.Revision, control.generation, token, _announcedInventoryVersion);
        }
    }

    /// <summary>Executes an authenticated living-control action at the current authority revision.</summary>
    public (string status, bool replayed, long revision) DispatchRunAction(
            (string session, string binding, string player) identity, (string survivor, long epoch, long sequence) key,
            string kind, JsonElement request)
    {
        lock (_gate)
        {
            RunPublication root = _publication;
            (string survivorId, long generation, long deathGeneration)? control = RunProjections.Control(
                    root: _active ? root : null, identity: identity);
            if (control is not { generation: > 0 } lease || lease.generation != key.epoch
                    || !StringComparer.Ordinal.Equals(x: lease.survivorId, y: key.survivor))
            {
                return ("AccessLost", false, root.Snapshot.Revision);
            }

            var controller = new ItemActionController(sessionId: identity.session, bindingId: identity.binding,
                    generation: lease.generation);
            (string status, bool replayed) = RunProjections.Dispatch(session: this, root: root, controller: controller,
                    sequence: key.sequence, kind: kind, request: request);
            return (status, replayed, _publication.Snapshot.Revision);
        }
    }

    /// <summary>Submits ready bindings' Respawn requests together at the current host timestamp.</summary>
    public ImmutableArray<(string status, bool replayed)> DispatchRunRespawns(string session,
            ImmutableArray<(string binding, string player, long epoch, long sequence)> requests)
    {
        lock (_gate)
        {
            RunPublication? root = _active ? _publication : null;
            ImmutableArray<SuccessionRequest> batch = [.. requests.Select(selector: row =>
            {
                (string, string, string) identity = (session, row.binding, row.player);
                bool ready = RunProjections.Control(root: root, identity: identity).HasValue;
                return new SuccessionRequest(sessionId: session, bindingId: ready ? row.binding : "",
                        deathGeneration: row.epoch, sequence: row.sequence);
            })];
            return [.. Authority.RequestRespawns(requests: batch).Select(selector: outcome =>
                    (outcome.Status.ToString(), outcome.Replayed))];
        }
    }

    /// <summary>Reserves a distinct participant without making its actor controllable.</summary>
    public bool AddParticipant(string bindingId, string playerId, string actorId, string label)
    {
        lock (_gate)
        {
            RunPublication current = _publication;
            if (!_active || current.Snapshot.Participants.Length >= current.Definitions.PlayerLimit)
            {
                return false;
            }

            int slot = Enumerable.Range(start: 1, count: current.Definitions.PlayerLimit)
                    .First(predicate: candidate => !current.Snapshot.Participants.Any(
                            predicate: participant => participant.Slot == candidate));
            string sessionId = current.Snapshot.SessionId;
            RunPopulation? population = current.Population.Reserve(sessionId: sessionId, playerId: playerId,
                    bindingId: bindingId, slot: slot);
            if (population is null)
            {
                return false;
            }

            RunSurvivor survivor = population.ForLease(lease: population.Leases[^1]);
            var actor = new FoundationActorState(sessionId: sessionId, playerId: playerId, actorId: actorId,
                    positionSubunits: survivor.PositionSubunits, facing: survivor.Facing, elapsedMilliseconds: 0);
            var participant = new FoundationParticipantState(bindingId: bindingId, label: label, slot: slot,
                    ready: false, actor: actor);
            return Revisions.TryPublish(participants: current.Snapshot.Participants.Add(item: participant),
                    population: population);
        }
    }

    /// <summary>Enables a reserved actor after its current binding installed a baseline.</summary>
    public bool MarkReady(string bindingId)
    {
        lock (_gate)
        {
            FoundationParticipantState? participant = Find(snapshot: Snapshot, bindingId: bindingId);
            if (!_active || participant is null || participant.Ready)
            {
                return false;
            }

            return Revisions.TryPublish(
                    participants: Snapshot.Participants.Select(selector: current => current == participant
                            ? new FoundationParticipantState(bindingId: current.BindingId, label: current.Label,
                                    slot: current.Slot, ready: true, actor: current.Actor) : current));
        }
    }

    /// <summary>Removes exactly one remote binding and its held intent, preserving remaining actors.</summary>
    public bool RemoveParticipant(string bindingId)
    {
        lock (_gate)
        {
            FoundationParticipantState? participant = Find(snapshot: Snapshot, bindingId: bindingId);
            if (!_active || participant is null || bindingId is "local")
            {
                return false;
            }

            if (!Revisions.TryPublish(participants: Snapshot.Participants.Where(predicate: p => p != participant),
                    population: Population.Release(bindingId: bindingId)))
            {
                return false;
            }

            _intents.Remove(key: bindingId);
            _foodRequests.Remove(key: bindingId);
            _campRequests.Remove(key: bindingId);
            _respawnReceipts = _respawnReceipts.RemoveRange(keys: _respawnReceipts.Keys.Where(
                    predicate: key => StringComparer.Ordinal.Equals(x: key.binding, y: bindingId)));
            return true;
        }
    }

    /// <summary>Stops a disconnected binding's held movement while retaining its last accepted sequence.</summary>
    public void StopHeldMovement(string bindingId)
    {
        lock (_gate)
        {
            if (_intents.TryGetValue(key: bindingId, value: out (long generation, FoundationHeldIntent intent) held)
                    && (held.intent.Direction != 0 || held.intent.Sprint))
            {
                _intents[bindingId] = (held.generation, new FoundationHeldIntent(sequence: held.intent.Sequence,
                        direction: 0));
            }
        }
    }

    /// <summary>Accepts a unique owned intent without advancing time or position.</summary>
    public bool TryAccept(FoundationMovementCommand command, string trustedBinding, string trustedPlayer,
            string trustedActor)
    {
        ArgumentNullException.ThrowIfNull(argument: command);
        lock (_gate)
        {
            FoundationParticipantState? participant = Find(snapshot: Snapshot, bindingId: trustedBinding);
            ControlLease? lease = Population.FindLivingControl(bindingId: trustedBinding);
            if (!_active || participant is null || !participant.Ready || lease is null || lease.Reassigned
                    || command.Direction is < -1 or > 1
                    || !Matches(command: command, participant: participant, trustedPlayer: trustedPlayer,
                            trustedActor: trustedActor)
                    || !FreshIntent(lease: lease, sequence: command.Sequence))
            {
                return false;
            }

            _intents[trustedBinding] = (lease.Generation, new FoundationHeldIntent(sequence: command.Sequence,
                    direction: command.Direction));
            return true;
        }
    }

    /// <summary>Moves all ready actors once over the host's interval (previous time, current time].</summary>
    /// <remarks>Eligibility can begin at its deadline. Recovery accrues only over elapsed time after it.</remarks>
    public void Step(long elapsedMilliseconds)
    {
        Revisions.Step(elapsedMilliseconds: elapsedMilliseconds);
    }

    /// <summary>Validates the complete legacy command and tick before replacing the held intent.</summary>
    public void Advance(FoundationMovementCommand command, long elapsedMilliseconds)
    {
        Revisions.Advance(command: command, elapsedMilliseconds: elapsedMilliseconds);
    }

    /// <summary>Closes acceptance before transport and native scene teardown.</summary>
    public void Close()
    {
        lock (_gate)
        {
            _active = false;
            _intents.Clear();
            _foodRequests.Clear();
            _attackRequests.Clear();
            _campRequests.Clear();
            _respawnReceipts = _respawnReceipts.Clear();
        }
    }

    /// <summary>Starts the ordinary run from bounded authored bytes supplied by the native composition.</summary>
    public static FoundationSession CreateFromResources(string sessionId, string playerId, string actorId,
            Func<string, int, byte[]?> read, bool observeWorld = false, string? fixture = null)
    {
        var definitions = RunDefinitions.Load(read: read);
        RunWorld world = RunWorld.Foundation;
#if DEBUG
        if (fixture is not null)
        {
            return RunCombatFixture.Create(mode: fixture, sessionId: sessionId, playerId: playerId,
                    actorId: actorId, definitions: definitions);
        }

        if (observeWorld)
        {
            world = RunWorld.Observed;
        }
#endif
        var configuredWorld = new RunWorld(origin: world.Origin, groundContactSubunits: world.GroundContactSubunits,
                mainBuilding: world.MainBuilding, ranges: definitions.Ranges, defenses: world.Defenses,
                blockers: world.Blockers, hostiles: world.Hostiles, anchors: world.Anchors);
        return new FoundationSession(sessionId: sessionId, playerId: playerId, actorId: actorId,
                world: configuredWorld, definitions: definitions, authoredCamp: true);
    }

#if DEBUG
    /// <summary>Creates the fixed world used by the owned native observation run.</summary>
    public static FoundationSession CreateObserved(string sessionId, string playerId, string actorId)
    {
        return new FoundationSession(sessionId: sessionId, playerId: playerId, actorId: actorId,
                world: RunWorld.Observed);
    }
#endif

    internal FoundationSession(string sessionId, string playerId, string actorId, RunWorld world,
            RunDefinitions? definitions = null, string? fixtureMode = null, bool authoredCamp = false,
            IEnumerable<string>? destroyedPortals = null)
    {
        ArgumentNullException.ThrowIfNull(argument: world);
        world.Validate();
        definitions ??= RunDefinitions.Default;
        if (definitions.Camp.Sites.LeftEdgeSubunits != -RunWorld.TravelLimitSubunits
                || definitions.Camp.Sites.RightEdgeSubunits != RunWorld.TravelLimitSubunits)
        {
            throw new InvalidDataException(message: "RUN_WORLD_EDGES");
        }

        FixtureMode = fixtureMode;
        var population = RunPopulation.Create(definitions: definitions, sessionId: sessionId, playerId: playerId);
        var inventory = RunInventory.Create(definitions: definitions, population: population);
        if (!RunInventoryRules.IsValid(inventory: inventory, definitions: definitions, population: population))
        {
            throw new InvalidDataException(message: "RUN_INVENTORY_INVALID");
        }

        var snapshot = new FoundationSnapshot(sessionId: sessionId, revision: 0, participants:
                [new FoundationParticipantState(bindingId: "local", label: "Player 1", slot: 1, ready: true,
                        actor: new FoundationActorState(sessionId: sessionId, playerId: playerId, actorId: actorId,
                                positionSubunits: RunPopulation.StartingPosition, facing: 1,
                                elapsedMilliseconds: 0))]);
        (world, RunDeathAndLoot.State loot) = RunDeathAndLoot.Reconcile(world: world, inventory: inventory,
                loot: RunDeathAndLoot.State.Empty, now: 0, delay: definitions.LootEmptyDelay);
        (world, RunCamp camp) = StartCamp(world: world, definitions: definitions,
                sessionKey: fixtureMode ?? sessionId, authoredCamp: authoredCamp, destroyedPortals: destroyedPortals);
        _publication = new RunPublication(snapshot: snapshot, world: world, elapsedMilliseconds: 0,
                definitions: definitions, population: population, inventory: inventory, combat: RunCombat.State.Empty,
                loot: loot, succession: RunSuccession.Start(sessionId: fixtureMode ?? sessionId), camp: camp);
        ItemActions = new RunItemActions(session: this);
        Persistence = new SessionPersistence(owner: this);
        Commands = new SessionCommands(owner: this);
        Authority = new SessionAuthority(owner: this);
        Revisions = new SessionRevisions(owner: this);
    }

    internal RunPopulation Population => _publication.Population;
    internal RunInventory Inventory => _publication.Inventory;
    internal RunDefinitions Definitions => _publication.Definitions;
    internal RunItemActions ItemActions { get; }
    internal string? FixtureMode { get; }
    internal Lock Gate => _gate;
    internal Dictionary<string, (long generation, FoundationHeldIntent intent)> Intents
    {
        get => _intents;
        set => _intents = value;
    }
    internal Dictionary<string, (long generation, long sequence, FoodStatus status)> FoodRequests
    {
        get => _foodRequests;
        set => _foodRequests = value;
    }
    internal Dictionary<(string id, long generation), (long sequence, RunCombat.Status status)> AttackRequests
    {
        get => _attackRequests;
        set => _attackRequests = value;
    }
    internal Dictionary<string, (long generation, long sequence, string kind, CampActionStatus status)> CampRequests
    {
        get => _campRequests;
        set => _campRequests = value;
    }
    internal ref ImmutableDictionary<(string binding, long epoch), SuccessionAck> RespawnReceipts =>
            ref _respawnReceipts;
    internal RunPublication Publication { get => _publication; set => _publication = value; }
    internal bool Active => _active;
    internal SessionPersistence Persistence { get; }
    internal SessionCommands Commands { get; }
    internal SessionAuthority Authority { get; }
    internal SessionRevisions Revisions { get; }

    internal static RunWorld.Point ActorContact(RunPublication current, FoundationParticipantState participant)
    {
        return current.Population.FindLease(bindingId: participant.BindingId) is { } lease
                ? current.World.ActorContact(survivor: current.Population.ForLease(lease: lease))
                : current.World.ActorContact(actor: participant.Actor);
    }

    internal bool FreshIntent(ControlLease lease, long sequence)
    {
        return sequence > 0 && (!_intents.TryGetValue(key: lease.BindingId,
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
        if (!_active)
        {
            throw new InvalidOperationException(message: "FOUNDATION_CLOSED");
        }
    }

    private readonly Lock _gate = new();
    private Dictionary<string, (long generation, FoundationHeldIntent intent)> _intents =
            new(comparer: StringComparer.Ordinal);
    private Dictionary<string, (long generation, long sequence, FoodStatus status)> _foodRequests =
            new(comparer: StringComparer.Ordinal);
    private Dictionary<(string id, long generation), (long sequence, RunCombat.Status status)>
            _attackRequests = [];
    private Dictionary<string, (long generation, long sequence, string kind, CampActionStatus status)> _campRequests =
            new(comparer: StringComparer.Ordinal);
    private ImmutableDictionary<(string binding, long epoch), SuccessionAck> _respawnReceipts = [];
    private volatile RunPublication _publication;
    private volatile bool _active = true;
    private RunInventory? _announcedInventory;
    private long _announcedInventoryVersion;

    private static (RunWorld world, RunCamp camp) StartCamp(RunWorld world, RunDefinitions definitions,
            string sessionKey, bool authoredCamp, IEnumerable<string>? destroyedPortals)
    {
        string[] destroyed = destroyedPortals is null ? [] : [.. destroyedPortals];
        if (destroyed.Length > 0 && !authoredCamp)
        {
            throw new ArgumentException(message: "RUN_CAMP_DESTROYED_WITHOUT_AUTHORED",
                    paramName: nameof(destroyedPortals));
        }

        var camp = RunCamp.Initial(definitions: definitions, sessionKey: sessionKey);
        if (authoredCamp)
        {
            SiteMap map = definitions.Camp.Sites;
            camp = camp.WithTerritory(territory: RunCampTerritory.Authored(map: map, destroyedPortals: destroyed))
                    .WithSites(sites: RunCampSites.Authored(map: map));
            (CampSitesState sites, world) = RunCampSites.SeedMain(state: camp.Sites, world: world,
                    definitions: definitions);
            camp = camp.WithSites(sites: sites);
        }

        RunWorld derived = RunCampTerritory.WithBarriers(world: world, state: camp.Territory,
                map: definitions.Camp.Sites);
        derived.Validate();
        return (derived, camp);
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
