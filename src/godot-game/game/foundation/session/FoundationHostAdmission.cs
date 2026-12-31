using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Notices;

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
    /// place, with a survivor or as a spectator who waits for one. A lost run is never "Full", because nobody can join
    /// it later either.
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
        RetireReplacedConnection(sender: sender, playerId: envelope.PlayerId);
        if (envelope.Kind is "hello")
        {
            Admit(sender: sender, envelope: envelope);
            return;
        }

        if (envelope.Kind is "cancel" && Cancel(sender: sender, envelope: envelope))
        {
            return;
        }

        if (!Link.Peers.TryGetValue(key: sender, value: out FoundationPeerBinding? peer)
                || !Link.Attached(sender: sender, peer: peer)
                || !StringComparer.Ordinal.Equals(x: envelope.SessionId, y: Session?.Snapshot.SessionId)
                || !FoundationPeerLink.Bound(envelope: envelope, peer: peer))
        {
            Link.RejectedPackets++;
            Link.RecordEvent(value: "packet-rejected:binding-session-attempt");
            return;
        }

        if (envelope.Kind is "ack" && peer.Ready && envelope.Revision > peer.BaselineRevision
                && envelope.Revision <= Session.Snapshot.Revision)
        {
            peer.LastResponse = Link.Now();
            peer.StateConfirmedAt = Link.Now();
            peer.StatesUnconfirmed = 0;
        }
        else if (envelope.Kind is "ack" && !peer.Ready && envelope.Revision == peer.BaselineRevision)
        {
            Admitted(sender: sender, peer: peer);
        }
        else if (envelope.Kind is "action")
        {
            Router.ReceiveRunAction(sender: sender, peer: peer, envelope: envelope);
        }
        else if (envelope.Kind is "bye")
        {
            Lifetime.RemovePeer(sender: sender, peer: peer, reason: "left");
        }
        else if (envelope.Kind is "ping" && envelope.Sequence > peer.HeartbeatSequence)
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

    /// <summary>
    /// Judges the players who came back while their old connection was silent. The coordinator calls it when it has
    /// read everything that has arrived, because after a standstill of this computer every guest looks silent. A
    /// broken message is not counted, so the first call after the first message of a player only marks it, and the next
    /// one decides.
    /// </summary>
    internal void SettleReturns()
    {
        foreach ((int sender, (FoundationEnvelope hello, string generation, bool seen)) in _returns.ToArray())
        {
            if (Session is null || !StringComparer.Ordinal.Equals(x: generation,
                    y: Link.Connection?.PeerGeneration(peer: sender)))
            {
                _returns.Remove(key: sender);
            }
            else if (!seen)
            {
                _returns[key: sender] = (hello, generation, true);
            }
            else
            {
                _returns.Remove(key: sender);
                if (SilentPeer(playerId: hello.PlayerId) is { } old)
                {
                    TakeOver(sender: sender, hello: hello, old: old);
                }
                else
                {
                    Admit(sender: sender, envelope: hello);
                }
            }
        }
    }

    /// <summary>
    /// Tells this player and every other guest what happened to the player of <paramref name="bindingId"/>. A guest
    /// that joins later learns nothing of it, because a notice is sent once. While the session closes and after a lost
    /// run nobody is told anything.
    /// </summary>
    internal void Announce(NoticeKind kind, string name, string bindingId)
    {
        if (!_owner.Active || Session is not { Ended: false } session)
        {
            return;
        }

        var notice = new SessionNotice { Number = checked(++_lastNotice), Kind = kind, Name = name };
        _notices.Add(item: notice);
        foreach ((int sender, FoundationPeerBinding peer) in Link.Peers)
        {
            if (Link.CurrentReadyPeer(sender: sender) is not null
                    && !StringComparer.Ordinal.Equals(x: peer.BindingId, y: bindingId))
            {
                Link.Send(peer: sender, envelope: new FoundationEnvelope(kind: "notice",
                        sessionId: session.Snapshot.SessionId, playerId: peer.PlayerId, actorId: peer.ActorId,
                        bindingId: peer.BindingId, attemptId: peer.Baseline.AttemptId,
                        game: ProtocolNotice.Frame(notice: notice)));
            }
        }
    }

    /// <summary>Gets what happened to the guests since the last call, for the screen of the host.</summary>
    internal ImmutableArray<SessionNotice> TakeNotices()
    {
        ImmutableArray<SessionNotice> taken = [.. _notices];
        _notices.Clear();
        return taken;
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

    /// <summary>The players who came back over a silent connection, at most one for each sender.</summary>
    private readonly Dictionary<int, (FoundationEnvelope hello, string generation, bool seen)> _returns = [];

    /// <summary>What happened to the guests and was not taken yet.</summary>
    private readonly List<SessionNotice> _notices = [];
    private long _lastNotice;

    /// <summary>The rule files of this session as message bodies. They are made once, for the first guest.</summary>
    private ImmutableArray<JsonElement> _rules;
    private FoundationSession? Session => _owner.Session;
    private FoundationPeerLink Link => _owner.Link;
    private FoundationRunRouter Router => _owner.Router;
    private FoundationRunPublisher Publisher => _owner.Publisher;
    private FoundationConnectionLifetime Lifetime => _owner.Lifetime;

    /// <summary>
    /// Removes a guest whose number went to the connection of another player. The same player keeps its survivor, and
    /// the rules for a silent connection decide.
    /// </summary>
    private void RetireReplacedConnection(int sender, string playerId)
    {
        if (Link.Peers.TryGetValue(key: sender, value: out FoundationPeerBinding? obsolete)
                && !Link.Attached(sender: sender, peer: obsolete)
                && !StringComparer.Ordinal.Equals(x: obsolete.PlayerId, y: playerId))
        {
            Lifetime.RemovePeer(sender: sender, peer: obsolete, reason: "connection-replaced");
        }
    }

    /// <summary>Forgets a player who gives up its attempt. False means that there was none to forget.</summary>
    private bool Cancel(int sender, FoundationEnvelope envelope)
    {
        if (_returns.Remove(key: sender))
        {
            return true;
        }

        if (!Link.Peers.TryGetValue(key: sender, value: out FoundationPeerBinding? pending) || pending.Ready
                || !StringComparer.Ordinal.Equals(x: envelope.AttemptId, y: pending.Baseline.AttemptId)
                || !StringComparer.Ordinal.Equals(x: envelope.PlayerId, y: pending.PlayerId))
        {
            return false;
        }

        Lifetime.RemovePeer(sender: sender, peer: pending, reason: "cancelled");
        return true;
    }

    private void Admit(int sender, FoundationEnvelope envelope)
    {
        if (sender <= 1 || Session is null)
        {
            return;
        }

        if (Link.Peers.TryGetValue(key: sender, value: out FoundationPeerBinding? previous)
                && Link.Attached(sender: sender, peer: previous))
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
            if (SilentPeer(playerId: envelope.PlayerId) is null)
            {
                Refuse(sender: sender, hello: envelope, reason: SessionReason.Connected);
            }
            else if (!_returns.TryGetValue(key: sender, value: out (FoundationEnvelope hello, string generation,
                    bool seen) kept) || !StringComparer.Ordinal.Equals(x: kept.generation, y: history.Generation)
                    || !StringComparer.Ordinal.Equals(x: kept.hello.AttemptId, y: envelope.AttemptId))
            {
                _returns[key: sender] = (envelope, history.Generation, false);
            }

            return;
        }

        Reserve(sender: sender, envelope: envelope);
    }

    /// <summary>
    /// Finds the connection of a player that has been silent for longer than the limit. A player whose connection still
    /// answers, and the host itself, have none.
    /// </summary>
    private (int sender, FoundationPeerBinding peer)? SilentPeer(string playerId)
    {
        foreach ((int sender, FoundationPeerBinding peer) in Link.Peers)
        {
            if (StringComparer.Ordinal.Equals(x: peer.PlayerId, y: playerId)
                    && Link.Now() - peer.LastResponse > FoundationConnectionLifetime.SilentMilliseconds)
            {
                return (sender, peer);
            }
        }

        return null;
    }

    /// <summary>
    /// Puts a player in the place of its own silent connection. The survivor moves first, so it is free at no moment.
    /// Only when there is none to move does the player come in like one who was away.
    /// </summary>
    private void TakeOver(int sender, FoundationEnvelope hello, (int sender, FoundationPeerBinding peer) old)
    {
        string binding = Guid.NewGuid().ToString(format: "N");
        string actor = Guid.NewGuid().ToString(format: "N");
        bool moved = Session is { } session && SessionEntry.Replace(session: session, oldBindingId: old.peer.BindingId,
                bindingId: binding, actorId: actor, label: FoundationDisplay.Line(value: hello.Label));
        Lifetime.RemovePeer(sender: old.sender, peer: old.peer, reason: "connection-replaced");
        if (moved)
        {
            Offer(sender: sender, hello: hello, binding: binding, actor: actor);
        }
        else
        {
            Reserve(sender: sender, envelope: hello);
        }
    }

    private void Reserve(int sender, FoundationEnvelope envelope)
    {
        string binding = Guid.NewGuid().ToString(format: "N");
        string actor = Guid.NewGuid().ToString(format: "N");
        if (Session?.AddParticipant(bindingId: binding, playerId: envelope.PlayerId, actorId: actor,
                label: FoundationDisplay.Line(value: envelope.Label)) != true)
        {
            Refuse(sender: sender, hello: envelope, reason: Session?.Ended == true ? SessionReason.Ended
                    : SessionReason.Full);
            return;
        }

        Offer(sender: sender, hello: envelope, binding: binding, actor: actor);
    }

    /// <summary>Gives a guest that has its place in the run the first message about it.</summary>
    private void Offer(int sender, FoundationEnvelope hello, string binding, string actor)
    {
        _returns.Remove(key: sender);
        FoundationSnapshot state = Publisher.HostPublication();
        var baseline = new FoundationEnvelope(kind: "baseline", sessionId: state.SessionId,
                playerId: hello.PlayerId, actorId: actor, bindingId: binding, revision: state.Revision,
                snapshot: state, attemptId: hello.AttemptId,
                sessionName: JoinedState.NameOf(run: SessionName, host: Link.Label),
                entry: JoinedState.Word(entry: Session is { } session
                        ? SessionEntry.Of(session: session, bindingId: binding) : null));
        var peer = new FoundationPeerBinding(bindingId: binding, playerId: hello.PlayerId,
                actorId: actor, baselineRevision: state.Revision, baseline: baseline, startedAt: Link.Now(),
                connectionGeneration: Link.Connection?.PeerGeneration(peer: sender) ?? "");
        Link.Peers.Add(key: sender, value: peer);
        AdmissionHistory(sender: sender).Outcomes[key: hello.AttemptId] = baseline;
        Deliver(sender: sender, peer: peer);
        Link.RecordEvent(value: "baseline-offered:" + binding);
    }

    /// <summary>
    /// Sends the first message of a visit and behind it the rule files of the run, which the guest must have before it
    /// plays. A second greeting gets only the first message, because everything of this answer arrives.
    /// </summary>
    private void Deliver(int sender, FoundationPeerBinding peer)
    {
        Link.Send(peer: sender, envelope: peer.Baseline);
        if (Session is not { } session)
        {
            return;
        }

        if (_rules.IsDefault)
        {
            _rules = DocumentParts.Of(documents: session.Documents);
        }

        foreach (JsonElement part in _rules)
        {
            Link.Send(peer: sender, envelope: new FoundationEnvelope(kind: "document-part",
                    sessionId: peer.Baseline.SessionId, playerId: peer.PlayerId, actorId: peer.ActorId,
                    bindingId: peer.BindingId, attemptId: peer.Baseline.AttemptId,
                    game: new FoundationRunFrame { Body = part }));
        }
    }

    /// <summary>Refuses a greeting for good. One that waited for a silent connection waits no longer.</summary>
    private void Refuse(int sender, FoundationEnvelope hello, SessionReason reason)
    {
        _returns.Remove(key: sender);
        string word = SessionRefusal.Code(reason: reason);
        var outcome = new FoundationEnvelope(kind: "reject", attemptId: hello.AttemptId,
                playerId: hello.PlayerId, reason: word);
        AdmissionHistory(sender: sender).Outcomes[key: hello.AttemptId] = outcome;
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

    /// <summary>Lets a guest play that has the first state of its visit, and gives it the newest one.</summary>
    private void Admitted(int sender, FoundationPeerBinding peer)
    {
        peer.Ready = true;
        peer.LastResponse = Link.Now();
        peer.ReadyAt = Link.Now();
        Session?.MarkReady(bindingId: peer.BindingId);
        Link.RecordEvent(value: "ready:" + peer.BindingId);
        Publisher.PublishPeerRunViews(sender: sender, peer: peer, force: true);
        if (Session?.Snapshot.Participants.FirstOrDefault(predicate: participant =>
                StringComparer.Ordinal.Equals(x: participant.BindingId, y: peer.BindingId)) is { } player)
        {
            Announce(kind: NoticeKind.Joined, name: player.Label, bindingId: peer.BindingId);
        }

        Publisher.BroadcastState();
    }
}
