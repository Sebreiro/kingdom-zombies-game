using System;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The last press a window got, as long as the player holds it. A control acts on the release and only if it also got
/// the press. A window that shows new data by building its controls again waits for the release, or the press is lost.
/// </summary>
internal sealed class HeldPress
{
    internal HeldPress(Func<HeldPressInput, bool> down)
    {
        _down = down;
    }

    /// <summary>Notes a press before the control gets it. A newer press takes the place of an older one.</summary>
    internal void Begin(HeldPressInput input)
    {
        _input = input;
    }

    /// <summary>
    /// Forgets the press. It has acted already, its control is gone, or its release may never come because the game
    /// lost the focus.
    /// </summary>
    internal void End()
    {
        _input = null;
    }

    /// <summary>
    /// Gets whether the window keeps its controls in this frame. It asks the input itself and not for a release event,
    /// so a release that another window took cannot keep the controls for ever. A drag belongs to no control.
    /// </summary>
    internal bool Waits(bool dragging)
    {
        if (_input is { } input && !_down(arg: input))
        {
            _input = null;
        }

        return _input.HasValue && !dragging;
    }

    private readonly Func<HeldPressInput, bool> _down;
    private HeldPressInput? _input;
}
