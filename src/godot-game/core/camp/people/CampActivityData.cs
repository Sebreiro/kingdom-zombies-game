namespace KingdomZombies.Core.Camp.People;

internal sealed class CampActivityData
{
    public required string SurvivorId { get; init; }
    public required CampActivityKind Kind { get; init; }
    public required string? TargetId { get; init; }
    public required int Stage { get; init; }
    public required CampInterruption? Reason { get; init; }
    public required long[] Cargo { get; init; }
    public required decimal? DecidedAt { get; init; }
}
