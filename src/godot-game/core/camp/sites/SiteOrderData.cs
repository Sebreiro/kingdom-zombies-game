namespace KingdomZombies.Core.Camp.Sites;

internal sealed class SiteOrderData
{
    public required SiteOrderKind Kind { get; init; }
    public required int TargetTier { get; init; }
    public required int Paid { get; init; }
    public required decimal? WorkTotal { get; init; }
    public required decimal WorkDone { get; init; }
    public required string[] Contributors { get; init; }
    public required long AcceptedAt { get; init; }
}
