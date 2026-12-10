using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Foundation.Session;

/// <summary>Reads and dispatches the host's run state on behalf of one bound sender.</summary>
internal sealed class FoundationRunAccess
{
    internal FoundationRunAccess(FoundationCoordinator owner)
    {
        _owner = owner;
    }

    internal (string survivorId, long generation, long deathGeneration)? ReadBoundRunControl(int sender)
    {
        return RunIdentity(sender: sender) is { } identity ? Session?.ReadRunControl(identity: identity) : null;
    }

    internal (FoundationSnapshot roster, JsonElement world)? ReadRunPublic()
    {
        return Session?.ReadRunPublic();
    }

    internal (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
            ImmutableArray<JsonElement> rows)> views)? ReadBoundRunViews(int sender, long? ownGrid = null,
                    long? externalGrid = null, ImmutableArray<long> ownWindows = default,
                    ImmutableArray<long> externalWindows = default, int nearbyPage = 1,
                    (long token, int page) externalPage = default)
    {
        return RunIdentity(sender: sender) is { } identity ? Session?.ReadRunViews(identity: identity,
                ownGrid: ownGrid, externalGrid: externalGrid, ownWindows: ownWindows,
                externalWindows: externalWindows, nearbyPage: nearbyPage, externalPage: externalPage) : null;
    }

    internal (string status, bool replayed, long revision) DispatchBoundRunAction(int sender,
            (string survivor, long epoch, long sequence) key, string kind, JsonElement request)
    {
        FoundationSession? session = Session;
        if (session is null || RunIdentity(sender: sender) is not { } identity)
        {
            return ("AccessLost", false, session?.Snapshot.Revision ?? -1);
        }

        if (kind is "respawn")
        {
            (string status, bool replayed) result = DispatchBoundRunRespawns(
                    requests: [(sender, key.epoch, key.sequence)])[0];
            return (result.status, result.replayed, session.Snapshot.Revision);
        }

        return session.DispatchRunAction(identity: identity, key: key, kind: kind, request: request);
    }

    internal ImmutableArray<(string status, bool replayed)> DispatchBoundRunRespawns(
            ImmutableArray<(int sender, long epoch, long sequence)> requests)
    {
        if (Session is not { } session)
        {
            return [.. requests.Select(selector: _ => ("AccessLost", false))];
        }

        return session.DispatchRunRespawns(session: session.Snapshot.SessionId,
                requests: [.. requests.Select(selector: row =>
                {
                    (string session, string binding, string player)? identity = RunIdentity(sender: row.sender);
                    return (identity?.binding ?? "", identity?.player ?? "", row.epoch, row.sequence);
                })]);
    }

    internal (string session, string binding, string player)? RunIdentity(int sender)
    {
        if (!Active || Session is not { } session)
        {
            return null;
        }

        if (sender == 0)
        {
            return (session.Snapshot.SessionId, BindingId, PlayerId);
        }

        return Link.CurrentReadyPeer(sender: sender) is { } peer
                ? (session.Snapshot.SessionId, peer.BindingId, peer.PlayerId) : null;
    }

    internal bool CurrentExternalToken(int sender, long token)
    {
        return RunIdentity(sender: sender) is { } identity
                && Session?.ReadRunViewFence(identity: identity, looseItemsOnly: true) is { epoch: > 0 } fence
                && fence.token == token;
    }

    private readonly FoundationCoordinator _owner;
    private FoundationSession? Session => _owner.Session;
    private bool Active => _owner.Active;
    private string PlayerId => _owner.PlayerId;
    private string BindingId => _owner.BindingId;
    private FoundationPeerLink Link => _owner.Link;
}
