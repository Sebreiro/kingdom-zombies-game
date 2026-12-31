using KingdomZombies.Foundation.Menu;

namespace KingdomZombies.Foundation.Setup;

/// <summary>
/// Knows which presses of the mouse still belong to a screen that is gone. One click can bring another screen, and the
/// second press of a double click then lies on whatever stands there now. That press reaches nothing. It does not
/// matter what brought the screen: a key or the network between the two presses counts as well. A double click that
/// stays on one screen counts twice, and a press that the system does not call a second one counts at once. Only the
/// page after a failed exit save lets no press through for a moment, because a wrong choice there loses the run. It
/// knows no engine and no clock: the caller gives the time.
/// </summary>
internal sealed class ScreenClick
{
    /// <summary>
    /// Takes the screen that shows now, with the page of the menu over it and whether a panel of the run covers the
    /// world. It runs in each frame, because a screen can go and come back between the two presses with
    /// other things in its places. <paramref name="now"/> is in milliseconds.
    /// </summary>
    internal void See((string screen, RunMenuPage? page, bool covered) shown, long now)
    {
        if (shown != _shown)
        {
            _changed = true;
            _since = now;
            _shown = shown;
        }
    }

    /// <summary>
    /// Gets whether a press belongs to an earlier screen. <paramref name="shown"/> is the screen below it now.
    /// </summary>
    internal bool IsOld((string screen, RunMenuPage? page, bool covered) shown, bool second, long now)
    {
        See(shown: shown, now: now);
        _changed &= second || (shown.page is RunMenuPage.ExitFailed && now - _since < GuardTime);
        return _changed;
    }

    /// <summary>
    /// How long the choices after a failed exit save take no press, as the buttons of the defeat screen do. The system
    /// calls the third press of quick clicks a first one again, and a click out of impatience has no mark either.
    /// </summary>
    private const long GuardTime = 500;

    private (string screen, RunMenuPage? page, bool covered) _shown = ("", null, false);

    /// <summary>Whether another screen showed at some time after the last press that counted.</summary>
    private bool _changed;

    /// <summary>When the screen that shows now came.</summary>
    private long _since;
}
