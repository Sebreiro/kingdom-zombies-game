using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>
/// Lets arrows go through the cloths of the camp. The game has no depth, so an arrow does not meet the edge of a cloth
/// but a place on its way across, which its number chooses. It tears one hole in a cloth and flies on.
/// </summary>
internal sealed class CampClothArrows
{
    /// <summary>
    /// Looks along the way of an arrow since the last frame and tears a cloth that it crosses for the first time. Gets
    /// whether it tore a hole. The places are measured from the origin of the cloth.
    /// </summary>
    internal bool Fly(long arrow, string cloth, ClothSheet sheet, Vector2 from, Vector2 to, Vector2 velocity)
    {
        float speed = velocity.Length();
        if (speed < 1 || !Near(sheet: sheet, from: from, to: to) || _done.Contains(item: (arrow, cloth)))
        {
            return false;
        }

        Vector2 step = velocity / speed * Step;
        int steps = (int)(Vector2.Distance(value1: from, value2: to) / Step);
        if (!Enumerable.Range(start: 0, count: steps + 1).Any(predicate: index =>
                sheet.Find(at: from + (step * index)) is not null))
        {
            return false;
        }

        ImmutableArray<Vector2> way = [.. Enumerable.Range(start: 0, count: steps + Ahead).Select(selector: index =>
                from + (step * index)).Where(predicate: place => sheet.Find(at: place) is not null)];
        _ = _done.Add(item: (arrow, cloth));
        int place = (int)((ulong)arrow * 7919 % (ulong)way.Length);
        return sheet.Pierce(at: way[place], radius: HoleRadius, velocity: velocity * Share);
    }

    /// <summary>Forgets the arrows that do not fly any more.</summary>
    internal void Keep(IReadOnlySet<long> flying)
    {
        _ = _done.RemoveWhere(match: item => !flying.Contains(item: item.Arrow));
    }

    /// <summary>The distance between two looks at the way, less than a cell.</summary>
    private const float Step = 0.05f;

    /// <summary>How many steps the way goes on beyond the arrow: the width of the widest cloth.</summary>
    private const int Ahead = 26;
    private const float HoleRadius = 0.1f;

    /// <summary>The part of its speed an arrow gives to the cloth beside the hole.</summary>
    private const float Share = 0.18f;

    private readonly HashSet<(long Arrow, string Cloth)> _done = [];

    /// <summary>
    /// Gets whether the way touches the box round the cells that are there, before a look at every cell. Points without
    /// a cell do not count: the wind carries them far away.
    /// </summary>
    private static bool Near(ClothSheet sheet, Vector2 from, Vector2 to)
    {
        var least = new Vector2(value: float.PositiveInfinity);
        var most = new Vector2(value: float.NegativeInfinity);
        for (int cell = 0; cell < sheet.Shape.Cells.Length; cell++)
        {
            if (!sheet.Shows(cell: cell))
            {
                continue;
            }

            (int first, int second, int third, int fourth) = sheet.Shape.Corners(cell: cell);
            foreach (int point in (ReadOnlySpan<int>)[first, second, third, fourth])
            {
                least = Vector2.Min(value1: least, value2: sheet.Points[point]);
                most = Vector2.Max(value1: most, value2: sheet.Points[point]);
            }
        }

        var box = Vector2.Max(value1: Vector2.Min(value1: from, value2: to), value2: least);
        var end = Vector2.Min(value1: Vector2.Max(value1: from, value2: to), value2: most);
        return box.X <= end.X && box.Y <= end.Y;
    }
}
