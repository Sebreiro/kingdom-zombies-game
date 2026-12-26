namespace KingdomZombies.Foundation.Hud;

/// <summary>Decides when the spectator card gives the focus to its first control.</summary>
internal static class SpectatorFocus
{
    /// <summary>
    /// The first control gets the focus when the card shows for the first time since the death. It also gets it when
    /// the card had the focus before and nobody has it now: the row of a teammate can go away while the card shows or
    /// while a screen covers it. Without a focus the arrow keys reach no button, and a menu key does its action in the
    /// world.
    /// </summary>
    internal static bool Chooses(bool entering, bool returned, bool held)
    {
        return entering || returned && !held;
    }
}
