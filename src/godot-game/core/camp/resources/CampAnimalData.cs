namespace KingdomZombies.Core.Camp.Resources;

internal sealed class CampAnimalData
{
    public required string Id { get; init; }
    public required string Species { get; init; }
    public required string Zone { get; init; }
    public required int Day { get; init; }
    public required decimal X { get; init; }
    public required int Facing { get; init; }
    public required decimal Health { get; init; }
}
