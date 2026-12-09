namespace KingdomZombies.Core.Camp;

internal sealed class CampEventData
{
    public required long Sequence { get; init; }
    public required CampEventKind Kind { get; init; }
    public required long At { get; init; }
    public required string Subject { get; init; }
}
