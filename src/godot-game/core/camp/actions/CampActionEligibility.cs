namespace KingdomZombies.Core.Camp.Actions;

internal sealed record CampActionEligibility
{
    internal CampActionEligibility(string kind, string? targetId, int? price, CampActionStatus status)
    {
        Kind = kind;
        TargetId = targetId;
        Price = price;
        Status = status;
    }

    internal string Kind { get; }
    internal string? TargetId { get; }
    internal int? Price { get; }
    internal CampActionStatus Status { get; }
}
