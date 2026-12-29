using System;
using KingdomZombies.Core.Content;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Repeats a step while its button is held: once at the press, again after 400 ms, and then every 100 ms.
/// </summary>
internal sealed class SetupHold
{
    /// <summary>
    /// <paramref name="step"/> moves a row up or down and gives false when that is no longer possible.
    /// </summary>
    internal SetupHold(Func<RunSetting, bool, bool> step)
    {
        _step = step;
    }

    internal void Press(RunSetting row, bool up, long now)
    {
        _held = (row, up);
        _next = now + FirstWait;
        Move();
    }

    internal void Release()
    {
        _held = null;
    }

    /// <summary>Moves the held row on when it is time. A long frame moves it once.</summary>
    internal void Tick(long now)
    {
        if (_held is not null && now >= _next)
        {
            _next = Math.Max(val1: _next + Wait, val2: now);
            Move();
        }
    }

    private const long FirstWait = 400;
    private const long Wait = 100;
    private readonly Func<RunSetting, bool, bool> _step;
    private (RunSetting row, bool up)? _held;
    private long _next;

    private void Move()
    {
        if (_held is { } held && !_step(arg1: held.row, arg2: held.up))
        {
            _held = null;
        }
    }
}
