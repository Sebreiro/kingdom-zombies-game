using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Session;

internal sealed partial class FoundationCoordinator
{
    private string _localActor = "";
    private string _hostPeerGeneration = "";
    private readonly FoundationPublicWorld _publicWorld = new();

    private void ReceiveGuest(FoundationEnvelope envelope)
    {
        if (envelope.AttemptId.Length > 0 && !StringComparer.Ordinal.Equals(x: envelope.AttemptId, y: Link.Attempt))
        {
            Link.RejectedPackets++;
            return;
        }

        if (envelope.Kind is "reject")
        {
            if (_remote is null)
            {
                Fail(reason: envelope.Label);
            }

            return;
        }

        if (!StringComparer.Ordinal.Equals(x: envelope.AttemptId, y: Link.Attempt))
        {
            Link.RejectedPackets++;
            return;
        }

        if (envelope.Kind is "action-result" or "view-part" or "view-revoke")
        {
            ReceiveGuestRun(envelope: envelope);
            return;
        }

        if (envelope.Kind is "end")
        {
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
            InstallState(candidate: candidate, world: envelope.Game?.Body);
        }
    }

    private bool IsKnownHostGeneration(string generation)
    {
        return _remote is null || StringComparer.Ordinal.Equals(x: _hostPeerGeneration, y: generation);
    }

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

        _lastResponse = Link.Now();
        if (_publicWorld.Offer(envelope: envelope) is { } complete)
        {
            InstallState(candidate: complete.roster, world: complete.world);
        }
    }

    private void InstallState(FoundationSnapshot candidate, JsonElement? world)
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
            _runInbox.ObservePublic(world: publicState, revision: candidate.Revision, binding: BindingId);
        }

        _lastResponse = Link.Now();
        RefreshGuestReadback();
    }

    private void ReceiveHostEnd(FoundationEnvelope envelope)
    {
        if (!IsCurrentHostMessage(envelope: envelope))
        {
            return;
        }

        Link.Send(peer: 1, envelope: new FoundationEnvelope(kind: "end-ack", sessionId: envelope.SessionId,
                bindingId: BindingId, playerId: PlayerId, actorId: _localActor, attemptId: Link.Attempt));
        Fail(reason: "The host ended the session. Host or join another session.");
    }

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
                if (envelope.Sequence >= (Requests.RunActionFeedback?.sequence ?? 0))
                {
                    Requests.RunActionFeedback = (envelope.Sequence, game.Action, game.Status, game.Replayed);
                    Requests.RememberHudFeedback(epoch: game.Epoch, kind: game.Action, status: game.Status,
                            replayed: game.Replayed);
                }
            }
        }
        else if (!_runInbox.Offer(envelope: envelope, now: Link.Now()))
        {
            Link.RejectedPackets++;
        }

        RefreshGuestReadback();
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
            Fail(reason: "The selected session is no longer available. Refresh the list or enter a host address.");
            return;
        }

        if (_remote is not null || !StringComparer.Ordinal.Equals(x: envelope.PlayerId, y: PlayerId)
                || !candidate.Participants.Any(predicate: p => StringComparer.Ordinal.Equals(x: p.BindingId,
                        y: envelope.BindingId) && StringComparer.Ordinal.Equals(x: p.Actor.PlayerId, y: PlayerId)
                        && StringComparer.Ordinal.Equals(x: p.Actor.ActorId, y: envelope.ActorId) && !p.Ready))
        {
            throw new InvalidDataException(message: "BASELINE_OWNERSHIP");
        }

        _remote = candidate;
        BindingId = envelope.BindingId;
        _localActor = envelope.ActorId;
        _hostPeerGeneration = Link.Connection?.PeerGeneration(peer: 1) ?? "";
        InstalledRevision = candidate.Revision;
        _lastResponse = Link.Now();
        Link.RecordEvent(value: "baseline-installed:" + BindingId);
        Link.Send(peer: 1, envelope: new FoundationEnvelope(kind: "ack", sessionId: candidate.SessionId,
                playerId: PlayerId, actorId: envelope.ActorId, bindingId: BindingId, revision: candidate.Revision,
                attemptId: Link.Attempt));
        Link.RecordEvent(value: "baseline-acknowledged:" + BindingId);
    }
}
