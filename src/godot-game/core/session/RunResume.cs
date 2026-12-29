using System;
using System.IO;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Core.Session;

/// <summary>Opens a session from a saved run.</summary>
public static class RunResume
{
    /// <summary>
    /// Opens the saved run in a new session with its own files. The IDs and the name are those of the player who loads
    /// it. A run that cannot be opened is refused with an <see cref="InvalidDataException"/>.
    /// </summary>
    public static FoundationSession Open(SavedRun saved, string sessionId, string playerId, string actorId,
            string label)
    {
        ArgumentNullException.ThrowIfNull(argument: saved);
        RunSnapshotDocument document = ResumeEdits.Apply(document: saved.Run, sessionId: sessionId,
                playerId: playerId, actorId: actorId, label: label);
        FoundationSession session = SessionOpening.Create(documents: saved.Documents, sessionId: sessionId,
                playerId: playerId, actorId: actorId, secret: ReplacedSecret);
        if (!session.TryRestoreRunSnapshot(data: RunSnapshotCodec.Encode(document: document),
                error: out string? error))
        {
            throw new InvalidDataException(message: error);
        }

        return session;
    }

    /// <summary>
    /// The secret of the empty run that the saved one replaces at once. Every value that follows from it is part of
    /// the saved run, so nothing of it stays.
    /// </summary>
    private const string ReplacedSecret = "resume";
}
