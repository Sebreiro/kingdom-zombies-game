namespace KingdomZombies.Core.Camp.Guards;

internal sealed class GuardAttackerData
{
    public required string StructureId { get; init; }
    public required string SurvivorId { get; init; }
    public required decimal At { get; init; }
}
