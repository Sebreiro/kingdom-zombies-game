namespace KingdomZombies.Foundation.Hud;

/// <summary>Gives the heights at which the parts of the run HUD are drawn. A higher one lies in front.</summary>
internal static class HudLayers
{
    /// <summary>The ordinary HUD.</summary>
    internal const int Hud = 15;

    /// <summary>The HUD above a full screen (50) and below its notices (52).</summary>
    internal const int Cover = 51;

    /// <summary>
    /// What stays readable above the run menu (57). The red edges of a hit and the notices have the same height and
    /// come later in the scene, so they lie in front of it.
    /// </summary>
    internal const int AboveMenu = 58;

    /// <summary>
    /// Gets the height of the clock and of the sign of the alarm, for an open full screen and an open run menu.
    /// </summary>
    internal static int Plate(bool covered, bool menu)
    {
        return menu ? AboveMenu : covered ? Cover : Hud;
    }
}
