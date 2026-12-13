namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one sale food: its direct stash stock and its camp-sell row (unit price and status).</summary>
internal sealed record CampQuoteLine
{
    internal CampQuoteLine(string food, int stock, int price, string status)
    {
        Food = food;
        Stock = stock;
        Price = price;
        Status = status;
    }

    internal string Food { get; init; }
    internal int Stock { get; init; }
    internal int Price { get; init; }
    internal string Status { get; init; }
}
