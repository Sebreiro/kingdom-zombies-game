namespace KingdomZombies.Core.Camp.People;

internal sealed record CampReservation
{
    internal CampReservation(long itemId, string survivorId, int quantity)
    {
        ItemId = itemId;
        SurvivorId = survivorId;
        Quantity = quantity;
    }

    internal long ItemId { get; }
    internal string SurvivorId { get; }
    internal int Quantity { get; }
}
