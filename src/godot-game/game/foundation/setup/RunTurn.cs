using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using KingdomZombies.Foundation.Saves;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Moves the run, its saves and the way out on by one frame, in this order. An error of the world takes neither the
/// saves nor the way out their turn, so a player can always leave and the last good state can still be saved. It knows
/// no engine.
/// </summary>
internal sealed class RunTurn
{
    internal RunTurn(FoundationRuntimeState runtime, SaveService saves, RunExit exit)
    {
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
        try
        {
            coordinator?.Update(elapsedMilliseconds: elapsed);
        }
        catch (Exception error)
        {
            Keep(coordinator: coordinator, error: error);
        }

        if (coordinator is { Finished: true } or { Session.Ended: true })
        {
            _exit.Defeat();
        }

        _saves.Step(session: coordinator?.Session, run: run);
        saved?.Invoke();
        closing?.Update(elapsedMilliseconds: 0);
        _runtime.TickRetired();
        _exit.Step();
    }

    /// <summary>
    /// Passes on the error that the world had in this frame. A world that fails once mostly fails in every frame, so
    /// each error of a run comes out only once, or the log would fill the disk.
    /// </summary>
    internal void Raise()
    {
        ExceptionDispatchInfo? error = _error;
        _error = null;
        if (error is not null && _told.Count < MostErrors
                && _told.Add(item: error.SourceException.GetType().Name + " " + error.SourceException.Message))
        {
            error.Throw();
        }
    }

    /// <summary>The most errors that one run tells. An error with a changing number in it would never end.</summary>
    private const int MostErrors = 16;
    private readonly HashSet<string> _told = new(comparer: StringComparer.Ordinal);
    private readonly FoundationRuntimeState _runtime;
    private readonly SaveService _saves;
    private readonly RunExit _exit;

    /// <summary>The run whose errors were told.</summary>
    private FoundationCoordinator? _failing;
    private ExceptionDispatchInfo? _error;

    private void Keep(FoundationCoordinator? coordinator, Exception error)
    {
        if (!ReferenceEquals(objA: coordinator, objB: _failing))
        {
            _failing = coordinator;
            _told.Clear();
        }

        _error = ExceptionDispatchInfo.Capture(source: error);
    }
}
