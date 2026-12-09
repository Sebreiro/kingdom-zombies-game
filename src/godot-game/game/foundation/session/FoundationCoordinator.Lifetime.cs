using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Session;

internal sealed partial class FoundationCoordinator
{
    internal void RequestClose()
    {
        BeginClose(drain: true);
    }

    private const long JoinTimeoutMilliseconds = 30000;
    private const long ResponseTimeoutMilliseconds = 10000;
    private bool _used;
    private bool _closed;
    private bool _draining;
    private bool _drainingGuest;
    private long _lifetime;
    private long _startedAt;
    private long _lastResponse;
    private long _closingAt;

    private void Expire()
    {
        long now = Link.Now();
        ExpireAdmissions(now: now);
        _runInbox.Expire(now: now);
        if (!IsHost && Link.Connection?.Connected != true)
        {
            _runInbox.Disconnect(revision: _remote?.Revision ?? 0);
            _remoteWorld = null;
            _guestRunReadback = null;
        }

        if (_session is not null)
        {
            foreach ((int sender, FoundationPeerBinding peer) in Link.Peers.ToArray())
            {
                string? current = Link.Connection?.PeerGeneration(peer: sender);
                if (!string.IsNullOrEmpty(value: current) && !StringComparer.Ordinal.Equals(
                        x: peer.ConnectionGeneration, y: current))
                {
                    RemovePeer(sender: sender, peer: peer, reason: "connection-replaced");
                }
                else if (peer.Ready ? now - peer.LastResponse >= ResponseTimeoutMilliseconds
                        : now - peer.StartedAt >= JoinTimeoutMilliseconds)
                {
                    RemovePeer(sender: sender, peer: peer, reason: "response-timeout");
                }
                else if (string.IsNullOrEmpty(value: current))
                {
                    _session.StopHeldMovement(bindingId: peer.BindingId);
                }
            }
        }
        else if (_active && (Ready ? now - _lastResponse >= ResponseTimeoutMilliseconds
                : now - _startedAt >= JoinTimeoutMilliseconds))
        {
            Fail(reason: Ready ? "Connection lost: the host stopped responding. Host or join another session."
                    : "Join timed out after 30 seconds. Check the address and try again.");
        }
    }

    private void RemovePeer(int sender, FoundationPeerBinding peer, string reason)
    {
        if (!Link.Peers.TryGetValue(key: sender, value: out FoundationPeerBinding? current)
                || !ReferenceEquals(objA: current, objB: peer))
        {
            return;
        }

        Link.Peers.Remove(key: sender);
        if (_admissions.TryGetValue(key: sender, value: out FoundationAdmissionHistory? history)
                && !history.Expired && StringComparer.Ordinal.Equals(x: history.Generation,
                        y: peer.ConnectionGeneration)
                && StringComparer.Ordinal.Equals(x: history.Generation,
                        y: Link.Connection?.PeerGeneration(peer: sender)))
        {
            history.Outcomes[key: peer.Baseline.AttemptId] = new FoundationEnvelope(kind: "reject",
                    label: "This admission attempt is closed. Join again.", attemptId: peer.Baseline.AttemptId);
        }
        _session?.RemoveParticipant(bindingId: peer.BindingId);
        Link.RecordEvent(value: "departed:" + peer.BindingId + ":" + reason);
        BroadcastState();
    }

    private void Fail(string reason)
    {
        Error = reason;
        BeginClose(drain: false);
    }

    private void BeginClose(bool drain)
    {
        if (_closed || _draining)
        {
            if (!drain && _draining)
            {
                FinishClose();
            }

            return;
        }

        _active = false;
        _guestRunReadback = null;
        _lifetime = checked(_lifetime + 1);
        _session?.Close();
        SendDeparture();
        _expectedSession = "";
        _drainingGuest = drain && !IsHost && Link.Connection?.Connected == true;
        _draining = _drainingGuest || (drain && IsHost && Link.Peers.Count > 0);
        _closingAt = Link.Now();
        _session = null;
        _remote = null;
        _remoteWorld = null;
        _runInbox.Clear();
        _publicWorld.Clear();
        _localOwnGrid = null;
        _localExternalGrid = null;
        _localOwnWindows = [];
        _localExternalWindows = [];
        _localNearby = default;
        _localExternalPage = default;
        _respawnPoll.Clear();
        RunActionFeedback = null;
        CampActionFeedback = null;
        ActionHudFeedback = null;
        VitalsHudFeedback = null;
        BindingId = "";
        _localActor = "";
        _hostPeerGeneration = "";
        _sequence = 0;
        if (!_draining)
        {
            FinishClose();
        }
    }

    private void SendDeparture()
    {
        if (IsHost)
        {
            foreach ((int sender, FoundationPeerBinding peer) in Link.Peers)
            {
                Link.Send(peer: sender, envelope: PeerMessage(kind: "end", peer: peer));
            }
        }
        else
        {
            Link.Send(peer: 1, envelope: new FoundationEnvelope(kind: _remote is null ? "cancel" : "bye",
                    sessionId: _remote?.SessionId ?? "", playerId: PlayerId, actorId: _localActor,
                    bindingId: BindingId, attemptId: Link.Attempt));
        }
    }

    private void DrainEnd()
    {
        if (!_draining)
        {
            return;
        }

        foreach (ConnectionPacket packet in Link.Connection?.Poll(maximumPackets: 64) ?? [])
        {
            if (!StringComparer.Ordinal.Equals(x: packet.Generation, y: Link.Generation))
            {
                continue;
            }

            try
            {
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

        if ((!_drainingGuest && Link.Peers.Count == 0) || Link.Now() - _closingAt >= 250)
        {
            FinishClose();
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
        _admissions.Clear();
        Link.Connection?.Close();
        Link.RecordEvent(value: "closed");
    }
}
