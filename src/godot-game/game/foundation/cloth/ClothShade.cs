using System;
using System.Numerics;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>
/// The light on a cell of a cloth. The game is flat, so a fold shows by its light: a cell that turns toward the light
/// from the upper left is brighter, and one that turns away or is pushed together is darker.
/// </summary>
internal static class ClothShade
{
    /// <summary>Gets the factor of the colour of a cell, 1 for cloth that hangs at rest.</summary>
    internal static float Of(ClothSheet sheet, int cell)
    {
        (int first, int second, _, int fourth) = sheet.Shape.Corners(cell: cell);
        Vector2 across = sheet.Points[second] - sheet.Points[first];
        Vector2 down = sheet.Points[fourth] - sheet.Points[first];
        float width = across.Length();
        float height = down.Length();
        if (width < 1e-6f || height < 1e-6f)
        {
            return Darkest;
        }

        float rest = Vector2.Distance(value1: sheet.Shape.Points[first], value2: sheet.Shape.Points[second]);
        float folded = 1 - Math.Clamp(value: width / rest, min: 0, max: 1);
        float light = 1 - (across.Y / width * Slope) + (down.X / height * Lean) - (folded * Fold);
        return Math.Clamp(value: light, min: Darkest, max: Brightest);
    }

    private const float Slope = 0.34f;
    private const float Lean = 0.2f;
    private const float Fold = 0.5f;
    private const float Darkest = 0.55f;
    private const float Brightest = 1.25f;
}
