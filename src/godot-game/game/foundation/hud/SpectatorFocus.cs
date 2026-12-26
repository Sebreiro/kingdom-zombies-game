namespace KingdomZombies.Foundation.Hud;

/// <summary>Decides when the spectator card takes the focus.</summary>
internal static class SpectatorFocus
{
    /// <summary>
    /// A shown card takes the focus whenever nobody has it, whatever took it away: a death, a screen that closed, or
    /// the row of a teammate that is gone. Without a focus the arrow keys reach no button. A menu, the map or another
    /// control that has the focus keeps it, and the card takes it when that control closes.
    /// </summary>
    internal static bool Takes(bool shown, bool held)
    {
        return shown && !held;
    }
}
