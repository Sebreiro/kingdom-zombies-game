using System;
using System.Linq;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Turns the document of a saved run into the one of a new session: the session and the host get new names in every
/// place. It changes only rows, so the strict checks of a restore judge the result.
/// </summary>
internal static class ResumeEdits
{
    internal static RunSnapshotDocument Apply(RunSnapshotDocument document, string sessionId, string playerId,
            string actorId, string label)
    {
        return document with
        {
            SessionId = sessionId,
            Participants = [.. document.Participants.Select(selector: row => IsHost(binding: row.BindingId)
                    ? row with { PlayerId = playerId, ActorId = actorId, Label = label } : row)],
            Population = document.Population with
            {
                Leases = [.. document.Population.Leases.Select(selector: row => Rename(row: row,
                        sessionId: sessionId, playerId: playerId))],
            },
            Loot = document.Loot with
            {
                Deaths = [.. document.Loot.Deaths.Select(selector: row => row.Lease is { } lease
                        ? row with { Lease = Rename(row: lease, sessionId: sessionId, playerId: playerId) } : row)],
            },
        };
    }

    private static bool IsHost(string binding)
    {
        return StringComparer.Ordinal.Equals(x: binding, y: "local");
    }

    private static SnapshotLeaseData Rename(SnapshotLeaseData row, string sessionId, string playerId)
    {
        return row with
        {
            SessionId = sessionId,
            PlayerId = IsHost(binding: row.BindingId) ? playerId : row.PlayerId,
        };
    }
}
