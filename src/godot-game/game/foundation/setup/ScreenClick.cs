using KingdomZombies.Foundation.Menu;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Knows which presses of the mouse still belong to a screen that is gone. One click can bring another screen, and the
/// second press of a double click then lies on whatever stands there now. That press reaches nothing. A press that the
/// system does not call a second one always counts, so no single click is lost, and a double click that stays on one
/// screen counts twice. It knows no engine and no clock.
/// </summary>
internal sealed class ScreenClick
{
    /// <summary>
    /// Takes the screen that shows now, with the page of the menu over it and whether a panel of the run covers the
    /// world. It runs in each frame, because a screen can go and come back between the two presses with
    /// other things in its places.
    /// </summary>
    internal void See((string screen, RunMenuPage? page, bool covered) shown)
    {
        _changed |= shown != _shown;
        _shown = shown;
    }

    /// <summary>
    /// Gets whether a press belongs to an earlier screen. <paramref name="shown"/> is the screen below it now.
    /// </summary>
    internal bool IsOld((string screen, RunMenuPage? page, bool covered) shown, bool second)
    {
        See(shown: shown);
        _changed &= second;
        return _changed;
    }

    private (string screen, RunMenuPage? page, bool covered) _shown = ("", null, false);

    /// <summary>Whether another screen showed at some time after the last first press.</summary>
    private bool _changed;
}
