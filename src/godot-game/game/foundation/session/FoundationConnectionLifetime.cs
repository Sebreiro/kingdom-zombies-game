using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Notices;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Session;

/// <summary>The connection's lifetime: timeouts, peer removal, failure, closing, draining and close epochs.</summary>
internal sealed class FoundationConnectionLifetime
{
    /// <summary>
    /// How long a guest may be silent before a new connection of the same player takes its place (U-12), and how long a
    /// host may be silent before its guest reads that it does not answer. It is shorter than the shortest time after
    /// which the other side counts as lost.
    /// </summary>
    internal const long SilentMilliseconds = 2000;

    internal FoundationConnectionLifetime(FoundationCoordinator owner)
    {
        _owner = owner;
    }

    internal bool Used { get => _used; set => _used = value; }
    internal bool Closed => _closed;
    internal long Epoch => _lifetime;
    internal long StartedAt { get => _startedAt; set => _startedAt = value; }
    internal long LastResponse { get => _lastResponse; set => _lastResponse = value; }

    /// <summary>Gets or sets how long the other side may be silent before it counts as lost.</summary>
    internal long LossMilliseconds { get; set; } = 10000;

    /// <summary>Gets or sets how long an attempt to join may take.</summary>
    internal long JoinMilliseconds { get; set; } = 30000;

    /// <summary>
    /// Gets whether the host gave no sign of life for longer than the limit, or the connection to it is gone. It is
    /// judged once in each update, after everything that has arrived was read, so a guest whose own computer stood
    /// still does not blame its host.
    /// </summary>
    internal bool HostSilent { get; private set; }

    /// <summary>
    /// Ends what took too long. A guest that loses its connection before it plays goes at once, because a connection
    /// never comes back and such a guest has nothing to keep. When the silence of a host begins, this player lets go
    /// of everything, because its screen forgets it in the same moment.
    /// </summary>
    internal void Expire()
    {
        long now = Link.Now();
        Admission.ExpireAdmissions(now: now);
        Replica.RunInbox.Expire(now: now);
        if (!IsHost && Link.Connection?.Connected != true)
        {
            Replica.RunInbox.Disconnect(revision: Replica.Remote?.Revision ?? 0);
            Replica.RemoteWorld = null;
            Replica.GuestRunReadback = null;
        }

        if (Session is not null)
        {
            foreach ((int sender, FoundationPeerBinding peer) in Link.Peers.ToArray())
            {
                bool attached = Link.Attached(sender: sender, peer: peer);
                if (peer.Ready ? now - peer.LastResponse >= LossMilliseconds
                        : !attached || now - peer.StartedAt >= JoinMilliseconds)
                {
                    RemovePeer(sender: sender, peer: peer, reason: "response-timeout");
                }
                else if (!attached)
                {
                    Session.StopHeldMovement(bindingId: peer.BindingId);
                }
            }
        }
        else if (Active)
        {
            ExpireGuest(now: now);
        }

        bool silent = !IsHost && Ready && (Link.Connection?.Connected != true
                || now - _lastResponse > SilentMilliseconds);
        bool begins = silent && !HostSilent;
        HostSilent = silent;
        if (begins)
        {
            Requests.LetGo();
        }
    }

    /// <summary>
    /// Removes a guest from the run. The others learn why, except about a guest that never came in. The name is the one
    /// of the player, because after a replacement its old binding is gone and the player stands there with the new one.
    /// </summary>
    internal void RemovePeer(int sender, FoundationPeerBinding peer, string reason)
    {
        if (!Link.Peers.TryGetValue(key: sender, value: out FoundationPeerBinding? current)
                || !ReferenceEquals(objA: current, objB: peer))
        {
            return;
        }

        Link.Peers.Remove(key: sender);
        if (Admission.Admissions.TryGetValue(key: sender, value: out FoundationAdmissionHistory? history)
                && !history.Expired && StringComparer.Ordinal.Equals(x: history.Generation,
                        y: peer.ConnectionGeneration)
                && StringComparer.Ordinal.Equals(x: history.Generation,
                        y: Link.Connection?.PeerGeneration(peer: sender)))
        {
            history.Outcomes[key: peer.Baseline.AttemptId] = new FoundationEnvelope(kind: "reject",
                    attemptId: peer.Baseline.AttemptId, reason: SessionRefusal.Code(reason: SessionReason.Closed));
        }

        NoticeKind? kind = reason switch
        {
            "left" => NoticeKind.Left,
            "response-timeout" or "connection-replaced" => NoticeKind.Lost,
            _ => null,
        };
        string? name = Session?.Snapshot.Participants.FirstOrDefault(predicate: participant =>
                StringComparer.Ordinal.Equals(x: participant.Actor.PlayerId, y: peer.PlayerId))?.Label;
        Session?.RemoveParticipant(bindingId: peer.BindingId);
        Link.RecordEvent(value: "departed:" + peer.BindingId + ":" + reason);
        if (peer.Ready && kind is { } known && name is not null)
        {
            Admission.Announce(kind: known, name: name, bindingId: peer.BindingId);
        }

        Publisher.BroadcastState();
    }

    /// <summary>Ends the session by itself. The first reason stays.</summary>
    internal void Fail(SessionRefusal refusal)
    {
        if (_owner.End.Reason is SessionReason.None)
        {
            _owner.End = refusal;
        }

        BeginClose(drain: false);
    }

    internal void BeginClose(bool drain)
    {
        if (_closed || _draining)
        {
            if (!drain && _draining)
            {
                FinishClose();
            }

            return;
        }

        Active = false;
        Replica.GuestRunReadback = null;
        _lifetime = checked(_lifetime + 1);
        try
        {
            Session?.Close();
            SendDeparture();
        }
        finally
        {
            Forget(drain: drain);
        }
    }

    /// <summary>
    /// Goes on with the goodbye. An error of the network comes out of this call, but it never keeps the session open
    /// for longer than the time that it waits at most.
    /// </summary>
    internal void DrainEnd()
    {
        if (!_draining)
        {
            return;
        }

        try
        {
            ReadConfirmations();
        }
        finally
        {
            ForgetGone();
            if ((!_drainingGuest && Link.Peers.Count == 0)
                    || Link.Now() - _closingAt >= (_drainingGuest ? DepartureMilliseconds : EndMilliseconds))
            {
                FinishClose();
            }
        }
    }

    /// <summary>How long a leaving guest keeps its connection, so that its farewell goes out.</summary>
    private const long DepartureMilliseconds = 250;

    /// <summary>
    /// How long a host waits at most for its guests to confirm the end of the session. A guest that has just joined
    /// composes the world in frames of up to 0.6 s; with less time it would only see a lost connection.
    /// </summary>
    private const long EndMilliseconds = 1500;
    private readonly FoundationCoordinator _owner;
    private bool _used;

    /// <summary>Whether the connection of this attempt to join stood once.</summary>
    private bool _reached;
    private bool _closed;
    private bool _draining;
    private bool _drainingGuest;
    private long _lifetime;
    private long _startedAt;
    private long _lastResponse;
    private long _closingAt;
    private FoundationSession? Session { get => _owner.Session; set => _owner.Session = value; }
    private bool Active { get => _owner.Active; set => _owner.Active = value; }
    private bool Ready => _owner.Ready;
    private bool IsHost => _owner.IsHost;
    private string PlayerId => _owner.PlayerId;
    private string BindingId { get => _owner.BindingId; set => _owner.BindingId = value; }
    private FoundationPeerLink Link => _owner.Link;
    private FoundationRunRequests Requests => _owner.Requests;
    private FoundationRunRouter Router => _owner.Router;
    private FoundationRunPublisher Publisher => _owner.Publisher;
    private FoundationHostAdmission Admission => _owner.Admission;
    private FoundationGuestReplica Replica => _owner.Replica;

    /// <summary>
    /// Ends the visit of a guest that waited too long. Before the connection stands only the time of the join counts.
    /// The silence of the host counts from the connection on, so a host that starts late can still be joined. A guest
    /// that joins has no run to keep and gives up as soon as its connection is gone. A playing one keeps its run until
    /// the host was silent for the whole limit.
    /// </summary>
    private void ExpireGuest(long now)
    {
        bool connected = Link.Connection?.Connected == true;
        if (connected && !_reached)
        {
            _reached = true;
            _lastResponse = now;
        }

        bool silent = now - _lastResponse >= LossMilliseconds;
        if (Ready ? silent : _reached && (silent || !connected))
        {
            Fail(refusal: new SessionRefusal(reason: SessionReason.HostLost));
        }
        else if (!Ready && now - _startedAt >= JoinMilliseconds)
        {
            Fail(refusal: new SessionRefusal(reason: SessionReason.Timeout));
        }
    }

    /// <summary>Forgets the run. With <paramref name="drain"/> the connection stays for the last messages.</summary>
    private void Forget(bool drain)
    {
        Replica.ExpectedSession = "";
        _drainingGuest = drain && !IsHost && Link.Connection?.Connected == true;
        _draining = _drainingGuest || (drain && IsHost && Link.Peers.Count > 0);
        _closingAt = Link.Now();
        Session = null;
        Replica.Remote = null;
        Replica.RemoteWorld = null;
        Replica.RunInbox.Clear();
        Replica.PublicWorld.Clear();
        Requests.ResetViews();
        Router.RespawnPoll.Clear();
        Requests.RunActionFeedback = null;
        Requests.CampActionFeedback = null;
        Requests.ActionHudFeedback = null;
        Requests.VitalsHudFeedback = null;
        BindingId = "";
        Replica.LocalActorId = "";
        Replica.HostPeerGeneration = "";
        Requests.Sequence = 0;
        if (!_draining)
        {
            FinishClose();
        }
    }

    /// <summary>Reads which guests confirmed the end of the session.</summary>
    private void ReadConfirmations()
    {
        foreach (ConnectionPacket packet in Link.Connection?.Poll(maximumPackets: 64) ?? [])
        {
            if (!StringComparer.Ordinal.Equals(x: packet.Generation, y: Link.Generation))
            {
                continue;
            }

            try
            {
                if (ProtocolHead.Read(bytes: packet.Payload.Span).Differs(own: Link.Own) is not SessionReason.None)
                {
                    Link.RejectedPackets++;
                    continue;
                }

                FoundationEnvelope envelope = FoundationProtocol.Decode(bytes: packet.Payload);
                if (Link.Peers.TryGetValue(key: packet.Sender, value: out FoundationPeerBinding? peer)
                        && envelope.Kind is "end-ack" && FoundationPeerLink.Bound(envelope: envelope, peer: peer)
                        && StringComparer.Ordinal.Equals(x: envelope.SessionId, y: peer.Baseline.SessionId))
                {
                    Link.Peers.Remove(key: packet.Sender);
                }
            }
            catch (Exception error) when (error is InvalidDataException or JsonException
                    or InvalidOperationException or FormatException or KeyNotFoundException)
            {
                Link.RejectedPackets++;
            }
        }
    }

    /// <summary>Says goodbye to the other side. A guest that cannot be reached keeps no other one from it.</summary>
    private void SendDeparture()
    {
        if (IsHost)
        {
            var errors = new List<Exception>();
            foreach ((int sender, FoundationPeerBinding peer) in Link.Peers)
            {
                try
                {
                    Link.Send(peer: sender, envelope: PeerMessage(kind: "end", peer: peer));
                }
                catch (Exception error)
                {
                    errors.Add(item: error);
                }
            }

            ErrorGroup.Throw(errors: errors);
        }
        else
        {
            Link.Send(peer: 1, envelope: new FoundationEnvelope(kind: Replica.Remote is null ? "cancel" : "bye",
                    sessionId: Replica.Remote?.SessionId ?? "", playerId: PlayerId, actorId: Replica.LocalActorId,
                    bindingId: BindingId, attemptId: Link.Attempt));
        }
    }

    /// <summary>
    /// Stops waiting for guests without a connection. A guest confirms the end and closes at once, so its confirmation
    /// often comes together with the loss of its connection and is not delivered.
    /// </summary>
    private void ForgetGone()
    {
        foreach ((int sender, FoundationPeerBinding peer) in Link.Peers.ToArray())
        {
            if (!StringComparer.Ordinal.Equals(x: Link.Connection?.PeerGeneration(peer: sender),
                    y: peer.ConnectionGeneration))
            {
                Link.Peers.Remove(key: sender);
            }
        }
    }

    private static FoundationEnvelope PeerMessage(string kind, FoundationPeerBinding peer)
    {
        return new FoundationEnvelope(kind: kind, sessionId: peer.Baseline.SessionId, playerId: peer.PlayerId,
                actorId: peer.ActorId, bindingId: peer.BindingId, attemptId: peer.Baseline.AttemptId);
    }

    private void FinishClose()
    {
        if (_closed)
        {
            return;
        }

        _closed = true;
        _draining = false;
        _drainingGuest = false;
        Link.Peers.Clear();
        Admission.Admissions.Clear();
        Link.Connection?.Close();
        Link.RecordEvent(value: "closed");
    }
}
