using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Campaign;

namespace KingdomZombies.Verification.Tests;

/// <summary>Places the rows of the open list of targets as the panel does.</summary>
internal static class TargetPictures
{
    /// <summary>Gets the picture of some rows, each 44 px high if nothing else is given.</summary>
    internal static TargetPicture Of(ImmutableArray<TargetRow> rows, int left = TargetLayout.Left, int scroll = 0,
            ImmutableArray<int>? heights = null)
    {
        ImmutableArray<int> high = heights ?? [.. Enumerable.Repeat(element: TargetLayout.Row(lines: 1),
                count: rows.Length)];
        return new TargetPicture
        {
            List = TargetLayout.Frame(left: left, shown: TargetLayout.Shown(rows: high), viewWidth: 1280),
            Rows = rows,
            Heights = high,
            Scroll = scroll,
        };
    }
}
