using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Physics;

/// <summary>The shape that a cord around some points would have.</summary>
internal static class Outline
{
    /// <summary>Gets the corners of the smallest shape without a dent that holds all the points.</summary>
    internal static ImmutableArray<(double x, double y)> Around(IEnumerable<(double x, double y)> points)
    {
        (double x, double y)[] sorted = [.. points.Distinct().OrderBy(keySelector: point => point.x)
                .ThenBy(keySelector: point => point.y)];
        return sorted.Length < 3 ? [.. sorted] : [.. Side(points: sorted), .. Side(points: sorted.Reverse())];
    }

    /// <summary>
    /// Leaves out corners until no more than the given number are left, always the one whose loss changes the shape
    /// least.
    /// </summary>
    internal static ImmutableArray<(double x, double y)> Coarse(ImmutableArray<(double x, double y)> corners, int most)
    {
        var left = corners.ToList();
        while (left.Count > Math.Max(val1: 3, val2: most))
        {
            left.RemoveAt(index: Enumerable.Range(start: 0, count: left.Count).MinBy(keySelector: index => Math.Abs(
                    value: Turn(first: left[(index + left.Count - 1) % left.Count], second: left[index],
                            third: left[(index + 1) % left.Count]))));
        }

        return [.. left];
    }

    /// <summary>Walks along one side and leaves out every point at which it would have to turn inward.</summary>
    private static List<(double x, double y)> Side(IEnumerable<(double x, double y)> points)
    {
        var side = new List<(double x, double y)>();
        foreach ((double x, double y) point in points)
        {
            while (side.Count > 1 && Turn(first: side[^2], second: side[^1], third: point) <= 0)
            {
                side.RemoveAt(index: side.Count - 1);
            }

            side.Add(item: point);
        }

        side.RemoveAt(index: side.Count - 1);
        return side;
    }

    private static double Turn((double x, double y) first, (double x, double y) second, (double x, double y) third)
    {
        return ((second.x - first.x) * (third.y - first.y)) - ((second.y - first.y) * (third.x - first.x));
    }
}
