using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// The line around a map picture. The pictures of the camp, a portal and a ruin are nearly as dark as explored ground,
/// so a light line sets them off.
/// </summary>
internal static class MapOutline
{
    /// <summary>The thickness of the line in authored pixels. It adds this much to each side of a picture.</summary>
    internal const int Thickness = 1;

    /// <summary>
    /// Gets the empty places above, below, left or right of an opaque pixel, counted from the upper left corner of the
    /// picture. The line lies around the picture, so -1 and the width or height are among them.
    /// </summary>
    internal static ImmutableArray<(int x, int y)> Pixels(int width, int height, Func<int, int, bool> opaque)
    {
        var line = new List<(int x, int y)>();
        for (int y = -Thickness; y < height + Thickness; y++)
        {
            for (int x = -Thickness; x < width + Thickness; x++)
            {
                if (!Filled(x: x, y: y) && (Filled(x: x, y: y - 1) || Filled(x: x - 1, y: y)
                        || Filled(x: x + 1, y: y) || Filled(x: x, y: y + 1)))
                {
                    line.Add(item: (x, y));
                }
            }
        }

        return [.. line];

        bool Filled(int x, int y)
        {
            return x >= 0 && y >= 0 && x < width && y < height && opaque(arg1: x, arg2: y);
        }
    }
}
