using System;
using KingdomZombies.Core.Saves;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Carries out what the Load screen asks for. Every visit has a number, and an answer that belongs to an older visit
/// or to a closed screen is dropped.
/// </summary>
internal sealed class LoadVisit
{
    /// <summary><paramref name="load"/> loads a save, alone or as a host. <paramref name="back"/> leaves.</summary>
    internal LoadVisit(LoadModel model, SaveService saves, Action<SaveEntry, bool> load, Action back)
    {
        Model = model;
        _saves = saves;
        _load = load;
        _back = back;
    }

    internal LoadModel Model { get; }

    /// <summary>Gets whether the screen shows.</summary>
    internal bool Shown { get; private set; }

    /// <summary>Shows the screen and reads the list of the saves again.</summary>
    internal void Open(long now)
    {
        Shown = true;
        _number++;
        Model.Open(now: now);
        _saves.List(done: Answer<RunListing>(take: Model.Take));
    }

    internal void Close()
    {
        Shown = false;
        _number++;
    }

    /// <summary>Does what a key or a click asked for.</summary>
    internal void Do(LoadAction action)
    {
        switch (action)
        {
            case LoadAction.Solo or LoadAction.Hosted when Model.Save is { } save:
                _load(arg1: save, arg2: action is LoadAction.Hosted);
                break;
            case LoadAction.DeleteSave when Model.Save is { } save:
                _saves.Delete(entry: save, done: Answer<SaveReason>(take: reason => Model.Deleted(entry: save,
                        reason: reason)));
                break;
            case LoadAction.DeleteRun when Model.Run is { } run:
                _saves.DeleteRun(runId: run.RunId, done: Answer<SaveReason>(take: reason => Dropped(
                        runId: run.RunId, reason: reason)));
                break;
            case LoadAction.Back:
                _back();
                break;
        }
    }

    /// <summary>
    /// Reads a save. The run comes only while the visit of now goes on, and a failure shows on the screen.
    /// </summary>
    internal void Read(SaveEntry entry, Action<SavedRun> start)
    {
        Action<(SavedRun? run, SaveReason reason)> answer = Answer<(SavedRun? run, SaveReason reason)>(take: result =>
        {
            if (result.run is { } run)
            {
                start(obj: run);
            }
            else
            {
                Model.Refuse(reason: result.reason);
            }
        });
        _saves.Load(entry: entry, done: (run, reason, _) => answer(obj: (run, reason)));
    }

    private readonly SaveService _saves;
    private readonly Action<SaveEntry, bool> _load;
    private readonly Action _back;
    private long _number;

    /// <summary>Ends the delete of a run. After a failure a new list shows what is left of it.</summary>
    private void Dropped(string runId, SaveReason reason)
    {
        Model.Deleted(runId: runId, reason: reason);
        if (reason is not (SaveReason.None or SaveReason.Gone))
        {
            _saves.List(done: Answer<RunListing>(take: Model.Take));
        }
    }

    /// <summary>Passes an answer on only while the visit of now goes on.</summary>
    private Action<T> Answer<T>(Action<T> take)
    {
        long number = _number;
        return value =>
        {
            if (number == _number)
            {
                take(obj: value);
            }
        };
    }
}
