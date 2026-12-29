using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;
using KingdomZombies.Foundation.Network;

namespace KingdomZombies.Foundation.Session;

/// <summary>Publishes the host's public state and each guest's private run views.</summary>
internal sealed class FoundationRunPublisher
{
    internal FoundationRunPublisher(FoundationCoordinator owner)
    {
        _owner = owner;
    }

    /// <summary>
    /// Gets how many payloads carry the last encoded public world: 1 when it fits one state, 0 before the first one.
    /// </summary>
    internal int SharedParts => _shared?.payloads.Length ?? 0;

    /// <summary>
    /// Sends the public state to every guest. Without a guest it does nothing: the state of each guest starts with its
    /// own baseline, so a guest that joins later misses nothing. A guest whose connection is gone gets nothing, because
    /// its number can belong to a new connection.
    /// </summary>
    internal void BroadcastState()
    {
        if (Session is null || Link.Peers.Count == 0)
        {
            return;
        }

        foreach ((int sender, FoundationPeerBinding peer) in Link.Peers)
        {
            if (Link.Attached(sender: sender, peer: peer))
            {
                SendRunState(sender: sender, peer: peer);
            }
        }
    }

    internal FoundationSnapshot HostPublication()
    {
        FoundationSnapshot snapshot = (Session ?? throw new InvalidOperationException(message: "HOST_REQUIRED"))
                .Snapshot;
        if (ReferenceEquals(objA: snapshot, objB: _hostSource) && _hostPublished is not null)
        {
            return _hostPublished;
        }

        _hostSource = snapshot;
        _hostPublished = new FoundationSnapshot(sessionId: snapshot.SessionId, revision: snapshot.Revision,
                participants: snapshot.Participants.Select(selector: p => p.Slot == 1
                        ? new FoundationParticipantState(bindingId: p.BindingId, label: Link.Label, slot: p.Slot,
                                ready: p.Ready, actor: p.Actor) : p));
        return _hostPublished;
    }

    internal void RefreshRunViews()
    {
        foreach ((int sender, FoundationPeerBinding peer) in Link.Peers)
        {
            if (Link.CurrentReadyPeer(sender: sender) is not null)
            {
                PublishPeerRunViews(sender: sender, peer: peer, force: false);
            }
        }
    }

    internal void PublishPeerRunViews(int sender, FoundationPeerBinding peer, bool force, long correlation = 0,
            bool includeExternal = false)
    {
        if (Session is not { } session || Access.RunIdentity(sender: sender) is not { } identity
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

    internal void RevokeRunView(int sender, FoundationPeerBinding peer, long revision, long serial,
            long correlation, string scope)
    {
        Link.Send(peer: sender, envelope: RunViewEnvelope(peer: peer, kind: "view-revoke", revision: revision,
                correlation: correlation, frame: new FoundationRunFrame { Scope = scope, View = serial }));
    }

    private readonly FoundationCoordinator _owner;
    private FoundationSnapshot? _hostSource;
    private FoundationSnapshot? _hostPublished;
    private (FoundationSnapshot state, ImmutableArray<byte[]> payloads, bool parts)? _shared;
    private FoundationSession? Session => _owner.Session;
    private FoundationPeerLink Link => _owner.Link;
    private FoundationRunAccess Access => _owner.Access;

    private void SendRunState(int sender, FoundationPeerBinding peer)
    {
        if (peer.PublicParts.IsEmpty)
        {
            (ImmutableArray<byte[]> payloads, bool parts) = Shared();
            if (!parts)
            {
                if (Link.Connection?.Connected == true)
                {
                    Link.Connection.Send(peer: sender, payload: payloads[0], reliable: false);
                }

                return;
            }

            peer.PublicParts = ImmutableQueue.CreateRange(items: payloads);
        }

        FlushPublicParts(sender: sender, peer: peer);
    }

    /// <summary>
    /// Gets the encoded public state of the current revision. Every guest gets the same bytes, so it is encoded
    /// once, and only when a guest is ready to take it.
    /// </summary>
    private (ImmutableArray<byte[]> payloads, bool parts) Shared()
    {
        FoundationSnapshot state = HostPublication();
        if (_shared is not { } last || !ReferenceEquals(objA: last.state, objB: state))
        {
            JsonElement? world = Session?.ReadRunPublic() is { } current
                    && current.roster.Revision == state.Revision ? current.world : null;
            byte[]? single = FoundationPublicWorld.EncodeState(roster: state, world: world, own: Link.Own);
            last = (state, single is null && world is { } large
                    ? FoundationPublicWorld.Encode(roster: state, world: large, own: Link.Own)
                    : [single ?? []], single is null);
            _shared = last;
        }

        return (last.payloads, last.parts);
    }

    private void FlushPublicParts(int sender, FoundationPeerBinding peer)
    {
        for (int sent = 0; sent < 4 && !peer.PublicParts.IsEmpty && Link.Connection?.Connected == true; sent++)
        {
            byte[] bytes = peer.PublicParts.Peek();
            Link.Connection.Send(peer: sender, payload: bytes, reliable: true);
            peer.PublicParts = peer.PublicParts.Dequeue();
        }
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
                            frame: part), template: frame, own: Link.Own);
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
