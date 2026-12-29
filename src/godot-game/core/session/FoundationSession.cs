using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text.Json;
using System.Threading;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Campaign.Outcome;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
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

    /// <summary>
    /// Creates a fresh configured run with one ready local participant and a legacy actor token. The secret is the one
    /// of <see cref="CreateFromResources"/>.
    /// </summary>
    public FoundationSession(string sessionId, string playerId, string actorId, string secret)
            : this(sessionId: sessionId, playerId: playerId, actorId: actorId, secret: secret,
                    world: RunWorld.Foundation)
    {
    }

    /// <summary>Gets the inherited view of the host actor from the common publication.</summary>
    public FoundationActorState Actor => Snapshot.Participants[0].Actor;
    /// <summary>Gets one complete immutable publication.</summary>
    public FoundationSnapshot Snapshot => _publication.Snapshot;
    /// <summary>Gets whether the run is lost.</summary>
    public bool Ended => _publication.Campaign.Ended;
    /// <summary>Gets the configuration files of the run. Everything that shows or saves the run reads these.</summary>
    public RunDocuments Documents { get; }

    /// <summary>
    /// Gets whether a new participant gets a place now: the run is not lost and a player number is free. When no
    /// survivor is free, the participant watches and gets the next one.
    /// </summary>
    public bool HasPlace => !Ended && Roster.HasPlace;

    /// <summary>Gets whether all player numbers of the run are taken.</summary>
    public bool IsFull => Roster.IsFull;

    /// <summary>Gets the exact resource paths and per-file size limit used by the guarded native reader.</summary>
    public static (ImmutableArray<string> paths, int maximumBytes) RequiredRunResources =>
            (RunDefinitions.DocumentPaths, RunDefinitions.MaximumDocumentBytes);

    /// <summary>Gets the local host actor's current safety and shared stash access at the committed run time.</summary>
    public (long elapsedMilliseconds, bool insideCamp, bool safeDistance, bool stashReachable) LocalWorld
    {
        get
        {
            RunPublication current = _publication;
            WorldPoint contact = SessionRoster.ActorContact(current: current,
                    participant: current.Snapshot.Participants[0]);
            (bool insideCamp, bool safeDistance) = current.World.Safety(actor: contact);
            bool stashReachable = current.World.Reachable(actor: contact, kind: WorldAccess.Stash,
                    id: RunWorld.StashId);
            return (current.ElapsedMilliseconds, insideCamp, safeDistance, stashReachable);
        }
    }

    /// <summary>Reads a ready binding's current survivor or most recent death epoch.</summary>
    public (string survivorId, long generation, long deathGeneration)? ReadRunControl(
            (string session, string binding, string player) identity)
    {
        return Authority.ReadRunControl(identity: identity);
    }

    /// <summary>Captures the public gameplay data and matching roster from one authority revision.</summary>
    public (FoundationSnapshot roster, JsonElement world)? ReadRunPublic()
    {
        return Authority.ReadRunPublic();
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
        return Authority.ReadRunViews(identity: identity, ownGrid: ownGrid, externalGrid: externalGrid,
                includeItems: includeItems, ownWindows: ownWindows, externalWindows: externalWindows,
                nearbyPage: nearbyPage, externalPage: externalPage, includeExternal: includeExternal,
                includeCamp: includeCamp);
    }

    /// <summary>Reads the access fence and identifies immutable inventory changes for publication.</summary>
    public (long revision, long epoch, long token, long inventoryVersion)? ReadRunViewFence(
            (string session, string binding, string player) identity, bool looseItemsOnly = false)
    {
        return Authority.ReadRunViewFence(identity: identity, looseItemsOnly: looseItemsOnly);
    }

    /// <summary>Executes an authenticated living-control action at the current authority revision.</summary>
    public (string status, bool replayed, long revision) DispatchRunAction(
            (string session, string binding, string player) identity, (string survivor, long epoch, long sequence) key,
            string kind, JsonElement request)
    {
        return Authority.DispatchRunAction(identity: identity, key: key, kind: kind, request: request);
    }

    /// <summary>Submits ready bindings' Respawn requests together at the current host timestamp.</summary>
    public ImmutableArray<(string status, bool replayed)> DispatchRunRespawns(string session,
            ImmutableArray<(string binding, string player, long epoch, long sequence)> requests)
    {
        return Authority.DispatchRunRespawns(session: session, requests: requests);
    }

    /// <summary>
    /// Reserves a distinct participant without making its actor controllable. Nobody can join a run that has ended. A
    /// participant without a free survivor waits for the next one.
    /// </summary>
    public bool AddParticipant(string bindingId, string playerId, string actorId, string label)
    {
        lock (_gate)
        {
            return !Ended && Roster.AddParticipant(bindingId: bindingId, playerId: playerId,
                    actorId: actorId, label: label);
        }
    }

    /// <summary>Enables a reserved actor after its current binding installed a baseline.</summary>
    public bool MarkReady(string bindingId)
    {
        return Roster.MarkReady(bindingId: bindingId);
    }

    /// <summary>Removes exactly one remote binding and its held intent, preserving remaining actors.</summary>
    public bool RemoveParticipant(string bindingId)
    {
        return Roster.RemoveParticipant(bindingId: bindingId);
    }

    /// <summary>Stops a disconnected binding's held movement while retaining its last accepted sequence.</summary>
    public void StopHeldMovement(string bindingId)
    {
        Roster.StopHeldMovement(bindingId: bindingId);
    }

    /// <summary>Accepts a unique owned intent without advancing time or position.</summary>
    public bool TryAccept(FoundationMovementCommand command, string trustedBinding, string trustedPlayer,
            string trustedActor)
    {
        return Roster.TryAccept(command: command, trustedBinding: trustedBinding, trustedPlayer: trustedPlayer,
                trustedActor: trustedActor);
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

    /// <summary>
    /// Closes the shared victory card when the host's binding asks. It is true only when this call closed the card.
    /// </summary>
    public bool DismissVictory(string bindingId)
    {
        return VictoryDismissal.Submit(session: this, bindingId: bindingId);
    }

    /// <summary>Closes acceptance before transport and native scene teardown.</summary>
    public void Close()
    {
        Roster.Close();
    }

    /// <summary>
    /// Starts the ordinary run from bounded authored bytes supplied by the native composition. Everything random in
    /// the run follows from the secret, so the caller draws a new one for each run and gives it to nobody. The session
    /// ID is public and no secret.
    /// </summary>
    public static FoundationSession CreateFromResources(string sessionId, string playerId, string actorId,
            string secret, Func<string, int, byte[]?> read, bool observeWorld = false, string? fixture = null)
    {
        return SessionOpening.CreateFromResources(sessionId: sessionId, playerId: playerId, actorId: actorId,
                secret: secret, read: read, observeWorld: observeWorld, fixture: fixture);
    }

#if DEBUG
    /// <summary>Creates the fixed world used by the owned native observation run.</summary>
    public static FoundationSession CreateObserved(string sessionId, string playerId, string actorId, string secret)
    {
        return SessionOpening.CreateObserved(sessionId: sessionId, playerId: playerId, actorId: actorId,
                secret: secret);
    }

    /// <summary>
    /// Reads the hidden campaign facts of the run for a test driver of the process that owns this session, or null when
    /// the session is closed. No player and no guest may see them, so they never go into a view or a message.
    /// </summary>
    public JsonElement? ReadCampaignAudit()
    {
        return Authority.UnderInventoryAuthority(action: root => root is null ? (JsonElement?)null
                : Projections.CampaignAudit.Read(root: root));
    }
#endif

    internal FoundationSession(string sessionId, string playerId, string actorId, string secret, RunWorld world,
            RunDefinitions? definitions = null, string? fixtureMode = null, bool authoredCamp = false,
            IEnumerable<string>? destroyedPortals = null, RunDocuments? documents = null)
    {
        FixtureMode = fixtureMode;
        Documents = documents ?? RunDocuments.Embedded;
        _publication = SessionOpening.FirstPublication(sessionId: sessionId, playerId: playerId, actorId: actorId,
                secret: secret, world: world, definitions: definitions, authoredCamp: authoredCamp,
                destroyedPortals: destroyedPortals);
        ItemActions = new RunItemActions(session: this);
        Persistence = new SessionPersistence(owner: this);
        Commands = new SessionCommands(owner: this);
        Postures = new SessionPostures(owner: this);
        Authority = new SessionAuthority(owner: this);
        Revisions = new SessionRevisions(owner: this);
        Roster = new SessionRoster(owner: this);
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
    internal Dictionary<(string id, long generation), (long sequence, CombatStatus status)> AttackRequests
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
    internal bool Active { get => _active; set => _active = value; }
    internal SessionPersistence Persistence { get; }
    internal SessionCommands Commands { get; }
    internal SessionPostures Postures { get; }
    internal SessionAuthority Authority { get; }
    internal SessionRevisions Revisions { get; }
    internal SessionRoster Roster { get; }

    private readonly Lock _gate = new();
    private Dictionary<string, (long generation, FoundationHeldIntent intent)> _intents =
            new(comparer: StringComparer.Ordinal);
    private Dictionary<string, (long generation, long sequence, FoodStatus status)> _foodRequests =
            new(comparer: StringComparer.Ordinal);
    private Dictionary<(string id, long generation), (long sequence, CombatStatus status)>
            _attackRequests = [];
    private Dictionary<string, (long generation, long sequence, string kind, CampActionStatus status)> _campRequests =
            new(comparer: StringComparer.Ordinal);
    private ImmutableDictionary<(string binding, long epoch), SuccessionAck> _respawnReceipts = [];
    private volatile RunPublication _publication;
    private volatile bool _active = true;
}
