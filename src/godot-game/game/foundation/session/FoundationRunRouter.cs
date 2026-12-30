using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Session;

/// <summary>Checks and applies the run actions that guests send to the host, and answers each one.</summary>
internal sealed class FoundationRunRouter
{
    internal FoundationRunRouter(FoundationCoordinator owner)
    {
        _owner = owner;
    }

    internal long AcceptedIntents { get; private set; }
    internal FoundationMovementCommand? LastAcceptedIntent { get; private set; }
    internal long LastAcceptedRevision { get; private set; } = -1;
    internal List<(int sender, FoundationEnvelope envelope)> RespawnPoll => _respawnPoll;

    internal void ReceiveRunAction(int sender, FoundationPeerBinding peer, FoundationEnvelope envelope)
    {
        FoundationRunFrame frame = envelope.Game ?? throw new InvalidDataException(message: "WIRE_ACTION");
        if (!peer.Ready || Link.CurrentReadyPeer(sender: sender) is null)
        {
            Link.RejectedPackets++;
            return;
        }

        if (!MatchesActionControl(sender: sender, frame: frame))
        {
            CompleteRunAction(sender: sender, peer: peer, envelope: envelope,
                    status: frame.Action is "respawn" ? "StaleDeath" : "AccessLost", replayed: false,
                    remember: false);
            return;
        }

        if (envelope.Sequence <= peer.RunSequence)
        {
            bool replay = envelope.Sequence == peer.RunSequence && peer.RunStatus.Length != 0
                    && StringComparer.Ordinal.Equals(x: frame.Action, y: peer.RunAction);
            if (envelope.Sequence != peer.RunSequence || peer.RunStatus.Length != 0)
            {
                CompleteRunAction(sender: sender, peer: peer, envelope: envelope,
                        status: replay ? peer.RunStatus : "StaleRequest", replayed: replay, remember: false);
            }

            return;
        }

        if (frame.Action is "respawn")
        {
            RememberRunAction(peer: peer, envelope: envelope, status: "");
            _respawnPoll.Add(item: (sender, envelope));
            return;
        }

        (string status, bool replayed) result = frame.Action switch
        {
            "window" => (ChangeWindows(sender: sender, peer: peer, frame: frame), false),
            "workspace" => (ChangeWorkspace(peer: peer, frame: frame), false),
            "nearby-page" => (ChangeNearbyPage(peer: peer, frame: frame), false),
            "external-items-page" => (ChangeExternalItemsPage(sender: sender, peer: peer, frame: frame), false),
            "camp-view" => (ChangeCampView(sender: sender, peer: peer, frame: frame), false),
            _ => DispatchPeerAction(sender: sender, envelope: envelope, frame: frame),
        };
        CompleteRunAction(sender: sender, peer: peer, envelope: envelope, status: result.status,
                replayed: result.replayed, remember: result.status is not ("InvalidAction" or "StaleRequest"));
    }

    internal static bool ValidIds(ImmutableArray<long> ids)
    {
        return !ids.IsDefault && ids.Length <= FoundationProtocol.MaximumWindowSelectors
                && ids.All(predicate: id => id > 0) && ids.Distinct().Count() == ids.Length;
    }

    internal static bool MatchesWindow(
            ImmutableArray<(string scope, long generation, long token, JsonElement header,
                    ImmutableArray<JsonElement> rows)> views, string scope, long? requested)
    {
        return requested is null || views.Any(predicate: view => StringComparer.Ordinal.Equals(
                x: view.scope, y: scope) && view.header.GetProperty(propertyName: "ContainerId") is
                { ValueKind: JsonValueKind.Number } id && id.GetInt64() == requested);
    }

    internal void FinishRespawnPoll()
    {
        if (_respawnPoll.Count == 0)
        {
            return;
        }

        ImmutableArray<(int sender, FoundationEnvelope envelope)> allowed = [.. _respawnPoll.Where(
                predicate: row => row.sender == 0 || Link.CurrentReadyPeer(sender: row.sender) is { } peer
                        && FoundationPeerLink.Bound(envelope: row.envelope, peer: peer))];
        _respawnPoll.Clear();
        ImmutableArray<(string status, bool replayed)> results = Access.DispatchBoundRunRespawns(
                requests: [.. allowed.Select(selector: row =>
                        (row.sender, row.envelope.Game?.Epoch ?? 0, row.envelope.Sequence))]);
        for (int index = 0; index < results.Length; index++)
        {
            (int sender, FoundationEnvelope envelope) = allowed[index];
            (string status, bool replayed) = results[index];
            if (sender == 0)
            {
                Requests.RunActionFeedback = (envelope.Sequence, "respawn", status, replayed);
            }
            else if (Link.CurrentReadyPeer(sender: sender) is { } peer
                    && FoundationPeerLink.Bound(envelope: envelope, peer: peer))
            {
                CompleteRunAction(sender: sender, peer: peer, envelope: envelope, status: status, replayed: replayed);
            }
        }
    }

    internal void ObserveRunMovement(string binding, string player, string actor, long sequence,
            JsonElement request, string status)
    {
        if (status is not ("Accepted" or "Overloaded" or "InsufficientStamina" or "Airborne"))
        {
            Link.RejectedPackets++;
            return;
        }

        AcceptedIntents++;
        LastAcceptedRevision = Session?.Snapshot.Revision ?? -1;
        LastAcceptedIntent = new FoundationMovementCommand(sessionId: Session?.Snapshot.SessionId ?? "",
                playerId: player, actorId: actor, direction: request.GetProperty(propertyName: "Direction").GetInt32(),
                bindingId: binding, sequence: sequence);
        _owner.PendingPublication = true;
    }

    private readonly FoundationCoordinator _owner;
    private readonly List<(int sender, FoundationEnvelope envelope)> _respawnPoll = [];
    private FoundationSession? Session => _owner.Session;
    private FoundationPeerLink Link => _owner.Link;
    private FoundationRunRequests Requests => _owner.Requests;
    private FoundationRunAccess Access => _owner.Access;
    private FoundationRunPublisher Publisher => _owner.Publisher;

    private (string status, bool replayed) DispatchPeerAction(int sender, FoundationEnvelope envelope,
            FoundationRunFrame frame)
    {
        JsonElement request = frame.Body ?? throw new InvalidDataException(message: "WIRE_ACTION");
        (string status, bool replayed, long _) = Access.DispatchBoundRunAction(sender: sender,
                key: (frame.Survivor, frame.Epoch, envelope.Sequence), kind: frame.Action, request: request);
        if (frame.Action is "move")
        {
            ObserveRunMovement(binding: envelope.BindingId, player: envelope.PlayerId, actor: envelope.ActorId,
                    sequence: envelope.Sequence, request: request, status: status);
        }

        return (status, replayed);
    }

    private static string ChangeNearbyPage(FoundationPeerBinding peer, FoundationRunFrame frame)
    {
        if (frame.Body is not { } request || request.EnumerateObject().Count() != 1
                || !request.TryGetProperty(propertyName: "Page", value: out JsonElement number)
                || number.ValueKind != JsonValueKind.Number || !number.TryGetInt32(value: out int page) || page < 1)
        {
            return "InvalidAction";
        }

        peer.NearbyPage = page;
        return "Ready";
    }

    private string ChangeCampView(int sender, FoundationPeerBinding peer, FoundationRunFrame frame)
    {
        if (frame.Body is not { } request || request.EnumerateObject().Count() != 1
                || !request.TryGetProperty(propertyName: "Open", value: out JsonElement open)
                || open.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return "InvalidAction";
        }

        if (open.GetBoolean())
        {
            peer.CampEpoch = frame.Epoch;
            return "Ready";
        }

        peer.CampEpoch = 0;
        Publisher.RevokeRunView(sender: sender, peer: peer, revision: Session?.Snapshot.Revision ?? 0,
                serial: checked(++peer.RunViewSerial), correlation: 0, scope: "camp");
        return "Ready";
    }

    private string ChangeExternalItemsPage(int sender, FoundationPeerBinding peer, FoundationRunFrame frame)
    {
        if (frame.Body is not { } request || request.EnumerateObject().Count() != 2
                || !request.TryGetProperty(propertyName: "Token", value: out JsonElement key)
                || key.ValueKind != JsonValueKind.Number || !key.TryGetInt64(value: out long token) || token <= 0
                || !request.TryGetProperty(propertyName: "Page", value: out JsonElement number)
                || number.ValueKind != JsonValueKind.Number || !number.TryGetInt32(value: out int page) || page < 1)
        {
            return "InvalidAction";
        }

        if (!Access.CurrentExternalToken(sender: sender, token: token))
        {
            return "AccessLost";
        }

        peer.ExternalItemsPage = (token, page);
        return "Ready";
    }

    private string ChangeWindows(int sender, FoundationPeerBinding peer, FoundationRunFrame frame)
    {
        JsonElement body = frame.Body ?? throw new InvalidDataException(message: "WIRE_WINDOW");
        if (body.EnumerateObject().Count() != 2
                || !body.TryGetProperty(propertyName: "OwnGrid", value: out JsonElement own)
                || !body.TryGetProperty(propertyName: "ExternalGrid", value: out JsonElement external))
        {
            return "InvalidAction";
        }

        long? ownId = own.ValueKind == JsonValueKind.Null ? null : own.GetInt64();
        long? externalId = external.ValueKind == JsonValueKind.Null ? null : external.GetInt64();
        if (ownId is <= 0 || externalId is <= 0)
        {
            return "InvalidAction";
        }

        if (Access.ReadBoundRunViews(sender: sender, ownGrid: ownId, externalGrid: externalId) is not { } capture
                || !MatchesWindow(views: capture.views, scope: "own", requested: ownId)
                || !MatchesWindow(views: capture.views, scope: "external", requested: externalId))
        {
            return "AccessLost";
        }

        peer.OwnGrid = ownId;
        peer.ExternalGrid = externalId;
        return "Ready";
    }

    private bool MatchesActionControl(int sender, FoundationRunFrame frame)
    {
        return Access.ReadBoundRunControl(sender: sender) is { } control && (frame.Action is "respawn"
                ? control.deathGeneration == frame.Epoch
                : control.generation == frame.Epoch
                        && StringComparer.Ordinal.Equals(x: control.survivorId, y: frame.Survivor));
    }

    private static string ChangeWorkspace(FoundationPeerBinding peer, FoundationRunFrame frame)
    {
        if (frame.Body is not { } body || body.EnumerateObject().Count() != 2
                || !body.TryGetProperty(propertyName: "Own", value: out JsonElement own)
                || !body.TryGetProperty(propertyName: "External", value: out JsonElement external)
                || own.ValueKind != JsonValueKind.Array || external.ValueKind != JsonValueKind.Array
                || own.GetArrayLength() > FoundationProtocol.MaximumWindowSelectors
                || external.GetArrayLength() > FoundationProtocol.MaximumWindowSelectors)
        {
            return "InvalidAction";
        }

        ImmutableArray<long> left = [.. own.EnumerateArray().Select(selector: row => row.GetInt64())];
        ImmutableArray<long> right = [.. external.EnumerateArray().Select(selector: row => row.GetInt64())];
        if (!ValidIds(ids: left) || !ValidIds(ids: right))
        {
            return "InvalidAction";
        }

        peer.OwnWindows = left;
        peer.ExternalWindows = right;
        return "Ready";
    }

    private void CompleteRunAction(int sender, FoundationPeerBinding peer, FoundationEnvelope envelope,
            string status, bool replayed, bool remember = true)
    {
        if (remember && envelope.Sequence >= peer.RunSequence)
        {
            RememberRunAction(peer: peer, envelope: envelope, status: status);
        }

        long revision = Session?.Snapshot.Revision ?? 0;
        Link.Send(peer: sender, envelope: new FoundationEnvelope(kind: "action-result", sessionId: envelope.SessionId,
                bindingId: peer.BindingId, playerId: peer.PlayerId, actorId: peer.ActorId,
                attemptId: peer.Baseline.AttemptId, sequence: envelope.Sequence, revision: revision,
                game: new FoundationRunFrame
                {
                    Action = envelope.Game?.Action ?? "",
                    Epoch = envelope.Game?.Epoch ?? 0,
                    Survivor = envelope.Game?.Survivor ?? "",
                    Status = status,
                    Replayed = replayed
                }));
        bool inventoryCorrection = !replayed && envelope.Game?.Action is not ("move" or "attack" or "draw" or "guard"
                or "shove" or "bag" or "food" or "respawn" or "nearby-page" or "external-items-page" or "camp-view");
        bool externalPage = !replayed && status is "Ready" && envelope.Game?.Action is "external-items-page";
        Publisher.PublishPeerRunViews(sender: sender, peer: peer, force: inventoryCorrection,
                correlation: envelope.Sequence, includeExternal: externalPage);
    }

    private void RememberRunAction(FoundationPeerBinding peer, FoundationEnvelope envelope, string status)
    {
        peer.RunSequence = envelope.Sequence;
        peer.RunAction = envelope.Game?.Action ?? "";
        peer.RunStatus = status;
        peer.LastResponse = Link.Now();
    }
}
