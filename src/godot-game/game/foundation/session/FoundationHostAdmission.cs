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
        SessionName = owner.Link.Label;
    }

    /// <summary>Gets or sets the name of the run for its guests. Without one it is the name of the host.</summary>
    internal string SessionName { get; set; }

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

    /// <summary>
    /// Takes one message of a guest. What only a host may send is counted and dropped. A late confirmation or sign of
    /// life is no fault of the guest.
    /// </summary>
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
        else if (envelope.Kind is not ("ack" or "ping" or "cancel" or "end-ack"))
        {
            Link.RejectedPackets++;
            Link.RecordEvent(value: "packet-rejected:host-only");
        }
    }

    /// <summary>
    /// Refuses a greeting and keeps nothing about it. To a player with another game the word is only "closed", because
    /// the own head in front of the answer shows him the difference.
    /// </summary>
    internal void Reject(int sender, SessionReason reason)
    {
        bool other = reason is SessionReason.Protocol or SessionReason.Release or SessionReason.Content;
        Link.Send(peer: sender, envelope: new FoundationEnvelope(kind: "reject", reason: SessionRefusal.Code(
                reason: other ? SessionReason.Closed : reason)));
        Link.RecordEvent(value: "admission-rejected:" + SessionRefusal.Code(reason: reason));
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
            else if (now - history.StartedAt >= Lifetime.JoinMilliseconds)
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
                Reject(sender: sender, reason: SessionReason.Closed);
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
            Reject(sender: sender, reason: SessionReason.Closed);
            return;
        }

        if (envelope.SessionId.Length > 0 && !StringComparer.Ordinal.Equals(x: envelope.SessionId,
                y: Session.Snapshot.SessionId))
        {
            Refuse(sender: sender, hello: envelope, reason: SessionReason.Gone);
            return;
        }

        if (Session.Snapshot.Participants.Any(predicate: p => StringComparer.Ordinal.Equals(
                x: p.Actor.PlayerId, y: envelope.PlayerId)))
        {
            Refuse(sender: sender, hello: envelope, reason: SessionReason.Connected);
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
            Refuse(sender: sender, hello: envelope, reason: Session?.Ended == true ? SessionReason.Ended
                    : SessionReason.Full);
            return;
        }

        FoundationSnapshot state = Publisher.HostPublication();
        var baseline = new FoundationEnvelope(kind: "baseline", sessionId: state.SessionId,
                playerId: envelope.PlayerId, actorId: actor, bindingId: binding, revision: state.Revision,
                snapshot: state, attemptId: envelope.AttemptId, sessionName: JoinedState.Shorten(name: SessionName),
                entry: JoinedState.Word(entry: SessionEntry.Of(session: Session, bindingId: binding)));
        Link.Peers.Add(key: sender, value: new FoundationPeerBinding(bindingId: binding, playerId: envelope.PlayerId,
                actorId: actor, baselineRevision: state.Revision, baseline: baseline, startedAt: Link.Now(),
                connectionGeneration: Link.Connection?.PeerGeneration(peer: sender) ?? ""));
        AdmissionHistory(sender: sender).Outcomes.Add(key: envelope.AttemptId, value: baseline);
        Link.Send(peer: sender, envelope: baseline);
        Link.RecordEvent(value: "baseline-offered:" + binding);
    }

    private void Refuse(int sender, FoundationEnvelope hello, SessionReason reason)
    {
        string word = SessionRefusal.Code(reason: reason);
        var outcome = new FoundationEnvelope(kind: "reject", attemptId: hello.AttemptId,
                playerId: hello.PlayerId, reason: word);
        AdmissionHistory(sender: sender).Outcomes.Add(key: hello.AttemptId, value: outcome);
        Link.Send(peer: sender, envelope: outcome);
        Link.RecordEvent(value: "admission-rejected:" + word);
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

        if (Link.Now() - history.StartedAt >= Lifetime.JoinMilliseconds)
        {
            history.Outcomes.Clear();
            history.Expired = true;
        }

        return history;
    }
}
