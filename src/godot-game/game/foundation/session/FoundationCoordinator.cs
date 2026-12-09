using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Session;

/// <summary>Composes replaceable transport, detached protocol and pure host authority.</summary>
internal sealed partial class FoundationCoordinator
{
    internal FoundationCoordinator(string playerId, string label, IConnectionService? connection = null,
            Func<long>? nowMilliseconds = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(argument: playerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(argument: label);
        PlayerId = playerId;
        _link = new FoundationPeerLink(label: label, connection: connection,
                nowMilliseconds: nowMilliseconds ?? (() => 0));
        _requests = new FoundationRunRequests(owner: this);
        _router = new FoundationRunRouter(owner: this);
        _access = new FoundationRunAccess(owner: this);
        _publisher = new FoundationRunPublisher(owner: this);
        _admission = new FoundationHostAdmission(owner: this);
    }

    internal string PlayerId { get; }
    internal string BindingId { get; private set; } = "local";
    internal FoundationSnapshot? Snapshot => _session is null ? _remote : Publisher.HostPublication();
    internal bool Ready => _active && Snapshot?.Participants.Any(predicate: p => p.Ready
            && StringComparer.Ordinal.Equals(x: p.BindingId, y: BindingId)
            && StringComparer.Ordinal.Equals(x: p.Actor.PlayerId, y: PlayerId)) == true;
    internal FoundationActorState? LocalActor => Ready ? Snapshot?.Participants.First(predicate: p =>
            StringComparer.Ordinal.Equals(x: p.BindingId, y: BindingId)).Actor : null;
    internal bool IsHost => _session is not null;
    internal (long elapsedMilliseconds, bool insideCamp, bool safeDistance, bool stashReachable)? LocalWorld
    { get; private set; }
    internal bool WaitingForHost => Ready && !IsHost && Link.Connection?.Connected != true;
    internal string Error { get; private set; } = "";
    internal long InstalledRevision { get; private set; } = -1;
    internal long AcceptedIntents => Router.AcceptedIntents;
    internal FoundationMovementCommand? LastAcceptedIntent => Router.LastAcceptedIntent;
    internal long LastAcceptedRevision => Router.LastAcceptedRevision;
    internal long RejectedPackets => Link.RejectedPackets;
    internal int AdmissionHistoryCount => Admission.Admissions.Count;
    internal IReadOnlyList<string> Events => Link.Events;
    internal bool Closed => _closed;
    internal bool Finished => _used && !_active;
    internal string? FixtureName { get; private set; }
    internal (string survivorId, long generation, long deathGeneration)? LocalRunControl =>
            _session is not null ? Access.ReadBoundRunControl(sender: 0) : _runInbox.Control;
    internal (long sequence, string kind, string status, bool replayed)? RunActionFeedback =>
            Requests.RunActionFeedback;
    internal (long sequence, string kind, string status, bool replayed)? CampActionFeedback =>
            Requests.CampActionFeedback;
    internal (long epoch, long at, string kind, string text)? ActionHudFeedback => Requests.ActionHudFeedback;
    internal (long epoch, long at, string kind, string text)? VitalsHudFeedback => Requests.VitalsHudFeedback;
    internal FoundationPeerLink Link => _link;
    internal FoundationRunRequests Requests => _requests;
    internal FoundationRunRouter Router => _router;
    internal FoundationRunAccess Access => _access;
    internal FoundationRunPublisher Publisher => _publisher;
    internal FoundationHostAdmission Admission => _admission;
    internal FoundationSession? Session => _session;
    internal bool Active => _active;
    internal bool PendingPublication { get => _pendingPublication; set => _pendingPublication = value; }

    internal void Start(bool host, int port = 24680, bool observeWorld = false,
            Func<string, int, byte[]?>? read = null, string? fixture = null)
    {
        RequireFresh();
        _used = true;
        _startedAt = Link.Now();
        string sessionId = Guid.NewGuid().ToString(format: "N");
        string actorId = Guid.NewGuid().ToString(format: "N");
        FoundationSession session = CreateSession(sessionId: sessionId, actorId: actorId,
                observeWorld: observeWorld && !host, read: read, fixture: fixture);
        if (host)
        {
            (Link.Connection ?? throw new InvalidOperationException(message: "CONNECTION_UNAVAILABLE"))
                    .Host(port: port);
        }

        _session = session;
        FixtureName = fixture;
        _active = true;
        Link.RecordEvent(value: host ? "host-start" : "solo-start");
    }

    internal void Join(string address, int port, string expectedSessionId = "")
    {
        RequireFresh();
        _expectedSession = expectedSessionId;
        _used = true;
        _startedAt = Link.Now();
        _lastResponse = _startedAt;
        (Link.Connection ?? throw new InvalidOperationException(message: "CONNECTION_UNAVAILABLE"))
                .Join(address: address, port: port);
        BindingId = "";
        _active = true;
        Link.RecordEvent(value: "join-start");
    }

    internal void Update(long elapsedMilliseconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value: elapsedMilliseconds);
        if (!_active)
        {
            DrainEnd();
            return;
        }

        Receive();
        Expire();
        if (!_active)
        {
            return;
        }
        if (_session is null && !_helloSent && Link.Connection?.Connected == true)
        {
            Link.Send(peer: 1, envelope: new FoundationEnvelope(kind: "hello", playerId: PlayerId, label: Link.Label,
                    attemptId: Link.Attempt, sessionId: _expectedSession));
            _helloSent = true;
        }

        if (_session is not null)
        {
            _session.Step(elapsedMilliseconds: elapsedMilliseconds);
            ReadLocalWorld(session: _session);
            Publisher.RefreshRunViews();
        }
        _publicationElapsed = checked(_publicationElapsed + elapsedMilliseconds);
        _livenessElapsed = checked(_livenessElapsed + elapsedMilliseconds);
        if (_session is not null && (_pendingPublication || _publicationElapsed >= 16))
        {
            Publisher.BroadcastState();
            _publicationElapsed %= 16;
            _pendingPublication = false;
        }

        if (Link.Connection?.Connected == true && _livenessElapsed >= 500)
        {
            SendLiveness();
            _livenessElapsed %= 500;
        }
    }

    internal void Close()
    {
        BeginClose(drain: false);
    }

    internal static bool UseObservedWorld(long generation)
    {
        return generation == 1 && FoundationFixtureEntry.HasObservedWorldProof();
    }

#if DEBUG
    internal static bool ShouldFailEntry(long generation)
    {
        return generation == 1 && Environment.GetEnvironmentVariable(variable: "PHASE2_FAIL_ENTRY_ONCE")
                is string fault && StringComparer.Ordinal.Equals(x: fault,
                        y: Environment.GetEnvironmentVariable(variable: "PHASE2_NONCE"));
    }
#endif

    /// <summary>
    /// Appends the reach and rest lines to the movement instructions. A caller-supplied <paramref name="reach"/> line
    /// (the TXT-01 main-building hint, UA-6) replaces the stash sentence on host and solo and is the guest's state
    /// line; without it every delivered output is unchanged.
    /// </summary>
    internal string WorldHint(string instructions, string? reach = null)
    {
        if (LocalWorld is not { } state)
        {
            return reach is null ? instructions : instructions + "\n" + reach;
        }

        string stash = reach ?? (state.stashReachable ? "Shared stash in reach." : "Shared stash out of reach.");
        if (!state.safeDistance)
        {
            return instructions + "\n" + stash + " Rest is unsafe with an enemy nearby.";
        }

        string rest = state.insideCamp ? "Safe to rest." : "Rest is unsafe outside camp.";
        return instructions + "\n" + stash + " " + rest;
    }

    internal void ObserveWorldHint(string hint, bool visible)
    {
        if (_worldTransition is not null)
        {
            string visibility = visible ? "visible" : "hidden";
            Link.RecordEvent(value: _worldTransition + "|" + visibility + "|" + hint);
            _worldTransition = null;
        }
    }

    internal FoundationRunReadback? ReadRunRender()
    {
        if (_session is null)
        {
            return _guestRunReadback;
        }

        FoundationSnapshot? roster = Snapshot;
        if (roster is null || !Ready)
        {
            return null;
        }

        if (Access.ReadRunPublic() is not { } world || Requests.ReadLocalRunViews() is not { } local
                || world.roster.Revision != local.revision)
        {
            return null;
        }

        return new FoundationRunReadback(roster: roster, world: world.world,
                views: local.views.ToImmutableDictionary(keySelector: view => view.scope,
                        elementSelector: view => new FoundationRunView(revision: local.revision, epoch:
                                view.generation, token: view.token, header: view.header, rows: view.rows),
                        keyComparer: StringComparer.Ordinal), feedback: Requests.RunReceipt);
    }

    private readonly FoundationPeerLink _link;
    private readonly FoundationRunRequests _requests;
    private readonly FoundationRunRouter _router;
    private readonly FoundationRunAccess _access;
    private readonly FoundationRunPublisher _publisher;
    private readonly FoundationHostAdmission _admission;
    private FoundationSession? _session;
    private FoundationSnapshot? _remote;
    private bool _active;
    private bool _helloSent;
    private string _expectedSession = "";
    private long _publicationElapsed;
    private bool _pendingPublication;
    private long _livenessElapsed;
    private long _heartbeatSequence;
    private string? _worldTransition;
    private readonly FoundationViewInbox _runInbox = new();
    private JsonElement? _remoteWorld;
    private volatile FoundationRunReadback? _guestRunReadback;

    private void Receive()
    {
        long lifetime = _lifetime;
        foreach (ConnectionPacket packet in Link.Connection?.Poll(maximumPackets: 64) ?? [])
        {
            if (!_active || lifetime != _lifetime
                    || !StringComparer.Ordinal.Equals(x: packet.Generation, y: Link.Generation)
                    || packet.PeerGeneration.Length == 0 || !StringComparer.Ordinal.Equals(x: packet.PeerGeneration,
                            y: Link.Connection?.PeerGeneration(peer: packet.Sender)))
            {
                continue;
            }

            try
            {
                FoundationEnvelope envelope = FoundationProtocol.Decode(bytes: packet.Payload);
                if (_session is not null)
                {
                    Admission.ReceiveHost(sender: packet.Sender, envelope: envelope);
                }
                else if (packet.Sender == 1 && IsKnownHostGeneration(generation: packet.PeerGeneration))
                {
                    ReceiveGuest(envelope: envelope);
                }
            }
            catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException
                    or InvalidOperationException or KeyNotFoundException or OverflowException or FormatException)
            {
                Link.RejectedPackets++;
                string reason = error.Message is "WIRE_INCOMPATIBLE" ? "incompatible" : "invalid";
                Link.RecordEvent(value: "packet-rejected:" + reason);
                if (IsHost && error is InvalidDataException && error.Message is "WIRE_INCOMPATIBLE")
                {
                    Admission.Reject(sender: packet.Sender, reason: "Incompatible protocol or content.");
                }
                else if (!IsHost && _remote is null && error is InvalidDataException
                        && error.Message is "WIRE_INCOMPATIBLE")
                {
                    Fail(reason: "Incompatible protocol or content. Choose another session.");
                }
            }
        }

        Router.FinishRespawnPoll();
    }

    private void SendLiveness()
    {
        if (!IsHost && _remote is not null)
        {
            FoundationParticipantState local = _remote.Participants.First(predicate: p =>
                    StringComparer.Ordinal.Equals(x: p.BindingId, y: BindingId));
            Link.Send(peer: 1, envelope: new FoundationEnvelope(kind: "ping", sessionId: _remote.SessionId,
                    bindingId: BindingId, playerId: PlayerId, actorId: local.Actor.ActorId, attemptId: Link.Attempt,
                    sequence: checked(++_heartbeatSequence)));
        }
    }

    private FoundationSession CreateSession(string sessionId, string actorId, bool observeWorld,
            Func<string, int, byte[]?>? read, string? fixture)
    {
        if (read is not null)
        {
            return FoundationSession.CreateFromResources(sessionId: sessionId, playerId: PlayerId, actorId: actorId,
                    read: read, observeWorld: observeWorld, fixture: fixture);
        }

#if DEBUG
        if (observeWorld)
        {
            return FoundationSession.CreateObserved(sessionId: sessionId, playerId: PlayerId, actorId: actorId);
        }
#endif
        return new FoundationSession(sessionId: sessionId, playerId: PlayerId, actorId: actorId);
    }

    private void ReadLocalWorld(FoundationSession session)
    {
        (long elapsedMilliseconds, bool insideCamp, bool safeDistance, bool stashReachable) current =
                session.LocalWorld;
        (long elapsedMilliseconds, bool insideCamp, bool safeDistance, bool stashReachable)? previous = LocalWorld;
        LocalWorld = current;
        if (previous?.insideCamp == current.insideCamp && previous?.safeDistance == current.safeDistance
                && previous?.stashReachable == current.stashReachable)
        {
            return;
        }

        string camp = current.insideCamp ? "inside" : "outside";
        string danger = current.safeDistance ? "danger-clear" : "danger-near";
        string stash = current.stashReachable ? "stash-reachable" : "stash-blocked";
        string status = camp + ":" + danger + ":" + stash;
        long revision = session.Snapshot.Revision;
        long position = session.Actor.PositionSubunits;
        _worldTransition = FormattableString.Invariant(formattable:
                $"run-world:{status}:{current.elapsedMilliseconds}:{revision}:{position}");
    }

    private void RequireFresh()
    {
        if (_used)
        {
            throw new InvalidOperationException(message: "COORDINATOR_ALREADY_USED");
        }
    }
}
