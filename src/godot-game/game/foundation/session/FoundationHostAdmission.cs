using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Session;

/// <summary>The host's admission of guests: hello handling, baseline offers, refusals and attempt history.</summary>
internal sealed class FoundationHostAdmission
{
    internal FoundationHostAdmission(FoundationCoordinator owner)
    {
        _owner = owner;
    }

    internal Dictionary<int, FoundationAdmissionHistory> Admissions => _admissions;

    /// <summary>
    /// Gets what the session list says about joining the own session. "Available" means that the next guest gets a
    /// place. A lost run is never "Full", because nobody can join it later either.
    /// </summary>
    internal string Availability => Session switch
    {
        { HasPlace: true } => "Available",
        { Ended: false, IsFull: true } => "Full",
        _ => "Unavailable",
    };

    internal void ReceiveHost(int sender, FoundationEnvelope envelope)
    {
        RetireReplacedConnection(sender: sender);
        if (envelope.Kind is "hello")
        {
            Admit(sender: sender, envelope: envelope);
            return;
        }

        if (envelope.Kind is "cancel" && Link.Peers.TryGetValue(key: sender,
                value: out FoundationPeerBinding? pending) && !pending.Ready
                && StringComparer.Ordinal.Equals(x: envelope.AttemptId, y: pending.Baseline.AttemptId)
                && StringComparer.Ordinal.Equals(x: envelope.PlayerId, y: pending.PlayerId))
        {
            Lifetime.RemovePeer(sender: sender, peer: pending, reason: "cancelled");
            return;
        }

        if (!Link.Peers.TryGetValue(key: sender, value: out FoundationPeerBinding? peer)
                || !StringComparer.Ordinal.Equals(x: envelope.SessionId, y: Session?.Snapshot.SessionId)
                || !FoundationPeerLink.Bound(envelope: envelope, peer: peer))
        {
            Link.RejectedPackets++;
            Link.RecordEvent(value: "packet-rejected:binding-session-attempt");
            return;
        }

        if (envelope.Kind is "ack" && envelope.Revision == peer.BaselineRevision)
        {
            if (!peer.Ready)
            {
                peer.Ready = true;
                peer.LastResponse = Link.Now();
                Session?.MarkReady(bindingId: peer.BindingId);
                Link.RecordEvent(value: "ready:" + peer.BindingId);
                Publisher.PublishPeerRunViews(sender: sender, peer: peer, force: true);
            }

            Publisher.BroadcastState();
        }
        else if (envelope.Kind is "action")
        {
            Router.ReceiveRunAction(sender: sender, peer: peer, envelope: envelope);
        }
        else if (envelope.Kind is "bye")
        {
            Lifetime.RemovePeer(sender: sender, peer: peer, reason: "left");
        }
        else if (envelope.Kind is "ping" && peer.Ready && envelope.Sequence > peer.HeartbeatSequence)
        {
            peer.HeartbeatSequence = envelope.Sequence;
            peer.LastResponse = Link.Now();
        }
    }

    internal void Reject(int sender, string reason)
    {
        Link.Send(peer: sender, envelope: new FoundationEnvelope(kind: "reject", label: reason));
        Link.RecordEvent(value: "admission-rejected:" + reason);
    }

    /// <summary>
    /// Answers the greeting of a player with another game. The own head in front of the answer tells the difference, so
    /// the word is only "closed". Nothing about the attempt is kept.
    /// </summary>
    internal void RefuseOther(int sender, SessionReason part)
    {
        Link.Send(peer: sender, envelope: new FoundationEnvelope(kind: "reject", reason: SessionRefusal.Code(
                reason: SessionReason.Closed)));
        Link.RecordEvent(value: "admission-rejected:" + SessionRefusal.Code(reason: part));
    }

    internal void ExpireAdmissions(long now)
    {
        foreach ((int sender, FoundationAdmissionHistory history) in _admissions.ToArray())
        {
            if (history.Generation.Length == 0 || !StringComparer.Ordinal.Equals(x: history.Generation,
                    y: Link.Connection?.PeerGeneration(peer: sender)))
            {
                _admissions.Remove(key: sender);
            }
            else if (now - history.StartedAt >= 30000)
            {
                history.Outcomes.Clear();
                history.Expired = true;
            }
        }
    }

    private readonly FoundationCoordinator _owner;
    private readonly Dictionary<int, FoundationAdmissionHistory> _admissions = [];
    private FoundationSession? Session => _owner.Session;
    private FoundationPeerLink Link => _owner.Link;
    private FoundationRunRouter Router => _owner.Router;
    private FoundationRunPublisher Publisher => _owner.Publisher;
    private FoundationConnectionLifetime Lifetime => _owner.Lifetime;

    private void RetireReplacedConnection(int sender)
    {
        if (Link.Peers.TryGetValue(key: sender, value: out FoundationPeerBinding? obsolete)
                && !StringComparer.Ordinal.Equals(x: obsolete.ConnectionGeneration,
                        y: Link.Connection?.PeerGeneration(peer: sender)))
        {
            Lifetime.RemovePeer(sender: sender, peer: obsolete, reason: "connection-replaced");
        }
    }

    private void Admit(int sender, FoundationEnvelope envelope)
    {
        if (sender <= 1 || Session is null)
        {
            return;
        }

        if (Link.Peers.TryGetValue(key: sender, value: out FoundationPeerBinding? previous))
        {
            if (StringComparer.Ordinal.Equals(x: previous.PlayerId, y: envelope.PlayerId)
                    && StringComparer.Ordinal.Equals(x: previous.Baseline.AttemptId, y: envelope.AttemptId))
            {
                Link.Send(peer: sender, envelope: previous.Baseline);
            }
            else
            {
                Reject(sender: sender, reason: "Duplicate active connection attempt.");
            }

            return;
        }

        FoundationAdmissionHistory history = AdmissionHistory(sender: sender);
        if (!history.Expired && history.Outcomes.TryGetValue(key: envelope.AttemptId,
                value: out FoundationEnvelope? outcome))
        {
            Link.Send(peer: sender, envelope: outcome);
            return;
        }

        if (history.Expired || history.Outcomes.Count >= 32)
        {
            Reject(sender: sender, reason: "This connection's admission window is closed. Reconnect to join again.");
            return;
        }

        if (envelope.SessionId.Length > 0 && !StringComparer.Ordinal.Equals(x: envelope.SessionId,
                y: Session.Snapshot.SessionId))
        {
            Refuse(sender: sender, hello: envelope, reason: "The selected session is no longer available. "
                    + "Refresh the list or enter a host address.");
            return;
        }

        if (Session.Snapshot.Participants.Any(predicate: p => StringComparer.Ordinal.Equals(
                x: p.Actor.PlayerId, y: envelope.PlayerId)))
        {
            Refuse(sender: sender, hello: envelope, reason: "Duplicate profile is already connected.");
            return;
        }

        Reserve(sender: sender, envelope: envelope);
    }

    private void Reserve(int sender, FoundationEnvelope envelope)
    {
        string binding = Guid.NewGuid().ToString(format: "N");
        string actor = Guid.NewGuid().ToString(format: "N");
        if (Session?.AddParticipant(bindingId: binding, playerId: envelope.PlayerId, actorId: actor,
                label: envelope.Label) != true)
        {
            Refuse(sender: sender, hello: envelope, reason: Session?.Ended == true
                    ? "Ended: the run of this session is lost."
                    : "Full: this session already has four participants or reservations.");
            return;
        }

        FoundationSnapshot state = Publisher.HostPublication();
        var baseline = new FoundationEnvelope(kind: "baseline", sessionId: state.SessionId,
                playerId: envelope.PlayerId, actorId: actor, bindingId: binding, revision: state.Revision,
                snapshot: state, attemptId: envelope.AttemptId);
        Link.Peers.Add(key: sender, value: new FoundationPeerBinding(bindingId: binding, playerId: envelope.PlayerId,
                actorId: actor, baselineRevision: state.Revision, baseline: baseline, startedAt: Link.Now(),
                connectionGeneration: Link.Connection?.PeerGeneration(peer: sender) ?? ""));
        AdmissionHistory(sender: sender).Outcomes.Add(key: envelope.AttemptId, value: baseline);
        Link.Send(peer: sender, envelope: baseline);
        Link.RecordEvent(value: "baseline-offered:" + binding);
    }

    private void Refuse(int sender, FoundationEnvelope hello, string reason)
    {
        var outcome = new FoundationEnvelope(kind: "reject", label: reason, attemptId: hello.AttemptId,
                playerId: hello.PlayerId);
        AdmissionHistory(sender: sender).Outcomes.Add(key: hello.AttemptId, value: outcome);
        Link.Send(peer: sender, envelope: outcome);
        Link.RecordEvent(value: "admission-rejected:" + reason);
    }

    private FoundationAdmissionHistory AdmissionHistory(int sender)
    {
        string generation = Link.Connection?.PeerGeneration(peer: sender) ?? "";
        if (!_admissions.TryGetValue(key: sender, value: out FoundationAdmissionHistory? history)
                || !StringComparer.Ordinal.Equals(x: generation, y: history.Generation))
        {
            history = new FoundationAdmissionHistory(generation: generation, startedAt: Link.Now());
            _admissions[key: sender] = history;
        }

        if (Link.Now() - history.StartedAt >= 30000)
        {
            history.Outcomes.Clear();
            history.Expired = true;
        }

        return history;
    }
}
