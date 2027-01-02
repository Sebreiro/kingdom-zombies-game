using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Session;

/// <summary>Holds framework-only runtime feedback and the engine's sampled monotonic clock.</summary>
internal sealed class FoundationRuntimeState
{
    internal bool Hosting { get; set; }
    internal long NowMilliseconds { get; set; }

    /// <summary>Gets or sets why the last session or the last attempt to join one ended.</summary>
    internal SessionRefusal End { get; set; } = SessionRefusal.None;

    /// <summary>Gets or sets the day on which the run that showed last was lost, or null.</summary>
    internal int? DefeatDay { get; set; }

    /// <summary>Gets or sets the part of a millisecond that the last frame left over.</summary>
    internal double Remainder { get; set; }

    /// <summary>Gets or sets how many runs this program started.</summary>
    internal long Generation { get; set; }

    /// <summary>
    /// Enters an own run or the run of somebody else. Nothing of the run before stays known, so its end and its defeat
    /// can never be told as those of the new one.
    /// </summary>
    internal void Enter(bool hosting, long now)
    {
        NowMilliseconds = now;
        End = SessionRefusal.None;
        DefeatDay = null;
        Hosting = hosting;
    }

    /// <summary>
    /// Takes the present session when it ended by itself and gives the reason. Nobody gets the same reason again.
    /// While the session goes on, or without one, it gives null.
    /// </summary>
    internal SessionRefusal? TakeEnd(ref FoundationCoordinator? current, ref FoundationCoordinator? closing)
    {
        if (current?.Finished != true)
        {
            return null;
        }

        Retire(current: ref current, closing: ref closing);
        return End;
    }

    /// <summary>
    /// Asks the present session to close, keeps why it ended and forgets it. A farewell that fails keeps nobody: its
    /// error waits for
    /// <see cref="TakeErrors"/>, like every error of a session that closes.
    /// </summary>
    internal void Retire(ref FoundationCoordinator? current, ref FoundationCoordinator? closing)
    {
        if (current is not { } left)
        {
            return;
        }

        if (closing is not null && !closing.Closed)
        {
            _retired.Add(item: closing);
        }

        closing = left;
        current = null;
        Guard(session: left, step: left.RequestClose);
        End = left.End;
    }

    /// <summary>Lets <paramref name="closing"/> and every session before it go on with its goodbye.</summary>
    internal void TickRetired(FoundationCoordinator? closing = null)
    {
        if (closing is not null)
        {
            Guard(session: closing, step: () => closing.Update(elapsedMilliseconds: 0));
        }

        for (int index = _retired.Count - 1; index >= 0; index--)
        {
            FoundationCoordinator session = _retired[index];
            Guard(session: session, step: () => session.Update(elapsedMilliseconds: 0));
            if (session.Closed)
            {
                _retired.RemoveAt(index: index);
            }
        }
    }

    /// <summary>
    /// Gets whether every session is closed: <paramref name="closing"/> and all that were retired before it.
    /// </summary>
    internal bool Settled(FoundationCoordinator? closing)
    {
        return closing?.Closed != false && _retired.TrueForAll(match: coordinator => coordinator.Closed);
    }

    /// <summary>Closes <paramref name="closing"/> and every session before it at once.</summary>
    internal void CloseRetired(FoundationCoordinator? closing = null)
    {
        if (closing is not null)
        {
            Guard(session: closing, step: closing.Close);
        }

        foreach (FoundationCoordinator session in _retired)
        {
            Guard(session: session, step: session.Close);
        }

        _retired.Clear();
    }

    /// <summary>
    /// Does a step of a session and keeps its error, so that everybody else still has their turn. It is false after an
    /// error.
    /// </summary>
    internal bool Guard(FoundationCoordinator session, Action step)
    {
        try
        {
            step();
            return true;
        }
        catch (Exception error)
        {
            _errors.Add(item: (session, error));
            return false;
        }
    }

    /// <summary>Gives the errors since the last call, each with its session. The caller passes them on.</summary>
    internal ImmutableArray<(FoundationCoordinator session, Exception error)> TakeErrors()
    {
        ImmutableArray<(FoundationCoordinator session, Exception error)> errors = [.. _errors];
        _errors.Clear();
        return errors;
    }

    private readonly List<FoundationCoordinator> _retired = [];
    private readonly List<(FoundationCoordinator session, Exception error)> _errors = [];
}
