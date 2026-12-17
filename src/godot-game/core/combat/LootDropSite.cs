using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

internal sealed record LootDropSite
{
    internal LootDropSite(string id, RunWorld world, LootState loot)
    {
        Id = id;
        World = world;
        Loot = loot;
    }

    internal string Id { get; }
    internal RunWorld World { get; }
    internal LootState Loot { get; }
}
