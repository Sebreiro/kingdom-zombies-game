using System.Collections.Immutable;

namespace KingdomZombies.Core.Inventory;

internal sealed class StashPageEffect
{
    internal StashPageEffect(int pageNumber, ImmutableArray<(int x, int y)> changedCells, int morePages)
    {
        PageNumber = pageNumber;
        ChangedCells = changedCells;
        MorePages = morePages;
    }

    internal int PageNumber { get; }
    internal ImmutableArray<(int x, int y)> ChangedCells { get; }
    internal int MorePages { get; }
}
