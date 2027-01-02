using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Session;

/// <summary>The guest's copy of the host session: baseline, state, world parts, run views and liveness.</summary>
internal sealed class FoundationGuestReplica
{
    internal FoundationGuestReplica(FoundationCoordinator owner)
    {
        _owner = owner;
    }

    internal FoundationSnapshot? Remote { get => _remote; set => _remote = value; }
    internal string ExpectedSession { get => _expectedSession; set => _expectedSession = value; }
    internal FoundationViewInbox RunInbox => _runInbox;
    internal JsonElement? RemoteWorld { get => _remoteWorld; set => _remoteWorld = value; }
    internal FoundationRunReadback? GuestRunReadback { get => _guestRunReadback; set => _guestRunReadback = value; }

    /// <summary>Gets how many payloads carried the last installed public world.</summary>
    internal int InstalledParts { get; private set; }

    /// <summary>Gets the time of the link's clock at which the last public world was installed.</summary>
    internal long InstalledAt { get; private set; }

    /// <summary>Gets what the host said about the join, or null before the baseline.</summary>
    internal JoinedState? Joined { get; private set; }

    /// <summary>Gets the rule files of the host with the own session file, or null before all of them passed.</summary>
    internal RunDocuments? Rules { get; private set; }

    /// <summary>
    /// Gets how far the join is. A guest that was in the run once never joins again in the same session, also when its
    /// connection is lost.
    /// </summary>
    internal JoinStage Stage
    {
        get
        {
            if (_arrived || !_owner.Active)
            {
                return JoinStage.None;
            }

            if (_remote is null)
            {
                return JoinStage.Connecting;
            }

            return Rules is null && !Ready ? JoinStage.Receiving : JoinStage.Ready;
        }
    }

    internal FoundationPublicWorld PublicWorld => _publicWorld;
    internal string LocalActorId { get => _localActor; set => _localActor = value; }
    internal string HostPeerGeneration { get => _hostPeerGeneration; set => _hostPeerGeneration = value; }

    /// <summary>
    /// Takes one message of the host. The public world is encoded once for all guests, so it names no attempt; every
    /// other message must name the attempt of this visit.
    /// </summary>
    internal void ReceiveGuest(FoundationEnvelope envelope)
    {
        if (envelope.AttemptId.Length > 0 ? !StringComparer.Ordinal.Equals(x: envelope.AttemptId, y: Link.Attempt)
                : envelope.Kind is not ("state" or "world-part" or "reject"))
        {
            Link.RejectedPackets++;
            return;
        }

        if (envelope.Kind is "reject")
        {
            if (_remote is null)
            {
                Lifetime.Fail(refusal: new SessionRefusal(reason: SessionRefusal.Read(word: envelope.Reason)));
            }

            return;
        }

        switch (envelope.Kind)
        {
            case "action-result" or "view-part" or "view-revoke":
                ReceiveGuestRun(envelope: envelope);
                return;
            case "notice":
                ReceiveNotice(envelope: envelope);
                return;
            case "document-part":
                ReceiveRules(envelope: envelope);
                return;
            case "end":
                ReceiveHostEnd(envelope: envelope);
                return;
        }

        if (envelope.Kind is not ("baseline" or "state" or "world-part")
                || envelope.Snapshot is not FoundationSnapshot candidate)
        {
            return;
        }

        if (_remote is not null && (!StringComparer.Ordinal.Equals(x: candidate.SessionId, y: _remote.SessionId)
                || candidate.Revision <= _remote.Revision || RegressesActorTime(candidate: candidate)))
        {
            Link.RejectedPackets++;
            return;
        }

        if (envelope.Kind is "baseline")
        {
            InstallBaseline(envelope: envelope, candidate: candidate);
        }
        else if (envelope.Kind is "world-part")
        {
            ReceivePublicPart(envelope: envelope, candidate: candidate);
        }
        else
        {
            InstallState(candidate: candidate, world: envelope.Game?.Body, parts: 1);
        }
    }

    /// <summary>Gets what the host told about the other players since the last call.</summary>
    internal ImmutableArray<SessionNotice> TakeNotices()
    {
        return Joined?.Take() ?? [];
    }

    internal bool IsKnownHostGeneration(string generation)
    {
        return _remote is null || StringComparer.Ordinal.Equals(x: _hostPeerGeneration, y: generation);
    }

    internal void SendLiveness()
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

    private readonly FoundationCoordinator _owner;
    private string _localActor = "";
    private string _hostPeerGeneration = "";
    private readonly FoundationPublicWorld _publicWorld = new();
    private readonly DocumentParts _parts = new();
    private FoundationSnapshot? _remote;
    private string _expectedSession = "";
    private long _heartbeatSequence;
    private readonly FoundationViewInbox _runInbox = new();
    private JsonElement? _remoteWorld;

    /// <summary>Whether the last installed world was lost. It stays known while the connection is away.</summary>
    private bool _ended;

    /// <summary>
    /// Whether the world was here once together with control over a survivor or the view as a spectator.
    /// </summary>
    private bool _arrived;
    private volatile FoundationRunReadback? _guestRunReadback;
    private bool Ready => _owner.Ready;
    private bool IsHost => _owner.IsHost;
    private string PlayerId => _owner.PlayerId;
    private string BindingId { get => _owner.BindingId; set => _owner.BindingId = value; }
    private long InstalledRevision { get => _owner.InstalledRevision; set => _owner.InstalledRevision = value; }
    private (string survivorId, long generation, long deathGeneration)? LocalRunControl =>
            _owner.LocalRunControl;
    private FoundationPeerLink Link => _owner.Link;
    private FoundationRunRequests Requests => _owner.Requests;
    private FoundationConnectionLifetime Lifetime => _owner.Lifetime;

    private bool CurrentRoster(FoundationSnapshot candidate)
    {
        return _remote is not null && candidate.Participants.Any(predicate: p => StringComparer.Ordinal.Equals(
                x: p.BindingId, y: BindingId) && StringComparer.Ordinal.Equals(x: p.Actor.PlayerId, y: PlayerId)
                && StringComparer.Ordinal.Equals(x: p.Actor.ActorId, y: _localActor) && (!Ready || p.Ready));
    }

    private void ReceivePublicPart(FoundationEnvelope envelope, FoundationSnapshot candidate)
    {
        if (!CurrentRoster(candidate: candidate))
        {
            return;
        }

        Lifetime.LastResponse = Link.Now();
        if (_publicWorld.Offer(envelope: envelope) is { } complete)
        {
            InstallState(candidate: complete.roster, world: complete.world, parts: envelope.Game?.Parts ?? 0);
            Acknowledge(revision: complete.roster.Revision, replaceable: true);
        }
    }

    /// <summary>Tells the host that a state is here: the first one of the visit, or a whole large world.</summary>
    private void Acknowledge(long revision, bool replaceable = false)
    {
        Link.Send(peer: 1, envelope: new FoundationEnvelope(kind: "ack", sessionId: _remote?.SessionId ?? "",
                playerId: PlayerId, actorId: _localActor, bindingId: BindingId, revision: revision,
                attemptId: Link.Attempt), replaceable: replaceable);
    }

    private void InstallState(FoundationSnapshot candidate, JsonElement? world, int parts)
    {
        if (!CurrentRoster(candidate: candidate) || world is null && _remoteWorld is not null)
        {
            return;
        }

        _publicWorld.Discard(revision: candidate.Revision);
        _remote = candidate;
        _remoteWorld = world;
        if (world is { } publicState)
        {
            _ended = FoundationPublicWorld.Ended(world: publicState);
            InstalledParts = parts;
            InstalledAt = Link.Now();
            _runInbox.ObservePublic(world: publicState, revision: candidate.Revision, binding: BindingId);
        }

        Lifetime.LastResponse = Link.Now();
        RefreshGuestReadback();
    }

    /// <summary>
    /// Takes the farewell of the host and confirms it. Before the first message of the run the guest does not know its
    /// place there yet. Then the own attempt and the own player are enough, because only this join ends by it.
    /// </summary>
    private void ReceiveHostEnd(FoundationEnvelope envelope)
    {
        if (_remote is null ? !StringComparer.Ordinal.Equals(x: envelope.PlayerId, y: PlayerId)
                : !IsCurrentHostMessage(envelope: envelope))
        {
            return;
        }

        Link.Send(peer: 1, envelope: new FoundationEnvelope(kind: "end-ack", sessionId: envelope.SessionId,
                bindingId: envelope.BindingId, playerId: PlayerId, actorId: envelope.ActorId,
                attemptId: Link.Attempt));
        Lifetime.Fail(refusal: new SessionRefusal(reason: SessionReason.HostEnded));
    }

    /// <summary>
    /// Takes an answer or a view of the host. After the end of a run an accepted view is a response of the host: it has
    /// a new number, the public state no longer changes, and a repeated state is no response. While the run goes on,
    /// only its state is one; otherwise a guest could keep a frozen picture without a message.
    /// </summary>
    private void ReceiveGuestRun(FoundationEnvelope envelope)
    {
        if (Link.Connection?.Connected != true || !IsCurrentHostMessage(envelope: envelope)
                || envelope.Game is not { } game)
        {
            Link.RejectedPackets++;
            return;
        }

        if (envelope.Kind is "action-result")
        {
            if (CurrentReceipt(frame: game) && envelope.Sequence <= Requests.Sequence)
            {
                Requests.RememberCampFeedback(sequence: envelope.Sequence, kind: game.Action, status: game.Status,
                        replayed: game.Replayed);
                if (envelope.Sequence >= (Requests.RunActionFeedback?.sequence ?? 0)
                        && !Requests.Released(sequence: envelope.Sequence))
                {
                    Requests.RunActionFeedback = (envelope.Sequence, game.Action, game.Status, game.Replayed);
                    Requests.RememberHudFeedback(epoch: game.Epoch, kind: game.Action, status: game.Status,
                            replayed: game.Replayed, sequence: envelope.Sequence);
                }
            }
        }
        else if (!_runInbox.Offer(envelope: envelope, now: Link.Now()))
        {
            Link.RejectedPackets++;
        }
        else if (_ended)
        {
            Lifetime.LastResponse = Link.Now();
        }

        RefreshGuestReadback();
    }

    /// <summary>
    /// Keeps a notice about another player. It is no sign of life, because only the state of the run is one.
    /// </summary>
    private void ReceiveNotice(FoundationEnvelope envelope)
    {
        if (!IsCurrentHostMessage(envelope: envelope) || envelope.Game is not { } frame
                || Joined?.Keep(notice: ProtocolNotice.Read(frame: frame)) != true)
        {
            Link.RejectedPackets++;
        }
    }

    private bool CurrentReceipt(FoundationRunFrame frame)
    {
        return LocalRunControl is { } control && (frame.Action is "respawn"
                ? frame.Epoch == control.deathGeneration
                : frame.Epoch == control.generation
                        && StringComparer.Ordinal.Equals(x: frame.Survivor, y: control.survivorId));
    }

    private void RefreshGuestReadback()
    {
        _guestRunReadback = Ready && _remote is { } roster
                ? new FoundationRunReadback(roster: roster, world: _remoteWorld, views: _runInbox.Views,
                        feedback: Requests.RunReceipt)
                : null;
        _arrived |= _guestRunReadback?.World is not null && _runInbox.Control is not null;
    }

    private bool IsCurrentHostMessage(FoundationEnvelope envelope)
    {
        return _remote is not null && StringComparer.Ordinal.Equals(x: envelope.SessionId, y: _remote.SessionId)
                && StringComparer.Ordinal.Equals(x: envelope.BindingId, y: BindingId)
                && StringComparer.Ordinal.Equals(x: envelope.PlayerId, y: PlayerId)
                && StringComparer.Ordinal.Equals(x: envelope.ActorId, y: _localActor);
    }

    private bool RegressesActorTime(FoundationSnapshot candidate)
    {
        return _remote?.Participants.Any(predicate: previous => candidate.Participants.Any(predicate: current =>
                StringComparer.Ordinal.Equals(x: previous.Actor.ActorId, y: current.Actor.ActorId)
                        && current.Actor.ElapsedMilliseconds < previous.Actor.ElapsedMilliseconds)) == true;
    }

    private void InstallBaseline(FoundationEnvelope envelope, FoundationSnapshot candidate)
    {
        if (_expectedSession.Length > 0 && !StringComparer.Ordinal.Equals(x: _expectedSession,
                y: candidate.SessionId))
        {
            Lifetime.Fail(refusal: new SessionRefusal(reason: SessionReason.Gone));
            return;
        }

        if (_remote is not null || !StringComparer.Ordinal.Equals(x: envelope.PlayerId, y: PlayerId)
                || !candidate.Participants.Any(predicate: p => StringComparer.Ordinal.Equals(x: p.BindingId,
                        y: envelope.BindingId) && StringComparer.Ordinal.Equals(x: p.Actor.PlayerId, y: PlayerId)
                        && StringComparer.Ordinal.Equals(x: p.Actor.ActorId, y: envelope.ActorId) && !p.Ready))
        {
            throw new InvalidDataException(message: "BASELINE_OWNERSHIP");
        }

        Joined = new JoinedState(sessionName: envelope.SessionName, entry: JoinedState.Read(word: envelope.Entry)
                ?? throw new InvalidDataException(message: "BASELINE_ENTRY"));
        _remote = candidate;
        BindingId = envelope.BindingId;
        _localActor = envelope.ActorId;
        _hostPeerGeneration = Link.Connection?.PeerGeneration(peer: 1) ?? "";
        InstalledRevision = candidate.Revision;
        Lifetime.LastResponse = Link.Now();
        Link.RecordEvent(value: "baseline-installed:" + BindingId);
    }

    /// <summary>
    /// Takes a part of the rule files of the host. With the last one the whole set passes the checks of a new run, and
    /// only then this guest says that it is ready. Files that would not pass end the attempt. Later parts change
    /// nothing.
    /// </summary>
    private void ReceiveRules(FoundationEnvelope envelope)
    {
        if (!IsCurrentHostMessage(envelope: envelope) || envelope.Game is not { } frame)
        {
            Link.RejectedPackets++;
            return;
        }

        if (Rules is not null || Ready)
        {
            return;
        }

        Lifetime.LastResponse = Link.Now();
        try
        {
            if (_parts.Offer(frame: frame) is not { } files)
            {
                return;
            }

            Rules = RunDocuments.Embedded.WithRules(rules: files);
        }
        catch (InvalidDataException error)
        {
            Link.RecordEvent(value: "rules-refused:" + error.Message);
            Lifetime.Fail(refusal: new SessionRefusal(reason: SessionReason.Closed));
            return;
        }

        Acknowledge(revision: InstalledRevision);
        Link.RecordEvent(value: "baseline-acknowledged:" + BindingId);
    }
}
