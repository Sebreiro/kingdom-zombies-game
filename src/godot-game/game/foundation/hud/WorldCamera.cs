namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The closer view of the world. The world node is enlarged about the ground line, so everything in it (characters,
/// buildings, effects) grows together while the interface keeps its size. Positions inside the world stay in world
/// pixels (16 per unit); only code that crosses between the world and the screen uses these conversions.
/// </summary>
internal static class WorldCamera
{
    /// <summary>
    /// How much the world is enlarged on screen. One world unit covers 16 × 2.5 = 40 screen pixels, and art authored
    /// at 8 px/u shows each of its pixels as exactly five screen pixels.
    /// </summary>
    internal const double Zoom = 2.5;

    /// <summary>The screen row of the ground line; the zoom enlarges the world about it.</summary>
    internal const int GroundScreenPixels = 540;

    /// <summary>The world node's screen offset that centres the view on a camera position in world pixels.</summary>
    internal static (double X, double Y) Offset(double camera)
    {
        return (FoundationSpectator.HalfViewportPixels - (camera * Zoom), GroundScreenPixels * (1 - Zoom));
    }

    /// <summary>The camera position, in world pixels, that a world node offset shows at the screen centre.</summary>
    internal static double At(double worldOffsetX, double viewportWidth = 2 * FoundationSpectator.HalfViewportPixels)
    {
        return ((viewportWidth / 2) - worldOffsetX) / Zoom;
    }
}
