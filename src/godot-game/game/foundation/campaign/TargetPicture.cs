using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>Holds where the list of targets and its rows stood in one frame.</summary>
internal sealed record TargetPicture
{
    internal InventoryModelRect List { get; init; }

    internal ImmutableArray<TargetRow> Rows { get; init; } = [];

    /// <summary>Gets the height of each row.</summary>
    internal ImmutableArray<int> Heights { get; init; } = [];

    /// <summary>Gets how far the rows are scrolled.</summary>
    internal int Scroll { get; init; }

    /// <summary>
    /// Gets what stands at a point of the screen: whether it lies in the list, and the target of the row there. The
    /// frame and the title have no ID. A row is its target and neither its place in the order nor its text.
    /// </summary>
    internal (bool inside, TargetKind kind, string? id) At(double x, double y)
    {
        double left = x - List.X;
        double top = y - List.Y;
        if (left < 0 || left >= List.Width || top < 0 || top >= List.Height)
        {
            return default;
        }

        left -= TargetLayout.Padding;
        return left >= 0 && left < TargetLayout.RowWidth && TargetLayout.At(y: top - TargetLayout.RowsTop,
                scroll: Scroll, rows: Heights) is { } row ? (true, Rows[index: row].Kind, Rows[index: row].Id)
                : (true, default, null);
    }

    /// <summary>Gets whether another picture has the same target at every point.</summary>
    internal bool Same(TargetPicture other)
    {
        return List == other.List && Scroll == other.Scroll && Heights.SequenceEqual(second: other.Heights)
                && Rows.Select(selector: row => (row.Kind, row.Id)).SequenceEqual(second: other.Rows.Select(
                        selector: row => (row.Kind, row.Id)));
    }
}
