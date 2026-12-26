namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>
/// The room of one building level: places for people, workers, stored wood and waiting products. A number that
/// the kind of the building does not have is 0.
/// </summary>
internal sealed record BuildingCapacity
{
    internal BuildingCapacity(int places, int workers, int woodStore, int productStore)
    {
        Places = places;
        Workers = workers;
        WoodStore = woodStore;
        ProductStore = productStore;
    }

    internal int Places { get; }
    internal int Workers { get; }
    internal int WoodStore { get; }
    internal int ProductStore { get; }
}
