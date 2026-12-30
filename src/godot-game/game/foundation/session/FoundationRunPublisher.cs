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

    /// <summary>How many messages with a state, or with a part of one, may be on the way to a guest.</summary>
    private const int PartsOnTheWay = 4;

    /// <summary>The longest pause between two states, however slow the way to a guest is.</summary>
    private const long LongestPauseMilliseconds = 250;

    /// <summary>
    /// After this time without a sign of life a guest that just came in stands still, because it builds its world. A
    /// guest gives such a sign each half second.
    /// </summary>
    private const long StandingMilliseconds = 750;

    /// <summary>How long a guest may confirm no large world before the same one goes out again.</summary>
    private const long ConfirmMilliseconds = 250;

    /// <summary>How often one large world goes to a guest at most, and how many it may confirm late.</summary>
    private const int MostSends = 4;
    private readonly FoundationCoordinator _owner;
    private FoundationSnapshot? _hostSource;
    private FoundationSnapshot? _hostPublished;
    private (FoundationSnapshot state, ImmutableArray<byte[]> payloads)? _shared;
    private FoundationSession? Session => _owner.Session;
    private FoundationPeerLink Link => _owner.Link;
    private FoundationRunAccess Access => _owner.Access;

    /// <summary>
    /// Sends the next state to a guest, or the rest of a large one. No part of a state is sent as a reliable message.
    /// Such a message is repeated after a time that grows when a guest stands still for a moment, and everything
    /// behind it waits for seconds (U-78). A state needs no repeat, because the next one is newer.
    /// </summary>
    private void SendRunState(int sender, FoundationPeerBinding peer)
    {
        if (Link.Connection?.Connected != true)
        {
            return;
        }

        if (peer.PublicParts.IsEmpty)
        {
            if (Link.Now() - peer.StateSentAt < Pause(sender: sender, peer: peer))
            {
                return;
            }

            peer.PublicParts = ImmutableQueue.CreateRange(items: NextState(peer: peer));
        }

        for (int sent = 0; sent < 4 && !peer.PublicParts.IsEmpty; sent++)
        {
            Link.Connection.Send(peer: sender, payload: peer.PublicParts.Peek(), reliable: false);
            peer.PublicParts = peer.PublicParts.Dequeue();
            peer.StateSentAt = Link.Now();
        }
    }

    /// <summary>
    /// Gets how long the next state waits after the last one. The slower the round trip and the larger the last state,
    /// the longer it is, so a weak way gets no flood. A skipped state is no loss. A guest that builds its world reads
    /// nothing, and its buffer holds only 256 KiB. When states fill it, the reliable messages behind them get lost.
    /// Later a missing sign of life says nothing about that, because it may be lost on the way itself.
    /// </summary>
    private long Pause(int sender, FoundationPeerBinding peer)
    {
        if (peer.LastResponse - peer.ReadyAt < StandingMilliseconds
                && Link.Now() - peer.LastResponse > StandingMilliseconds)
        {
            return LongestPauseMilliseconds;
        }

        long roundTrip = Link.Connection?.RoundTrip(peer: sender) ?? 0;
        return Math.Min(val1: LongestPauseMilliseconds, val2: roundTrip * peer.StateParts.Length / PartsOnTheWay);
    }

    /// <summary>
    /// Gets the parts of the next state for a guest, which is the newest one. A large world is worth nothing without
    /// one of its parts, and on a bad way there is always one missing. So when a guest confirms none for a while, the
    /// same world goes out again, and the guest puts it together from all of these times. Each fourth time it is the
    /// newest one all the same, because only the confirmation may be late.
    /// </summary>
    private ImmutableArray<byte[]> NextState(FoundationPeerBinding peer)
    {
        long now = Link.Now();
        if (peer.StateParts.Length <= 1)
        {
            peer.StateConfirmedAt = now;
            peer.StatesUnconfirmed = 0;
        }

        if (now - peer.StateConfirmedAt < ConfirmMilliseconds || peer.StatesUnconfirmed < MostSends
                || peer.StatesUnconfirmed % MostSends == 0)
        {
            peer.StateParts = Shared();
        }

        peer.StatesUnconfirmed++;
        return peer.StateParts;
    }

    /// <summary>
    /// Gets the encoded public state of the current revision: one payload, or the parts of a large world. Every guest
    /// gets the same bytes, so it is encoded once, and only when a guest is ready to take it.
    /// </summary>
    private ImmutableArray<byte[]> Shared()
    {
        FoundationSnapshot state = HostPublication();
        if (_shared is not { } last || !ReferenceEquals(objA: last.state, objB: state))
        {
            JsonElement? world = Session?.ReadRunPublic() is { } current
                    && current.roster.Revision == state.Revision ? current.world : null;
            byte[]? single = FoundationPublicWorld.EncodeState(roster: state, world: world, own: Link.Own);
            last = (state, single is null && world is { } large
                    ? FoundationPublicWorld.Encode(roster: state, world: large, own: Link.Own)
                    : [single ?? []]);
            _shared = last;
        }

        return last.payloads;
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
