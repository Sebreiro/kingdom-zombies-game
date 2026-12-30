using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Moves the run, its saves and the way out on by one frame, in this order. An error of the world or of a session that
/// closes takes neither the saves nor the way out their turn, so a player can always leave and the last good state can
/// still be saved. It knows no engine.
/// </summary>
internal sealed class RunTurn
{
    /// <summary>
    /// <paramref name="lost"/> runs in each frame in which the run of this player is lost. Nothing of it is left to
    /// go on with.
    /// </summary>
    internal RunTurn(FoundationRuntimeState runtime, SaveService saves, RunExit exit, Action? lost = null)
    {
        _lost = lost;
        _runtime = runtime;
        _saves = saves;
        _exit = exit;
    }

    /// <summary>
    /// Goes on by one frame. The world goes on while the exit save is written. A run that was lost in this frame ends
    /// the way out before the saves drop what still waits, and a file that is complete in this frame closes the run in
    /// this frame. <paramref name="saved"/> runs right after the saves moved on. <paramref name="closing"/> is the
    /// session before the present one, which may still say goodbye.
    /// </summary>
    internal void Step(FoundationCoordinator? coordinator, FoundationCoordinator? closing, OpenRun? run, long elapsed,
            Action? saved = null)
    {
        _saves.Watch(session: coordinator?.Session, run: run);
        if (coordinator is not null)
        {
            _runtime.Guard(session: coordinator, step: () => coordinator.Update(elapsedMilliseconds: elapsed));
        }

        if (coordinator is { Finished: true } or { Session.Ended: true })
        {
            _exit.Defeat();
        }

        if (coordinator is { Session.Ended: true })
        {
            _lost?.Invoke();
        }

        _saves.Step(session: coordinator?.Session, run: run);
        saved?.Invoke();
        _runtime.TickRetired(closing: closing);
        _exit.Step();
    }

    /// <summary>
    /// Passes on the errors that the sessions had in this frame. A session that fails once mostly fails in every
    /// frame, so each error of a session comes out only once, or the log would fill the disk.
    /// </summary>
    internal void Raise()
    {
        ErrorGroup.Throw(errors: [.. _runtime.TakeErrors().Where(predicate: row => Fresh(session: row.session,
                error: row.error)).Select(selector: row => row.error)]);
    }

    /// <summary>The most errors that one run tells. An error with a changing number in it would never end.</summary>
    private const int MostErrors = 16;

    /// <summary>The errors that each session has told.</summary>
    private readonly ConditionalWeakTable<FoundationCoordinator, HashSet<string>> _told = [];
    private readonly FoundationRuntimeState _runtime;
    private readonly SaveService _saves;
    private readonly RunExit _exit;
    private readonly Action? _lost;

    private bool Fresh(FoundationCoordinator session, Exception error)
    {
        HashSet<string> told = _told.GetValue(key: session, createValueCallback: _ => new HashSet<string>(
                comparer: StringComparer.Ordinal));
        return told.Count < MostErrors && told.Add(item: ErrorGroup.Key(error: error));
    }
}
