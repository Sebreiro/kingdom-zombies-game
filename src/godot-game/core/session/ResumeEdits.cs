using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Turns the document of a saved run into the one of a new session. The session and the host get new names in every
/// place, the guests are gone, and the host does nothing yet: it stands still and has no window open. The run keeps in
/// mind which survivor each player had. It changes only rows, so the strict checks of a restore judge the result.
/// </summary>
internal static class ResumeEdits
{
    /// <summary>
    /// Gives the edited document. The survivor is the one that the run remembers for the player who loads it. It is
    /// null for the host of the save, who keeps exactly what the save has.
    /// </summary>
    internal static (RunSnapshotDocument document, string? survivor) Apply(RunSnapshotDocument document,
            string sessionId, string playerId, string actorId, string label)
    {
        (SessionLinks links, string? survivor) = Remember(document: document, playerId: playerId);
        RunSnapshotDocument edited = OnlyHost(document: document) with
        {
            SessionId = sessionId,
            Links = links.Capture(),
            Participants = [.. document.Participants.Where(predicate: row => IsHost(binding: row.BindingId)).Select(
                    selector: row => row with { PlayerId = playerId, ActorId = actorId, Label = label })],
            Population = document.Population with
            {
                Leases = [.. document.Population.Leases.Where(predicate: row => IsHost(binding: row.BindingId))
                        .Select(selector: row => Rename(row: row, sessionId: sessionId, playerId: playerId))],
            },
            Loot = document.Loot with
            {
                Deaths = [.. document.Loot.Deaths.Select(selector: row => row.Lease is { } lease
                        ? row with { Lease = Rename(row: lease, sessionId: sessionId, playerId: playerId) } : row)],
            },
        };
        return (edited, survivor);
    }

    private static bool IsHost(string binding)
    {
        return StringComparer.Ordinal.Equals(x: binding, y: "local");
    }

    /// <summary>
    /// Adds the survivors of the guests, and the one of the old host when another player loads the run. A guest that
    /// was still loading controlled nobody yet, so what the run knew of it stays. The new host takes part itself, so
    /// it needs no entry.
    /// </summary>
    private static (SessionLinks links, string? survivor) Remember(RunSnapshotDocument document, string playerId)
    {
        SnapshotParticipantData? host = document.Participants.FirstOrDefault(predicate: row =>
                IsHost(binding: row.BindingId));
        bool same = StringComparer.Ordinal.Equals(x: host?.PlayerId, y: playerId);
        IEnumerable<SnapshotParticipantData> players = document.Participants.Where(predicate: row =>
                row.Ready && !IsHost(binding: row.BindingId)).OrderBy(keySelector: row => row.Slot);
        SessionLinks links = (host is null || same ? players : players.Append(element: host)).Aggregate(
                seed: SessionLinks.Restore(rows: document.Links), func: (known, row) =>
                        LastSurvivor(document: document, binding: row.BindingId) is { } survivor
                                ? known.With(player: row.PlayerId, survivor: survivor) : known);
        return (links.Without(player: playerId), same ? null : links.Find(player: playerId));
    }

    /// <summary>Gets the survivor that a player controls, or the last one that died under its control.</summary>
    private static string? LastSurvivor(RunSnapshotDocument document, string binding)
    {
        SnapshotLeaseData? living = document.Population.Leases.FirstOrDefault(predicate: row =>
                StringComparer.Ordinal.Equals(x: row.BindingId, y: binding));
        return (living ?? document.Loot.Deaths.Select(selector: row => row.Lease).Where(predicate: row =>
                StringComparer.Ordinal.Equals(x: row?.BindingId, y: binding)).MaxBy(
                        keySelector: row => row?.Generation))?.SurvivorId;
    }

    /// <summary>Keeps only what the host asked for. It holds no key any more, and no window is open.</summary>
    private static RunSnapshotDocument OnlyHost(RunSnapshotDocument document)
    {
        return document with
        {
            Succession = document.Succession with
            {
                Waiting = [.. document.Succession.Waiting.Where(predicate: row => IsHost(binding: row.BindingId))],
            },
            Intents = [.. document.Intents.Where(predicate: row => IsHost(binding: row.BindingId)).Select(
                    selector: row => row with { Direction = 0, Sprint = false, Look = 0 })],
            FoodReceipts = [.. document.FoodReceipts.Where(predicate: row => IsHost(binding: row.BindingId))],
            CampReceipts = [.. document.CampReceipts.Where(predicate: row => IsHost(binding: row.BindingId))],
            RespawnReceipts = [.. document.RespawnReceipts.Where(predicate: row => IsHost(binding: row.BindingId))],
            ItemReceipts = [.. document.ItemReceipts.Where(predicate: row => IsHost(binding: row.BindingId)).Select(
                    selector: row => row with { Selection = null, SelectionLost = false, StashEffect = null })],
        };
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
