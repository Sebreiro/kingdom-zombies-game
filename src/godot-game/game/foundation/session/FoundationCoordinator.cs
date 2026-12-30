using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Session;

/// <summary>Composes replaceable transport, detached protocol and pure host authority.</summary>
internal sealed class FoundationCoordinator
{
    internal FoundationCoordinator(string playerId, string label, IConnectionService? connection = null,
            Func<long>? nowMilliseconds = null, PeerVersion? own = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(argument: playerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(argument: label);
        PlayerId = playerId;
        _link = new FoundationPeerLink(label: label, connection: connection,
                nowMilliseconds: nowMilliseconds ?? (() => 0), own: own ?? PeerVersion.Unknown);
        _requests = new FoundationRunRequests(owner: this);
        _router = new FoundationRunRouter(owner: this);
        _access = new FoundationRunAccess(owner: this);
        _publisher = new FoundationRunPublisher(owner: this);
        _admission = new FoundationHostAdmission(owner: this);
        _replica = new FoundationGuestReplica(owner: this);
        _connectionLifetime = new FoundationConnectionLifetime(owner: this);
    }

    internal string PlayerId { get; }
    internal string BindingId { get; set; } = "local";
    internal FoundationSnapshot? Snapshot => _session is null ? Replica.Remote : Publisher.HostPublication();
    internal bool Ready => _active && Snapshot?.Participants.Any(predicate: p => p.Ready
            && StringComparer.Ordinal.Equals(x: p.BindingId, y: BindingId)
            && StringComparer.Ordinal.Equals(x: p.Actor.PlayerId, y: PlayerId)) == true;
    internal FoundationActorState? LocalActor => Ready ? Snapshot?.Participants.First(predicate: p =>
            StringComparer.Ordinal.Equals(x: p.BindingId, y: BindingId)).Actor : null;
    internal bool IsHost => _session is not null;
    internal (long elapsedMilliseconds, bool insideCamp, bool safeDistance, bool stashReachable)? LocalWorld
    { get; private set; }

    /// <summary>
    /// Gets whether this guest plays and its host does not answer, or cannot. Each update decides it once.
    /// </summary>
    internal bool WaitingForHost => Ready && !IsHost && Lifetime.HostSilent;
    /// <summary>Gets or sets why this session ended by itself.</summary>
    internal SessionRefusal End { get; set; } = SessionRefusal.None;

    /// <summary>
    /// Gets which survivor this player got at the entry into the run, and why. It is null before the entry and for the
    /// host of a new run.
    /// </summary>
    internal EntryKind? Entry => _session is { } session ? SessionEntry.Of(session: session, bindingId: BindingId)
            : Replica.Joined?.Entry;
    /// <summary>
    /// Gets the files whose rules count in this session: those of the own run, or for a guest those of its host. It is
    /// null while a guest does not have all of them.
    /// </summary>
    internal RunDocuments? Rules => _session?.Documents ?? Replica.Rules;

    /// <summary>
    /// Gets how far the join of this guest is. It is None in an own run and as soon as the guest plays.
    /// </summary>
    internal JoinStage Stage => IsHost ? JoinStage.None : Replica.Stage;
    internal long InstalledRevision { get; set; } = -1;
    internal long AcceptedIntents => Router.AcceptedIntents;
    internal FoundationMovementCommand? LastAcceptedIntent => Router.LastAcceptedIntent;
    internal long LastAcceptedRevision => Router.LastAcceptedRevision;
    internal long RejectedPackets => Link.RejectedPackets;
    internal int AdmissionHistoryCount => Admission.Admissions.Count;
    internal IReadOnlyList<string> Events => Link.Events;
    internal bool Closed => Lifetime.Closed;
    internal bool Finished => Lifetime.Used && !_active;
    internal string? FixtureName { get; private set; }
    internal (string survivorId, long generation, long deathGeneration)? LocalRunControl =>
            _session is not null ? Access.ReadBoundRunControl(sender: 0) : Replica.RunInbox.Control;
    internal (long sequence, string kind, string status, bool replayed)? RunActionFeedback =>
            Requests.RunActionFeedback;
    internal (long sequence, string kind, string status, bool replayed)? CampActionFeedback =>
            Requests.CampActionFeedback;
    internal (long epoch, long at, string kind, string text, string? hand)? ActionHudFeedback =>
            Requests.ActionHudFeedback;
    internal (long epoch, long at, string kind, string text)? VitalsHudFeedback => Requests.VitalsHudFeedback;
    internal FoundationPeerLink Link => _link;
    internal FoundationRunRequests Requests => _requests;
    internal FoundationRunRouter Router => _router;
    internal FoundationRunAccess Access => _access;
    internal FoundationRunPublisher Publisher => _publisher;
    internal FoundationHostAdmission Admission => _admission;
    internal FoundationGuestReplica Replica => _replica;
    internal FoundationConnectionLifetime Lifetime => _connectionLifetime;
    internal FoundationSession? Session { get => _session; set => _session = value; }
    internal bool Active { get => _active; set => _active = value; }
    internal bool PendingPublication { get => _pendingPublication; set => _pendingPublication = value; }

    internal void Start(bool host, int port = 24680, bool observeWorld = false,
            Func<string, int, byte[]?>? read = null, string? fixture = null)
    {
        RequireFresh();
        Lifetime.Used = true;
        Lifetime.StartedAt = Link.Now();
        string sessionId = Guid.NewGuid().ToString(format: "N");
        string actorId = Guid.NewGuid().ToString(format: "N");
        string secret = RandomNumberGenerator.GetHexString(stringLength: 32);
        FoundationSession session = CreateSession(sessionId: sessionId, actorId: actorId, secret: secret,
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

    /// <summary>
    /// Goes on with a saved run in a new session. Its rules, its values and its state are those of the save. The
    /// commands of this player go on behind the last number of the save, or the run would take them for old ones. A
    /// save that cannot be opened is refused with an <see cref="InvalidDataException"/> before the network opens.
    /// </summary>
    internal void Resume(bool host, int port, SavedRun saved)
    {
        RequireFresh();
        Lifetime.Used = true;
        Lifetime.StartedAt = Link.Now();
        FoundationSession session = RunResume.Open(saved: saved, sessionId: Guid.NewGuid().ToString(format: "N"),
                playerId: PlayerId, actorId: Guid.NewGuid().ToString(format: "N"), label: Link.Label);
        if (host)
        {
            (Link.Connection ?? throw new InvalidOperationException(message: "CONNECTION_UNAVAILABLE"))
                    .Host(port: port);
        }

        Requests.Sequence = RunResume.LastSequence(session: session);
        _session = session;
        _active = true;
        Link.RecordEvent(value: host ? "host-resume" : "solo-resume");
    }

    internal void Join(string address, int port, string expectedSessionId = "")
    {
        RequireFresh();
        Replica.ExpectedSession = expectedSessionId;
        Lifetime.Used = true;
        Lifetime.StartedAt = Link.Now();
        Lifetime.LastResponse = Lifetime.StartedAt;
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
            Lifetime.DrainEnd();
            return;
        }

        Receive();
        Lifetime.Expire();
        if (!_active)
        {
            return;
        }
        if (_session is null && !_helloSent && Link.Connection?.Connected == true)
        {
            Link.Send(peer: 1, envelope: new FoundationEnvelope(kind: "hello", playerId: PlayerId, label: Link.Label,
                    attemptId: Link.Attempt, sessionId: Replica.ExpectedSession));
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
            Replica.SendLiveness();
            _livenessElapsed %= 500;
        }
    }

    internal void Close()
    {
        Lifetime.BeginClose(drain: false);
    }

    /// <summary>
    /// Closes the session after its goodbye. A guest that is not in the run yet cancels its join by this.
    /// </summary>
    internal void RequestClose()
    {
        if (Stage is not JoinStage.None)
        {
            End = new SessionRefusal(reason: SessionReason.Cancelled);
        }

        Lifetime.BeginClose(drain: true);
    }

    /// <summary>
    /// Closes the victory card for every player. Only the host can: a guest has no session, so its call sends nothing.
    /// It is true only when this call closed the card.
    /// </summary>
    internal bool DismissVictory()
    {
        if (_session is null || !_session.DismissVictory(bindingId: BindingId))
        {
            return false;
        }

        _pendingPublication = true;
        return true;
    }

    internal static bool UseObservedWorld(long generation)
    {
        return generation == 1 && FoundationFixtureEntry.HasObservedWorldProof();
    }

#if DEBUG
    internal static bool ShouldFailEntry(long generation)
    {
        return generation == 1 && Environment.GetEnvironmentVariable(variable: "KZ_SOLO_FAIL_ENTRY_ONCE")
                is string fault && StringComparer.Ordinal.Equals(x: fault,
                        y: Environment.GetEnvironmentVariable(variable: "KZ_SOLO_NONCE"));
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
            return Replica.GuestRunReadback;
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

    /// <summary>The most messages of one update. With fewer everything that has arrived is read.</summary>
    private const int MostPackets = 64;
    private readonly FoundationPeerLink _link;
    private readonly FoundationRunRequests _requests;
    private readonly FoundationRunRouter _router;
    private readonly FoundationRunAccess _access;
    private readonly FoundationRunPublisher _publisher;
    private readonly FoundationHostAdmission _admission;
    private readonly FoundationGuestReplica _replica;
    private readonly FoundationConnectionLifetime _connectionLifetime;
    private FoundationSession? _session;
    private bool _active;
    private bool _helloSent;
    private long _publicationElapsed;
    private bool _pendingPublication;
    private long _livenessElapsed;
    private string? _worldTransition;

    private void Receive()
    {
        long lifetime = Lifetime.Epoch;
        IReadOnlyList<ConnectionPacket> packets = Link.Connection?.Poll(maximumPackets: MostPackets) ?? [];
        foreach (ConnectionPacket packet in packets)
        {
            if (!_active || lifetime != Lifetime.Epoch
                    || !StringComparer.Ordinal.Equals(x: packet.Generation, y: Link.Generation)
                    || packet.PeerGeneration.Length == 0 || !StringComparer.Ordinal.Equals(x: packet.PeerGeneration,
                            y: Link.Connection?.PeerGeneration(peer: packet.Sender)))
            {
                continue;
            }

            try
            {
                var head = ProtocolHead.Read(bytes: packet.Payload.Span);
                SessionReason part = head.Differs(own: Link.Own);
                if (part is not SessionReason.None)
                {
                    ReceiveOther(sender: packet.Sender, head: head, part: part);
                    continue;
                }

                FoundationEnvelope envelope = FoundationProtocol.Decode(bytes: packet.Payload);
                if (_session is not null)
                {
                    Admission.ReceiveHost(sender: packet.Sender, envelope: envelope);
                }
                else if (packet.Sender == 1 && Replica.IsKnownHostGeneration(generation: packet.PeerGeneration))
                {
                    Replica.ReceiveGuest(envelope: envelope);
                }
            }
            catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException
                    or InvalidOperationException or KeyNotFoundException or OverflowException or FormatException)
            {
                Link.RejectedPackets++;
                Link.RecordEvent(value: "packet-rejected:invalid");
            }
        }

        if (packets.Count < MostPackets)
        {
            Admission.SettleReturns();
        }

        Router.FinishRespawnPoll();
    }

    /// <summary>
    /// Takes a message of a player with another game. Nothing behind its head is read. A host answers a greeting under
    /// its own head, so that the other side names the same part, and a guest gives up its attempt to join.
    /// </summary>
    private void ReceiveOther(int sender, ProtocolHead head, SessionReason part)
    {
        if (IsHost && head.Kind is "hello")
        {
            Admission.Reject(sender: sender, reason: part);
        }
        else if (!IsHost && sender == 1 && Replica.Remote is null)
        {
            Lifetime.Fail(refusal: new SessionRefusal(reason: part, hostProtocol: head.Version.Protocol,
                    hostRelease: head.Version.Release));
        }
        else
        {
            Link.RejectedPackets++;
            Link.RecordEvent(value: "packet-rejected:other-version");
        }
    }

    /// <summary>
    /// Creates the session of this host. The secret stays in the core, and everything random in the run
    /// follows from it.
    /// </summary>
    private FoundationSession CreateSession(string sessionId, string actorId, string secret, bool observeWorld,
            Func<string, int, byte[]?>? read, string? fixture)
    {
        if (read is not null)
        {
            return FoundationSession.CreateFromResources(sessionId: sessionId, playerId: PlayerId, actorId: actorId,
                    secret: secret, read: read, observeWorld: observeWorld, fixture: fixture);
        }

#if DEBUG
        if (observeWorld)
        {
            return FoundationSession.CreateObserved(sessionId: sessionId, playerId: PlayerId, actorId: actorId,
                    secret: secret);
        }
#endif
        return new FoundationSession(sessionId: sessionId, playerId: PlayerId, actorId: actorId, secret: secret);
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
        if (Lifetime.Used)
        {
            throw new InvalidOperationException(message: "COORDINATOR_ALREADY_USED");
        }
    }
}
