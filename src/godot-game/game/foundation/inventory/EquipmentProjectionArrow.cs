namespace KingdomZombies.Foundation.Inventory;

internal sealed record EquipmentProjectionArrow
{
    internal EquipmentProjectionArrow(long id, (double x, double y) at, (double x, double y) velocity)
    {
        Id = id;
        At = at;
        Velocity = velocity;
    }

    internal long Id { get; }
    internal (double x, double y) At { get; }
    internal (double x, double y) Velocity { get; }
}
