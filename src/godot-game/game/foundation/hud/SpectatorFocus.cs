namespace KingdomZombies.Foundation.Hud;

/// <summary>Decides when the spectator card gives the focus to its first control.</summary>
internal static class SpectatorFocus
{
    /// <summary>
    /// The first control gets the focus when the card shows for the first time since the death. It also gets it when a
    /// screen went away that covered the card, the card had the focus before, and nobody has it now: the row of a
    /// teammate can be gone by then.
    /// </summary>
    internal static bool Chooses(bool entering, bool returned, bool held)
    {
        return entering || returned && !held;
    }
}
