namespace KingdomZombies.Foundation.Inventory;

/// <summary>One arrow or spit in flight.</summary>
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

    /// <summary>Gets what flies: Arrow or Spit.</summary>
    internal string Type { get; init; } = "Arrow";
}
