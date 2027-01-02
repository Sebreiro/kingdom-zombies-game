using System;

namespace KingdomZombies.Foundation.Hud;

/// <summary>
/// The closer view of the world. The world node is enlarged about the ground line, so everything in it (characters,
/// buildings, effects) grows together while the interface keeps its size. Positions inside the world stay in world
/// pixels (16 per unit); only code that crosses between the world and the screen uses these conversions.
/// </summary>
internal static class WorldCamera
{
    /// <summary>
    /// The screen row of the ground line; the zoom enlarges the world about it. Below it are only the action row, whose
    /// top is at row 648 in a view 720 px high, and the map strip.
    /// </summary>
    internal const int GroundScreenPixels = 624;

    /// <summary>The Y of the ground line inside the world, in world pixels. It says nothing about the screen.</summary>
    internal const int GroundWorldPixels = 540;

    /// <summary>
    /// Gets how much the world is enlarged on screen. With the shipped width of 32 units one world unit covers
    /// 16 × 2.5 = 40 screen pixels, and art authored at 8 px/u shows each of its pixels as exactly five screen pixels.
    /// </summary>
    internal static double Zoom => ZoomOf(settings: PresentationSettings.Current);

    /// <summary>Gets the zoom that shows the set number of units on a screen of 1280 pixels.</summary>
    internal static double ZoomOf(PresentationSettings settings)
    {
        return 2 * FoundationSpectator.HalfViewportPixels
                / (settings.HorizontalUnits * FoundationSpectator.PixelsPerUnit);
    }

    /// <summary>Moves the view a part of the way to its target, more of it in a longer frame.</summary>
    internal static double Follow(double shown, double target, double seconds, PresentationSettings settings)
    {
        return shown + ((target - shown) * (1 - Math.Exp(d: -seconds / settings.SmoothingSeconds)));
    }

    /// <summary>The world node's screen offset that centres the view on a camera position in world pixels.</summary>
    internal static (double X, double Y) Offset(double camera)
    {
        return (FoundationSpectator.HalfViewportPixels - (camera * Zoom),
                GroundScreenPixels - (GroundWorldPixels * Zoom));
    }

    /// <summary>The camera position, in world pixels, that a world node offset shows at the screen centre.</summary>
    internal static double At(double worldOffsetX, double viewportWidth = 2 * FoundationSpectator.HalfViewportPixels)
    {
        return ((viewportWidth / 2) - worldOffsetX) / Zoom;
    }
}
