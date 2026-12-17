namespace KingdomZombies.Foundation.Camp;

/// <summary>Holds one private order row: kind, target, price (null only at the highest tier) and status.</summary>
internal sealed record CampOrderOffer
{
    internal CampOrderOffer(string kind, string targetId, int? price, string status)
    {
        Kind = kind;
        TargetId = targetId;
        Price = price;
        Status = status;
    }

    internal string Kind { get; init; }
    internal string TargetId { get; init; }
    internal int? Price { get; init; }
    internal string Status { get; init; }
}
