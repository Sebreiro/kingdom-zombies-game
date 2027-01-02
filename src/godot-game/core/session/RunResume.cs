using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Core.Session;

/// <summary>Opens a session from a saved run.</summary>
public static class RunResume
{
    /// <summary>
    /// Opens the saved run in a new session with its own files. The IDs and the name are those of the player who loads
    /// it, and only this player takes part. A player who had a survivor of its own in the run controls it again, when
    /// it still lives. A run that cannot be opened is refused with an <see cref="InvalidDataException"/>.
    /// </summary>
    public static FoundationSession Open(SavedRun saved, string sessionId, string playerId, string actorId,
            string label)
    {
        ArgumentNullException.ThrowIfNull(argument: saved);
        try
        {
            if (saved.Run.Campaign.Outcome.DefeatAt is not null)
            {
                throw new InvalidDataException(message: "SAVED_RUN_DEFEAT");
            }

            (RunSnapshotDocument document, string? survivor) = ResumeEdits.Apply(document: saved.Run,
                    sessionId: sessionId, playerId: playerId, actorId: actorId, label: label);
            FoundationSession session = SessionOpening.Create(documents: saved.Documents, sessionId: sessionId,
                    playerId: playerId, actorId: actorId, secret: ReplacedSecret);
            if (!session.TryRestoreRunSnapshot(data: RunSnapshotCodec.Encode(document: document),
                    error: out string? error))
            {
                throw new InvalidDataException(message: error);
            }

            TakeSurvivor(session: session, survivorId: survivor);
            session.Roster.Welcome(bindingId: Host, kind: Judge(session: session, own: survivor,
                    same: saved.Run.Participants.Any(predicate: row => IsHost(binding: row.BindingId)
                            && StringComparer.Ordinal.Equals(x: row.PlayerId, y: playerId))));
            return LastSequence(session: session) <= HighestSequence ? session
                    : throw new InvalidDataException(message: "SAVED_RUN_SEQUENCE");
        }
        catch (Exception error) when (SavedRun.IsRefusal(error: error))
        {
            throw new InvalidDataException(message: error.Message, innerException: error);
        }
    }

    /// <summary>
    /// Gets the highest number that a command of the host had, or 0 when there was none. The next command of the host
    /// needs a higher one, because every lower number counts as an old command.
    /// </summary>
    public static long LastSequence(FoundationSession session)
    {
        ArgumentNullException.ThrowIfNull(argument: session);
        lock (session.Gate)
        {
            ControlLease? lease = session.Population.FindLease(bindingId: Host);
            IEnumerable<long> numbers =
            [
                .. session.Intents.Where(predicate: row => IsHost(binding: row.Key)).Select(
                        selector: row => row.Value.intent.Sequence),
                .. session.FoodRequests.Where(predicate: row => IsHost(binding: row.Key)).Select(
                        selector: row => row.Value.sequence),
                .. session.CampRequests.Where(predicate: row => IsHost(binding: row.Key)).Select(
                        selector: row => row.Value.sequence),
                .. session.ItemActions.CaptureReceipts().Where(predicate: row => IsHost(binding: row.BindingId))
                        .Select(selector: row => row.Sequence),
                .. session.RespawnReceipts.Where(predicate: row => IsHost(binding: row.Key.binding)).Select(
                        selector: row => row.Value.Sequence),
                .. session.AttackRequests.Where(predicate: row => lease is not null
                        && row.Key == (lease.SurvivorId, lease.Generation)).Select(
                                selector: row => row.Value.sequence),
            ];
            return numbers.DefaultIfEmpty(defaultValue: 0).Max();
        }
    }

    /// <summary>
    /// Gives the host a survivor that the run remembers for its player. The survivor that the host had becomes free,
    /// and a wait for a respawn ends. Without such a survivor, or when it is dead, hostile or already the host's,
    /// nothing changes. The same is true when the run refuses the change: the host keeps what it had in the save.
    /// </summary>
    internal static void TakeSurvivor(FoundationSession session, string? survivorId)
    {
        lock (session.Gate)
        {
            RunPublication root = session.Publication;
            RunSurvivor? own = root.Population.Survivors.FirstOrDefault(predicate: row => row.EligibleForControl
                    && StringComparer.Ordinal.Equals(x: row.Id, y: survivorId));
            ControlLease? living = root.Population.FindLivingControl(bindingId: Host);
            ControlLease? retired = living ?? root.Loot.Deaths.Values.Select(selector: death => death.Lease)
                    .Where(predicate: lease => lease is not null && IsHost(binding: lease.BindingId))
                    .MaxBy(keySelector: lease => lease?.Generation);
            if (own is null || retired is null || StringComparer.Ordinal.Equals(x: living?.SurvivorId, y: own.Id))
            {
                return;
            }

            if (session.Revisions.TryPublish(participants: root.Snapshot.Participants.Select(selector: row =>
                    IsHost(binding: row.BindingId) ? row.FollowControl(survivor: own) : row),
                    population: root.Population.Release(bindingId: Host).AssignSuccessor(retired: retired,
                            successor: own),
                    succession: root.Succession.WithWaiting(waiting: root.Succession.Waiting.RemoveAll(
                            match: ticket => IsHost(binding: ticket.BindingId)))))
            {
                session.RespawnReceipts = session.RespawnReceipts.RemoveRange(keys: session.RespawnReceipts.Keys
                        .Where(predicate: key => IsHost(binding: key.binding)));
            }
        }
    }

    private const string Host = "local";

    /// <summary>Half of the numbers stay free for the commands that follow.</summary>
    private const long HighestSequence = long.MaxValue / 2;

    /// <summary>
    /// The secret of the empty run that the saved one replaces at once. Every value that follows from it is part of
    /// the saved run, so nothing of it stays.
    /// </summary>
    private const string ReplacedSecret = "resume";

    /// <summary>
    /// Says whether the player who loads the run is back with a survivor of its own: the host of the save with its
    /// living one, or another player with the one that the run remembers. Everybody else got one from the run.
    /// </summary>
    private static EntryKind Judge(FoundationSession session, string? own, bool same)
    {
        string? living = session.Population.FindLivingControl(bindingId: Host)?.SurvivorId;
        return living is not null && (same || StringComparer.Ordinal.Equals(x: living, y: own)) ? EntryKind.Returned
                : EntryKind.Assigned;
    }

    private static bool IsHost(string binding)
    {
        return StringComparer.Ordinal.Equals(x: binding, y: Host);
    }
}
