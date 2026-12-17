namespace KingdomZombies.Core.Camp.People;

internal sealed class CampReservationData
{
    public required long ItemId { get; init; }
    public required string SurvivorId { get; init; }
    public required int Quantity { get; init; }
}
