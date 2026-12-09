using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Session;

internal sealed partial class FoundationCoordinator
{
    internal (string survivorId, long generation, long deathGeneration)? LocalRunControl =>
            _session is not null ? ReadBoundRunControl(sender: 0) : _runInbox.Control;
    internal (long sequence, string kind, string status, bool replayed)? RunActionFeedback { get; private set; }

    /// <summary>
    /// Gets the newest result of a priced camp command (FoundationCampProtocol.ActionKinds): the camp window resolves
    /// its request in flight from this slot, so a newer non-camp result in the same frame (a Stash-tab select) never
    /// hides the camp command's own outcome (07-29 1C2-IN-01).
    /// </summary>
    internal (long sequence, string kind, string status, bool replayed)? CampActionFeedback { get; private set; }
    internal (long epoch, long at, string kind, string text)? ActionHudFeedback { get; private set; }
    internal (long epoch, long at, string kind, string text)? VitalsHudFeedback { get; private set; }

    internal (long sequence, string status)? SubmitRunAction(string kind, JsonElement request)
    {
        if (!Ready || LocalActor is not { } actor || LocalRunControl is not { } control)
        {
            return null;
        }

        long epoch = kind is "respawn" ? control.deathGeneration : control.generation;
        if (epoch <= 0)
        {
            return null;
        }

        long sequence = checked(++_sequence);
        string survivor = kind is "respawn" ? "" : control.survivorId;
        FoundationEnvelope envelope = RunActionEnvelope(actor: actor, kind: kind, sequence: sequence,
                survivor: survivor, epoch: epoch, request: request);
        if (_session is not null)
        {
            if (kind is "respawn")
            {
                _respawnPoll.Add(item: (0, envelope));
                return (sequence, "Pending");
            }

            (string status, bool replayed, long revision) outcome = DispatchBoundRunAction(sender: 0,
                    key: (survivor, epoch, sequence), kind: kind, request: request);
            if (kind is "move")
            {
                ObserveRunMovement(binding: BindingId, player: PlayerId, actor: actor.ActorId,
                        sequence: sequence, request: request, status: outcome.status);
            }

            RunActionFeedback = (sequence, kind, outcome.status, outcome.replayed);
            RememberCampFeedback(sequence: sequence, kind: kind, status: outcome.status, replayed: outcome.replayed);
            RememberHudFeedback(epoch: epoch, kind: kind, status: outcome.status, replayed: outcome.replayed);
            return (sequence, outcome.status);
        }

        Link.Send(peer: 1, envelope: envelope);
        return (sequence, "Pending");
    }

    internal void MissingQuickFood()
    {
        if (LocalRunControl is { generation: > 0 } control)
        {
            RememberHudFeedback(epoch: control.generation, kind: "food", status: "StaleFood", replayed: false);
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

        if (ReadRunPublic() is not { } world || ReadLocalRunViews() is not { } local
                || world.roster.Revision != local.revision)
        {
            return null;
        }

        return new FoundationRunReadback(roster: roster, world: world.world,
                views: local.views.ToImmutableDictionary(keySelector: view => view.scope,
                        elementSelector: view => new FoundationRunView(revision: local.revision, epoch:
                                view.generation, token: view.token, header: view.header, rows: view.rows),
                        keyComparer: StringComparer.Ordinal), feedback: RunReceipt);
    }

    internal bool RequestRunWindows(long? ownGrid, long? externalGrid)
    {
        if (!Ready || LocalRunControl is not { generation: > 0 } || ownGrid is <= 0 || externalGrid is <= 0)
        {
            return false;
        }

        if (IsHost)
        {
            if (ReadBoundRunViews(sender: 0, ownGrid: ownGrid, externalGrid: externalGrid) is not { } capture
                    || !MatchesWindow(views: capture.views, scope: "own", requested: ownGrid)
                    || !MatchesWindow(views: capture.views, scope: "external", requested: externalGrid))
            {
                return false;
            }

            _localOwnGrid = ownGrid;
            _localExternalGrid = externalGrid;
            return true;
        }

        return SubmitRunAction(kind: "window", request: JsonSerializer.SerializeToElement(
                value: new { OwnGrid = ownGrid, ExternalGrid = externalGrid })).HasValue;
    }

    internal bool RequestRunWorkspace(ImmutableArray<long> own, ImmutableArray<long> external)
    {
        if (!Ready || LocalRunControl is not { generation: > 0 } || !ValidIds(ids: own)
                || !ValidIds(ids: external))
        {
            return false;
        }

        if (IsHost)
        {
            _localOwnWindows = own;
            _localExternalWindows = external;
            return true;
        }

        return SubmitRunAction(kind: "workspace", request: JsonSerializer.SerializeToElement(value: new
        {
            Own = own,
            External = external,
        })).HasValue;
    }

    internal bool RequestNearbyPage(int page)
    {
        if (!Ready || LocalRunControl is not { generation: > 0 } control || page < 1)
        {
            return false;
        }

        if (IsHost)
        {
            _localNearby = (control.generation, page);
            return true;
        }

        return SubmitRunAction(kind: "nearby-page", request: JsonSerializer.SerializeToElement(
                value: new { Page = page })).HasValue;
    }

    /// <summary>
    /// Opens or closes the private camp scope for the local living controller. FoundationCampWindow is the only
    /// production caller: it opens the scope once per living control epoch (and retries while it is absent) and
    /// keeps it open for that epoch, because the site panel's reach list and the reach hint read the same scope even
    /// with no surface open. A death or a new control drops the scope with the epoch. The close request (open false)
    /// is kept for the camp-view protocol's revoke contract (camp-view Open false revokes a guest's scope); no
    /// production surface sends it (07-29 1C2-IN-02). A host keeps the request locally; a guest sends a camp-view
    /// action.
    /// </summary>
    internal bool RequestRunCamp(bool open)
    {
        if (!Ready || LocalRunControl is not { } control || open && control.generation <= 0)
        {
            return false;
        }

        if (IsHost)
        {
            _localCamp = open ? control.generation : 0;
            return true;
        }

        return SubmitRunAction(kind: "camp-view", request: JsonSerializer.SerializeToElement(
                value: new { Open = open })).HasValue;
    }

    internal bool RequestExternalItemsPage(long token, int page)
    {
        if (!Ready || LocalRunControl is not { generation: > 0 } || token <= 0 || page < 1)
        {
            return false;
        }

        if (IsHost)
        {
            if (!CurrentExternalToken(sender: 0, token: token))
            {
                return false;
            }

            _localExternalPage = (token, page);
            return true;
        }

        return SubmitRunAction(kind: "external-items-page", request: JsonSerializer.SerializeToElement(
                value: new { Token = token, Page = page })).HasValue;
    }

    private readonly FoundationViewInbox _runInbox = new();
    private readonly List<(int sender, FoundationEnvelope envelope)> _respawnPoll = [];
    private JsonElement? _remoteWorld;
    private volatile FoundationRunReadback? _guestRunReadback;
    private long? _localOwnGrid;
    private long? _localExternalGrid;
    private ImmutableArray<long> _localOwnWindows = [];
    private ImmutableArray<long> _localExternalWindows = [];
    private (long epoch, int page) _localNearby;
    private (long token, int page) _localExternalPage;
    private long _localCamp;
    private (long sequence, string status, bool replayed)? RunReceipt => RunActionFeedback is { } receipt
            ? (receipt.sequence, receipt.status, receipt.replayed) : null;

    private (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> views)? ReadLocalRunViews()
    {
        long? generation = LocalRunControl?.generation;
        return RunIdentity(sender: 0) is { } identity ? _session?.ReadRunViews(identity: identity,
                ownGrid: _localOwnGrid, externalGrid: _localExternalGrid, ownWindows: _localOwnWindows,
                externalWindows: _localExternalWindows,
                nearbyPage: _localNearby.epoch == generation ? _localNearby.page : 1,
                externalPage: _localExternalPage, includeCamp: _localCamp > 0 && _localCamp == generation) : null;
    }

    /// <summary>Keeps the newest result of a priced camp command in <see cref="CampActionFeedback"/>.</summary>
    private void RememberCampFeedback(long sequence, string kind, string status, bool replayed)
    {
        if (FoundationCampProtocol.ActionKinds.Contains(item: kind, equalityComparer: StringComparer.Ordinal)
                && sequence >= (CampActionFeedback?.sequence ?? 0))
        {
            CampActionFeedback = (sequence, kind, status, replayed);
        }
    }

    private void RememberHudFeedback(long epoch, string kind, string status, bool replayed)
    {
        if (replayed || epoch <= 0 || LocalRunControl?.generation != epoch)
        {
            return;
        }

        string purpose = kind is "move" ? "jump" : kind;
        if (FoundationHudState.BlockedNotice(kind: purpose, status: status) is { } text)
        {
            if (purpose is "jump")
            {
                VitalsHudFeedback = (epoch, Link.Now(), purpose, text);
            }
            else
            {
                ActionHudFeedback = (epoch, Link.Now(), purpose, text);
            }
        }
        else if (kind is "attack" && status is "EmptyAmmo" && ActionHudFeedback is { kind: "attack" })
        {
            ActionHudFeedback = null;
        }
    }

    private FoundationEnvelope RunActionEnvelope(FoundationActorState actor, string kind, long sequence,
            string survivor, long epoch, JsonElement request)
    {
        return new FoundationEnvelope(kind: "action", sessionId: actor.SessionId,
                playerId: PlayerId, actorId: actor.ActorId, bindingId: BindingId, sequence: sequence,
                attemptId: Link.Attempt, game: new FoundationRunFrame
                {
                    Action = kind,
                    Survivor = survivor,
                    Epoch = epoch,
                    Body = request,
                });
    }

    private void ReceiveRunAction(int sender, FoundationPeerBinding peer, FoundationEnvelope envelope)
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

    private (string status, bool replayed) DispatchPeerAction(int sender, FoundationEnvelope envelope,
            FoundationRunFrame frame)
    {
        JsonElement request = frame.Body ?? throw new InvalidDataException(message: "WIRE_ACTION");
        (string status, bool replayed, long _) = DispatchBoundRunAction(sender: sender,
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
        RevokeRunView(sender: sender, peer: peer, revision: _session?.Snapshot.Revision ?? 0,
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

        if (!CurrentExternalToken(sender: sender, token: token))
        {
            return "AccessLost";
        }

        peer.ExternalItemsPage = (token, page);
        return "Ready";
    }

    private bool CurrentExternalToken(int sender, long token)
    {
        return RunIdentity(sender: sender) is { } identity
                && _session?.ReadRunViewFence(identity: identity, looseItemsOnly: true) is { epoch: > 0 } fence
                && fence.token == token;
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

        if (ReadBoundRunViews(sender: sender, ownGrid: ownId, externalGrid: externalId) is not { } capture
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
        return ReadBoundRunControl(sender: sender) is { } control && (frame.Action is "respawn"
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

    private static bool ValidIds(ImmutableArray<long> ids)
    {
        return !ids.IsDefault && ids.Length <= FoundationProtocol.MaximumWindowSelectors
                && ids.All(predicate: id => id > 0) && ids.Distinct().Count() == ids.Length;
    }

    private static bool MatchesWindow(
            ImmutableArray<(string scope, long generation, long token, JsonElement header,
                    ImmutableArray<JsonElement> rows)> views, string scope, long? requested)
    {
        return requested is null || views.Any(predicate: view => StringComparer.Ordinal.Equals(
                x: view.scope, y: scope) && view.header.GetProperty(propertyName: "ContainerId") is
                { ValueKind: JsonValueKind.Number } id && id.GetInt64() == requested);
    }

    private void FinishRespawnPoll()
    {
        if (_respawnPoll.Count == 0)
        {
            return;
        }

        ImmutableArray<(int sender, FoundationEnvelope envelope)> allowed = [.. _respawnPoll.Where(
                predicate: row => row.sender == 0 || Link.CurrentReadyPeer(sender: row.sender) is { } peer
                        && FoundationPeerLink.Bound(envelope: row.envelope, peer: peer))];
        _respawnPoll.Clear();
        ImmutableArray<(string status, bool replayed)> results = DispatchBoundRunRespawns(
                requests: [.. allowed.Select(selector: row =>
                        (row.sender, row.envelope.Game?.Epoch ?? 0, row.envelope.Sequence))]);
        for (int index = 0; index < results.Length; index++)
        {
            (int sender, FoundationEnvelope envelope) = allowed[index];
            (string status, bool replayed) = results[index];
            if (sender == 0)
            {
                RunActionFeedback = (envelope.Sequence, "respawn", status, replayed);
            }
            else if (Link.CurrentReadyPeer(sender: sender) is { } peer
                    && FoundationPeerLink.Bound(envelope: envelope, peer: peer))
            {
                CompleteRunAction(sender: sender, peer: peer, envelope: envelope, status: status, replayed: replayed);
            }
        }
    }

    private void CompleteRunAction(int sender, FoundationPeerBinding peer, FoundationEnvelope envelope,
            string status, bool replayed, bool remember = true)
    {
        if (remember && envelope.Sequence >= peer.RunSequence)
        {
            RememberRunAction(peer: peer, envelope: envelope, status: status);
        }

        long revision = _session?.Snapshot.Revision ?? 0;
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
        bool inventoryCorrection = !replayed && envelope.Game?.Action is not ("move" or "attack" or "food"
                or "respawn" or "nearby-page" or "external-items-page" or "camp-view");
        bool externalPage = !replayed && status is "Ready" && envelope.Game?.Action is "external-items-page";
        PublishPeerRunViews(sender: sender, peer: peer, force: inventoryCorrection,
                correlation: envelope.Sequence, includeExternal: externalPage);
    }

    private void RememberRunAction(FoundationPeerBinding peer, FoundationEnvelope envelope, string status)
    {
        peer.RunSequence = envelope.Sequence;
        peer.RunAction = envelope.Game?.Action ?? "";
        peer.RunStatus = status;
        peer.LastResponse = Link.Now();
    }

    private void ObserveRunMovement(string binding, string player, string actor, long sequence,
            JsonElement request, string status)
    {
        if (status is not ("Accepted" or "Overloaded" or "InsufficientStamina" or "Airborne"))
        {
            Link.RejectedPackets++;
            return;
        }

        AcceptedIntents++;
        LastAcceptedRevision = _session?.Snapshot.Revision ?? -1;
        LastAcceptedIntent = new FoundationMovementCommand(sessionId: _session?.Snapshot.SessionId ?? "",
                playerId: player, actorId: actor, direction: request.GetProperty(propertyName: "Direction").GetInt32(),
                bindingId: binding, sequence: sequence);
        _pendingPublication = true;
    }

    private void RefreshRunViews()
    {
        foreach ((int sender, FoundationPeerBinding peer) in Link.Peers)
        {
            if (Link.CurrentReadyPeer(sender: sender) is not null)
            {
                PublishPeerRunViews(sender: sender, peer: peer, force: false);
            }
        }
    }

    private void PublishPeerRunViews(int sender, FoundationPeerBinding peer, bool force, long correlation = 0,
            bool includeExternal = false)
    {
        if (_session is not { } session || RunIdentity(sender: sender) is not { } identity
                || session.ReadRunViewFence(identity: identity) is not { } fence)
        {
            return;
        }

        bool changed = (fence.epoch, fence.token, fence.inventoryVersion) != peer.RunViewFence;
        long now = Link.Now();
        bool updateItems = force || changed;
        if (!updateItems && correlation == 0 && now - peer.LastRunStatus < 100)
        {
            return;
        }

        peer.NearbyPage = fence.epoch == peer.RunViewFence.epoch ? peer.NearbyPage : 1;
        peer.CampEpoch = peer.CampEpoch == fence.epoch ? peer.CampEpoch : 0;
        if (session.ReadRunViews(identity: identity, ownGrid: peer.OwnGrid, externalGrid: peer.ExternalGrid,
                includeItems: updateItems, ownWindows: peer.OwnWindows,
                externalWindows: peer.ExternalWindows, nearbyPage: peer.NearbyPage,
                externalPage: peer.ExternalItemsPage, includeExternal: includeExternal,
                includeCamp: peer.CampEpoch > 0 && peer.CampEpoch == fence.epoch) is not { } capture)
        {
            return;
        }

        if (updateItems)
        {
            RevokeChangedItemViews(sender: sender, peer: peer, capture: capture, correlation: correlation);
            if (fence.epoch == 0)
            {
                peer.OwnGrid = null;
                peer.OwnWindows = [];
            }

            if (fence.token == 0)
            {
                peer.ExternalGrid = null;
                peer.ExternalWindows = [];
            }

            peer.RunViewFence = (fence.epoch, fence.token, fence.inventoryVersion);
        }

        long serial = checked(++peer.RunViewSerial);
        foreach ((string? scope, long generation, long token, JsonElement header, ImmutableArray<JsonElement> rows)
                in capture.views)
        {
            var frame = new FoundationRunFrame
            {
                Scope = scope,
                Epoch = generation,
                Token = token,
                View = serial,
                Body = header,
            };
            SendRunView(sender: sender, peer: peer, revision: capture.revision, correlation: correlation,
                    frame: frame, rows: rows);
        }
        peer.LastRunStatus = now;
    }

    private void RevokeChangedItemViews(int sender, FoundationPeerBinding peer,
            (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
                    ImmutableArray<JsonElement> rows)> views) capture, long correlation)
    {
        ImmutableDictionary<string, (long generation, long token, long? container, bool ground, string? target)>
                current = capture.views.Where(predicate: view => view.scope is not ("status" or "nearby" or "camp"))
                        .ToImmutableDictionary(keySelector: view => view.scope, elementSelector: view =>
                                (view.generation, view.token, SelectedContainer(header: view.header),
                                view.header.TryGetProperty(propertyName: "Ground", value: out JsonElement ground)
                                        && ground.GetBoolean(), view.header.TryGetProperty(propertyName: "TargetId",
                                                value: out JsonElement target) ? target.GetString() : null),
                                keyComparer: StringComparer.Ordinal);
        if (!peer.ItemScopes.IsEmpty)
        {
            long serial = checked(++peer.RunViewSerial);
            foreach ((string scope, (long generation, long token, long? container, bool ground, string? target)
                    previous) in peer.ItemScopes)
            {
                if (!current.TryGetValue(key: scope, value: out (long generation, long token, long? container,
                        bool ground, string? target) authorized) || authorized != previous)
                {
                    RevokeRunView(sender: sender, peer: peer, revision: capture.revision, serial: serial,
                            correlation: correlation, scope: scope);
                }
            }
        }

        peer.ItemScopes = current;
    }

    private static long? SelectedContainer(JsonElement header)
    {
        JsonElement id = header.GetProperty(propertyName: "ContainerId");
        return id.ValueKind == JsonValueKind.Null ? null : id.GetInt64();
    }

    private void RevokeRunView(int sender, FoundationPeerBinding peer, long revision, long serial,
            long correlation, string scope)
    {
        Link.Send(peer: sender, envelope: RunViewEnvelope(peer: peer, kind: "view-revoke", revision: revision,
                correlation: correlation, frame: new FoundationRunFrame { Scope = scope, View = serial }));
    }

    private void SendRunView(int sender, FoundationPeerBinding peer, long revision, long correlation,
            FoundationRunFrame frame, ImmutableArray<JsonElement> rows)
    {
        if (Link.Connection?.Connected != true)
        {
            return;
        }

        try
        {
            ImmutableArray<byte[]> parts = FoundationProtocol.EncodeView(rows: rows, envelope: part =>
                    RunViewEnvelope(peer: peer, kind: "view-part", revision: revision, correlation: correlation,
                            frame: part), template: frame);
            foreach (byte[] bytes in parts)
            {
                Link.Connection.Send(peer: sender, payload: bytes);
            }
        }
        catch (InvalidDataException)
        {
            RevokeRunView(sender: sender, peer: peer, revision: revision, serial: frame.View,
                    correlation: correlation, scope: frame.Scope);
            Link.RecordEvent(value: "view-rejected:bounds");
        }
    }

    private static FoundationEnvelope RunViewEnvelope(FoundationPeerBinding peer, string kind, long revision,
            long correlation, FoundationRunFrame frame)
    {
        return new FoundationEnvelope(kind: kind, sessionId: peer.Baseline.SessionId, bindingId: peer.BindingId,
                playerId: peer.PlayerId, actorId: peer.ActorId, attemptId: peer.Baseline.AttemptId,
                revision: revision, sequence: correlation, game: frame);
    }
}
