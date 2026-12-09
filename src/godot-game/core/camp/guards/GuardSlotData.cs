namespace KingdomZombies.Core.Camp.Guards;

internal sealed class GuardSlotData
{
    public required string Id { get; init; }
    public required string StructureId { get; init; }
    public required decimal ReadyAt { get; init; }
    public required string? TargetId { get; init; }
}
