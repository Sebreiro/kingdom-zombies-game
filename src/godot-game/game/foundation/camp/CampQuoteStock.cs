using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds the committed stash money and the three sale foods of one camp view.</summary>
internal sealed record CampQuoteStock
{
    internal CampQuoteStock(long stashMoney, ImmutableArray<CampQuoteLine> lines)
    {
        StashMoney = stashMoney;
        Lines = lines;
    }

    internal long StashMoney { get; init; }
    internal ImmutableArray<CampQuoteLine> Lines { get; init; }
}
