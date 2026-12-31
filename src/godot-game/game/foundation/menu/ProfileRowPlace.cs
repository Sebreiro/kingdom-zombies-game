using System;

namespace KingdomZombies.Foundation.Menu;

/// <summary>Where the list of the profiles stands in the main menu. It is as wide as the other fields, and a long name
/// makes it wider on both sides, so that the name can be read.</summary>
internal static class ProfileRowPlace
{
    /// <summary>Gets the left and the right edge in the column of the menu, which is 640 px wide.</summary>
    /// <param name="text">The width of the chosen row in pixels.</param>
    /// <param name="frame">What the edge and the arrow of the list need beside the text.</param>
    internal static (float left, float right) Edges(float text, float frame)
    {
        float half = Math.Clamp(value: MathF.Ceiling(x: text + frame), min: Column, max: Widest) / 2;
        return ((Column / 2) - half, (Column / 2) + half);
    }

    private const float Column = 640;
    private const float Widest = 1200;
}
