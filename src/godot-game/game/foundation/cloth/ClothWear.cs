using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>
/// Chooses the cells that an old or damaged cloth has lost. It frays from the edge that is farthest from what holds it,
/// unevenly, and always in the same way for the same seed.
/// </summary>
internal static class ClothWear
{
    /// <summary>
    /// Gets the lost cells for a share of wear, 0 for a new cloth and 1 for one that is worn to rags. More wear always
    /// keeps the holes of less wear.
    /// </summary>
    internal static ImmutableArray<int> Lost(ClothShape shape, double share, int seed)
    {
        if (share <= 0)
        {
            return [];
        }

        double[] far = [.. Enumerable.Range(start: 0, count: shape.Cells.Length).Select(selector: cell =>
                (double)Distance(shape: shape, cell: cell))];
        double farthest = far.Max();
        double keep = 1 - (Math.Min(val1: share, val2: 1) * Most);
        return [.. Enumerable.Range(start: 0, count: shape.Cells.Length).Where(predicate: cell => shape.Cells[cell]
                && (far[cell] / farthest * (1 - Chance)) + (Noise(cell: cell, seed: seed) * Chance) > keep)];
    }

    /// <summary>The part of the score at which a cloth that is worn to rags still holds.</summary>
    private const double Most = 0.62;

    /// <summary>How uneven the edge frays.</summary>
    private const double Chance = 0.4;

    private static float Distance(ClothShape shape, int cell)
    {
        (int from, _, int to, _) = shape.Corners(cell: cell);
        Vector2 middle = (shape.Points[from] + shape.Points[to]) / 2;
        return shape.Pins.Min(selector: pin => Vector2.Distance(value1: middle, value2: shape.Points[pin]));
    }

    private static double Noise(int cell, int seed)
    {
        uint mixed = unchecked(((uint)cell * 2654435761u) ^ ((uint)seed * 2246822519u));
        mixed = unchecked((mixed ^ (mixed >> 15)) * 3266489917u);
        return (mixed ^ (mixed >> 13)) / (double)uint.MaxValue;
    }
}
