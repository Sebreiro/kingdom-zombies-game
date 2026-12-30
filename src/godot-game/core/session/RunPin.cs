using System;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Snapshot;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Holds one moment of a run for a save. Taking it is fast and belongs to the thread that steps the run. Building the
/// save is slow and needs nothing of the session, so a worker does it while the run goes on.
/// </summary>
public sealed class RunPin
{
    /// <summary>Gets the day of the moment.</summary>
    public int Day { get; }

    /// <summary>Gets whether it is night.</summary>
    public bool Night { get; }

    /// <summary>Gets how long the run was played, in milliseconds.</summary>
    public long Elapsed { get; }

    /// <summary>Gets whether the run is won.</summary>
    public bool Victory { get; }

    /// <summary>Gets the day and the phase of a run, or null when the session is closed.</summary>
    public static (int day, bool night)? Look(FoundationSession session)
    {
        ArgumentNullException.ThrowIfNull(argument: session);
        lock (session.Gate)
        {
            CampClockState clock = session.Publication.Camp.Clock;
            return session.Active ? (clock.Day, clock.Night) : null;
        }
    }

    /// <summary>
    /// Takes the present moment of a run, or null when the session is closed or the run is lost. Nothing else keeps a
    /// lost run out of the saves.
    /// </summary>
    public static RunPin? Take(FoundationSession session)
    {
        ArgumentNullException.ThrowIfNull(argument: session);
        lock (session.Gate)
        {
            return session.Active && !session.Ended ? new RunPin(documents: session.Documents,
                    root: session.Publication, run: session.Persistence.Pin()) : null;
        }
    }

    /// <summary>Builds the content of a save from the moment. It works on any thread and as often as wanted.</summary>
    public SavedRun Build(RunSettings settings)
    {
        return new SavedRun(documents: _documents, settings: settings, run: _run());
    }

    private readonly RunDocuments _documents;
    private readonly Func<RunSnapshotDocument> _run;

    private RunPin(RunDocuments documents, RunPublication root, Func<RunSnapshotDocument> run)
    {
        Day = root.Camp.Clock.Day;
        Night = root.Camp.Clock.Night;
        Elapsed = root.ElapsedMilliseconds;
        Victory = root.Campaign.Outcome.VictoryAt is not null;
        _documents = documents;
        _run = run;
    }
}
