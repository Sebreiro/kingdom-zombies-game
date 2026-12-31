using System;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Saves;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// The one way out of a run: it saves first, waits for the end of this very save, closes the session and then brings
/// the player to the target. A save that failed closes nothing, the player decides. It knows no session, no engine and
/// no clock.
/// </summary>
internal sealed class RunExit
{
    /// <summary>Takes the four steps of the way out.</summary>
    /// <param name="save">Asks for the exit save. Its receiver gets the one result of this save.</param>
    /// <param name="close">Closes the session, so the goodbye goes to the others.</param>
    /// <param name="closed">Tells whether nothing closes any more.</param>
    /// <param name="arrive">Opens what the player wanted.</param>
    internal RunExit(Func<Action<SaveReason?>, SaveAnswer> save, Action close, Func<bool> closed,
            Action<ExitTarget> arrive)
    {
        _save = save;
        _close = close;
        _closed = closed;
        _arrive = arrive;
    }

    /// <summary>Gets how far the way out is. After the arrival it stays done until somebody leaves again.</summary>
    internal ExitState State { get; private set; }

    /// <summary>Gets where the player goes.</summary>
    internal ExitTarget Target { get; private set; }

    /// <summary>Gets why the last exit save failed, or none.</summary>
    internal SaveReason Reason { get; private set; }

    /// <summary>
    /// Gets whether no click and no key may reach anything. On the way to a new run or to the Load screen the start
    /// menu shows for a moment, and some of its buttons lie where those of the defeat were. A game that ends takes
    /// nothing until its end.
    /// </summary>
    internal bool HoldsInput => State switch
    {
        ExitState.Saving => true,
        ExitState.Leaving => Target is not ExitTarget.Menu,
        ExitState.Done => Target is ExitTarget.Quit,
        _ => false,
    };

    /// <summary>
    /// Gets whether a press of the mouse still belongs to the button that ended the run. The main menu shows at once
    /// and its Quit can lie where that button was, so the second press of a double click may reach nothing there. The
    /// first press that is no second one ends this.
    /// </summary>
    internal bool IsOldClick(bool second)
    {
        _clicked &= second;
        return _clicked;
    }

    /// <summary>
    /// Links a way out to the saves. Without a session or without an own run there is nothing to save.
    /// </summary>
    internal static Func<Action<SaveReason?>, SaveAnswer> Through(SaveService saves, Func<FoundationSession?> session,
            Func<OpenRun?> run)
    {
        return ended => session() is { } open && run() is { } present
                ? saves.Save(session: open, run: present, kind: SaveKind.Exit, ended: ended) : SaveAnswer.Refused;
    }

    /// <summary>
    /// Says whether the way out may arrive. Every session is closed, and the end of the game also waits for a save that
    /// is still being written, whoever asked for it. Every other target lets it go on behind the next screen.
    /// </summary>
    internal static bool Ended(bool settled, ExitTarget? target, bool saving)
    {
        return settled && (target is not ExitTarget.Quit || !saving);
    }

    /// <summary>
    /// Leaves the run. A second request while one is on its way changes nothing, with one exception: a player who ends
    /// the game while the run is saved or its session closes needs no other save, so the game ends after it. The three
    /// choices after a failed save keep their target. <paramref name="saves"/> is false for a guest and after a defeat:
    /// both leave at once.
    /// </summary>
    internal void Ask(ExitTarget target, bool saves)
    {
        if (State is not (ExitState.Idle or ExitState.Done))
        {
            Target = State is not ExitState.Failed && target is ExitTarget.Quit ? target : Target;
            return;
        }

        Target = target;
        Reason = SaveReason.None;
        if (saves)
        {
            Save();
        }
        else
        {
            Leave();
        }
    }

    /// <summary>Tries a save that failed once more.</summary>
    internal void Retry()
    {
        if (State is ExitState.Failed)
        {
            Save();
        }
    }

    /// <summary>Goes on with the run after a save that failed.</summary>
    internal void Stay()
    {
        if (State is ExitState.Failed)
        {
            State = ExitState.Idle;
        }
    }

    /// <summary>Leaves after a save that failed, to where the player wanted to go.</summary>
    internal void LeaveUnsaved()
    {
        if (State is ExitState.Failed)
        {
            Leave();
        }
    }

    /// <summary>
    /// Ends the way out because the run was lost or ended by itself. A save that is being written goes on to its end,
    /// but nobody waits for it any more. A session that closes already goes on closing.
    /// </summary>
    internal void Defeat()
    {
        if (State is ExitState.Saving or ExitState.Failed)
        {
            State = ExitState.Idle;
        }
    }

    /// <summary>
    /// Runs once per frame, after the saves moved on. It acts on the result that came in this frame, so nothing closes
    /// a session while the saves give out their results.
    /// </summary>
    internal void Step()
    {
        if (State is ExitState.Saving && _ended)
        {
            switch (_result)
            {
                case SaveReason.None:
                    Leave();
                    break;
                case null:
                    Defeat();
                    break;
                case { } reason:
                    Reason = reason;
                    State = ExitState.Failed;
                    break;
            }
        }

        if (State is ExitState.Leaving && _closed())
        {
            Arrive();
        }
    }

    private readonly Func<Action<SaveReason?>, SaveAnswer> _save;
    private readonly Action _close;
    private readonly Func<bool> _closed;
    private readonly Action<ExitTarget> _arrive;

    /// <summary>The number of the present save. The result of every other one is old.</summary>
    private long _ask;

    /// <summary>Whether the present save ended, and how.</summary>
    private bool _ended;
    private SaveReason? _result;

    /// <summary>Whether the last press of the mouse was the one that led to the main menu.</summary>
    private bool _clicked;

    /// <summary>
    /// Asks for one save with a receiver of its own. A run that cannot be saved has nothing to lose, so it closes.
    /// </summary>
    private void Save()
    {
        State = ExitState.Saving;
        _ended = false;
        long ask = ++_ask;
        SaveAnswer answer = _save(arg: reason =>
        {
            if (ask == _ask && State is ExitState.Saving)
            {
                (_ended, _result) = (true, reason);
            }
        });
        if (answer is SaveAnswer.Refused)
        {
            Leave();
        }
    }

    /// <summary>Closes the session. The main menu shows at once, every other target waits for the goodbye.</summary>
    private void Leave()
    {
        State = ExitState.Leaving;
        _close();
        if (Target is ExitTarget.Menu)
        {
            Arrive();
        }
    }

    private void Arrive()
    {
        State = ExitState.Done;
        _clicked = Target is ExitTarget.Menu;
        _arrive(obj: Target);
    }
}
