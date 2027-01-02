using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Foundation.Saves;

/// <summary>
/// Does all disk work of the saves on one worker, one job after the other, while the run goes on. Every call comes from
/// the main thread, and every answer comes from <see cref="Step"/>. The worker gets only values that never change.
/// </summary>
internal sealed class SaveService
{
    /// <summary>
    /// Uses the store for all jobs. <paramref name="run"/> lets a worker do one job, <paramref name="log"/> gets the
    /// texts that no player sees.
    /// </summary>
    internal SaveService(SaveStore store, string release, Func<long> unixSeconds, Action<Action>? run = null,
            Action<string>? log = null)
    {
        _store = store;
        _release = release;
        _unixSeconds = unixSeconds;
        _run = run ?? (job => _ = Task.Run(action: job));
        _log = log;
    }

    /// <summary>Gets whether a save runs or waits.</summary>
    internal bool Saving => _saving || _dawn is not null || _exit is not null;

    /// <summary>Gets what happens now to the present run: the save that runs, else the last one that ended.</summary>
    internal SaveReport Report { get; private set; } = new();

    /// <summary>Gets the save of the present run that ended in this <see cref="Step"/>, or null.</summary>
    internal SaveReport? Ended { get; private set; }

    /// <summary>
    /// Saves the present moment of a run. After <see cref="SaveAnswer.Started"/> or <see cref="SaveAnswer.Waiting"/>
    /// <paramref name="ended"/> is called once: with none when the file is complete, with the reason when the save
    /// failed, and with null when no file was made because the run ended first or a newer moment took its place.
    /// </summary>
    internal SaveAnswer Save(FoundationSession session, OpenRun run, SaveKind kind,
            Action<SaveReason?>? ended = null)
    {
        if (RunPin.Take(session: session) is not { } pin)
        {
            return SaveAnswer.Refused;
        }

        Follow(runId: run.RunId);
        if (!Saving)
        {
            Write(pin: pin, run: run, kind: kind, savedAt: _unixSeconds(), ended: ended);
            return SaveAnswer.Started;
        }

        switch (kind)
        {
            case SaveKind.Manual:
                return SaveAnswer.Busy;
            case SaveKind.Dawn:
                Decline(ended: _dawn?.ended);
                _dawn = (pin, run, _unixSeconds(), ended);
                return SaveAnswer.Waiting;
            case SaveKind.Exit:
                Decline(ended: _exit?.ended);
                _exit = (session, run, ended);
                return SaveAnswer.Waiting;
            default:
                throw new ArgumentOutOfRangeException(paramName: nameof(kind));
        }
    }

    /// <summary>
    /// Runs once per frame before the run moves on. It keeps the day of a run that has just opened, so a dawn in the
    /// very first step after a load has its autosave too.
    /// </summary>
    internal void Watch(FoundationSession? session, OpenRun? run)
    {
        if (!ReferenceEquals(objA: session, objB: _seen) && session is not null && run is not null
                && RunPin.Look(session: session) is { } look)
        {
            (_seen, _day) = (session, look.day);
        }
    }

    /// <summary>
    /// Runs once per frame after the run moved on. It saves a run that reached a new day, gives out the results of the
    /// worker and then starts the next save that waits.
    /// </summary>
    internal void Step(FoundationSession? session, OpenRun? run)
    {
        Ended = null;
        Follow(runId: session is null ? null : run?.RunId);
        SaveAtDawn(session: session, run: run);
        for (int count = _results.Count; count > 0 && _results.TryDequeue(result: out Action? result); count--)
        {
            result();
        }

        if (!_saving)
        {
            StartWaiting();
        }

        StartJob();
    }

    /// <summary>Reads the whole save folder.</summary>
    internal void List(Action<RunListing> done)
    {
        Ask(work: _store.List, refuse: _ => new RunListing { Runs = [], Reason = SaveReason.Read }, done: done);
    }

    /// <summary>
    /// Reads the run of a save. The last value of the answer is the error of a wrong rule file in the save, or null.
    /// </summary>
    internal void Load(SaveEntry entry, Action<SavedRun?, SaveReason, InvalidDataException?> done)
    {
        Ask<(SavedRun? run, SaveReason reason, InvalidDataException? fault)>(
                work: () => (_store.Read(entry: entry), SaveReason.None, null),
                refuse: error => (null, ReasonOf(error: error, other: SaveReason.Read),
                        error.InnerException as InvalidDataException),
                done: result =>
                {
                    _loaded = result.run is null ? _loaded : entry;
                    done(arg1: result.run, arg2: result.reason, arg3: result.fault);
                });
    }

    /// <summary>Deletes one save.</summary>
    internal void Delete(SaveEntry entry, Action<SaveReason> done)
    {
        Ask(work: () => _store.Delete(entry: entry), refuse: _ => SaveReason.Delete, done: done);
    }

    /// <summary>Deletes every save of a run.</summary>
    internal void DeleteRun(string runId, Action<SaveReason> done)
    {
        Ask(work: () => _store.DeleteRun(runId: runId), refuse: _ => SaveReason.Delete, done: done);
    }

    private readonly SaveStore _store;
    private readonly string _release;
    private readonly Func<long> _unixSeconds;
    private readonly Action<Action> _run;
    private readonly Action<string>? _log;
    private readonly Queue<Func<Action>> _jobs = [];

    /// <summary>What the worker found out. It is the only thing that both threads use.</summary>
    private readonly ConcurrentQueue<Action> _results = [];

    /// <summary>The dawn whose moment is taken and whose file is not written yet.</summary>
    private (RunPin pin, OpenRun run, long savedAt, Action<SaveReason?>? ended)? _dawn;

    /// <summary>The exit save that takes its moment when it is its turn.</summary>
    private (FoundationSession session, OpenRun run, Action<SaveReason?>? ended)? _exit;
    private bool _working;
    private bool _saving;

    /// <summary>The run whose saves the report shows.</summary>
    private string? _runId;

    /// <summary>The last save that was loaded. It is the last good save of its run until it saves again.</summary>
    private SaveEntry? _loaded;

    /// <summary>The session whose day was seen last, and that day.</summary>
    private FoundationSession? _seen;
    private int _day;

    private static SaveReason ReasonOf(Exception error, SaveReason other)
    {
        return error switch
        {
            SaveException { Reason: not SaveReason.None } known => known.Reason,
            UnauthorizedAccessException when other is SaveReason.Write => SaveReason.Access,
            _ => other,
        };
    }

    /// <summary>
    /// Shows the saves of this run from now on. A new run has none yet. A loaded one has the save that it came from.
    /// </summary>
    private void Follow(string? runId)
    {
        if (!StringComparer.Ordinal.Equals(x: _runId, y: runId))
        {
            _runId = runId;
            Report = new SaveReport
            {
                Number = Report.Number,
                Last = StringComparer.Ordinal.Equals(x: _loaded?.RunId, y: runId) ? _loaded : null,
            };
        }
    }

    /// <summary>
    /// Saves a run whose day is higher than at the last look, with the state after everything of that dawn. The first
    /// look at a new or loaded run is only kept, see <see cref="Watch"/>. A guest has no run of its own.
    /// </summary>
    private void SaveAtDawn(FoundationSession? session, OpenRun? run)
    {
        if (session is null || run is null || RunPin.Look(session: session) is not { } look)
        {
            _seen = null;
            return;
        }

        bool dawned = ReferenceEquals(objA: session, objB: _seen) && look.day > _day;
        (_seen, _day) = (session, look.day);
        if (dawned && session.Documents.Session.SavesAtDawn)
        {
            _ = Save(session: session, run: run, kind: SaveKind.Dawn);
        }
    }

    /// <summary>Tells who waits that no file was made, in the next step.</summary>
    private void Decline(Action<SaveReason?>? ended)
    {
        if (ended is not null)
        {
            _results.Enqueue(item: () => ended(obj: null));
        }
    }

    /// <summary>
    /// Starts the save whose turn it is: the exit save with the newest moment, else the dawn. After an exit save that
    /// failed the dawn goes first, so its moment is not lost.
    /// </summary>
    private void StartWaiting()
    {
        bool dawnFirst = _dawn is not null && Ended is { Kind: SaveKind.Exit, Stage: SaveStage.Failed };
        if (!dawnFirst && _exit is { } exit)
        {
            _exit = null;
            if (RunPin.Take(session: exit.session) is { } pin)
            {
                Write(pin: pin, run: exit.run, kind: SaveKind.Exit, savedAt: _unixSeconds(), ended: exit.ended);
                return;
            }

            exit.ended?.Invoke(obj: null);
        }

        if (!_saving && _dawn is { } dawn)
        {
            _dawn = null;
            Write(pin: dawn.pin, run: dawn.run, kind: SaveKind.Dawn, savedAt: dawn.savedAt, ended: dawn.ended);
        }
    }

    private void Write(RunPin pin, OpenRun run, SaveKind kind, long savedAt, Action<SaveReason?>? ended)
    {
        var facts = new SaveHeader
        {
            Release = _release,
            RunId = run.RunId,
            RunName = run.Name,
            Kind = kind,
            Day = pin.Day,
            Night = pin.Night,
            Elapsed = pin.Elapsed,
            Victory = pin.Victory,
            SavedAt = savedAt,
        };
        _saving = true;
        if (StringComparer.Ordinal.Equals(x: _runId, y: run.RunId))
        {
            Report = Report with { Kind = kind, Stage = SaveStage.Saving, Reason = SaveReason.None };
        }

        Ask<(SaveEntry? entry, SaveReason reason, string? fault)>(
                work: () =>
                {
                    SaveEntry entry = _store.Write(header: facts, run: pin.Build(settings: run.Settings));
                    return (entry, SaveReason.None, _store.RetentionFault);
                },
                refuse: error => (null, ReasonOf(error: error, other: SaveReason.Write), null),
                done: result => Finish(run: run, kind: kind, result: result, ended: ended));
    }

    /// <summary>Takes the result of a save and tells it to who asked, also when another run is open by now.</summary>
    private void Finish(OpenRun run, SaveKind kind, (SaveEntry? entry, SaveReason reason, string? fault) result,
            Action<SaveReason?>? ended)
    {
        _saving = false;
        if (result.fault is not null)
        {
            _log?.Invoke(obj: result.fault);
        }

        if (StringComparer.Ordinal.Equals(x: _runId, y: run.RunId))
        {
            Report = Report with
            {
                Kind = kind,
                Stage = result.entry is null ? SaveStage.Failed : SaveStage.Done,
                Reason = result.reason,
                Number = Report.Number + 1,
                Last = result.entry ?? Report.Last,
            };
            Ended = Report;
        }

        if (kind is SaveKind.Exit && result.entry is not null && _dawn is { } dawn
                && StringComparer.Ordinal.Equals(x: dawn.run.RunId, y: run.RunId))
        {
            _dawn = null;
            dawn.ended?.Invoke(obj: null);
        }

        ended?.Invoke(obj: result.reason);
    }

    /// <summary>
    /// Puts a job at the end of the queue. Whatever goes wrong in it becomes a result, or the save would never end.
    /// </summary>
    private void Ask<T>(Func<T> work, Func<Exception, T> refuse, Action<T> done)
    {
        _jobs.Enqueue(item: () =>
        {
            T result;
            string? fault = null;
            try
            {
                result = work();
            }
            catch (Exception error)
            {
                result = refuse(arg: error);
                fault = error.Message;
            }

            return () =>
            {
                _working = false;
                if (fault is not null)
                {
                    _log?.Invoke(obj: fault);
                }

                done(obj: result);
            };
        });
        StartJob();
    }

    private void StartJob()
    {
        if (!_working && _jobs.TryDequeue(result: out Func<Action>? job))
        {
            _working = true;
            _run(obj: () => _results.Enqueue(item: job()));
        }
    }
}
