using System.Collections.Immutable;

namespace KingdomZombies.Core.Camp.Definitions;

/// <summary>DT-08 sale prices, NPC consumption, plant kinds and gathering time.</summary>
internal sealed record FoodSettings
{
    internal FoodSettings(ImmutableDictionary<string, int> salePrices, int npcReserveItems,
            decimal npcHealthThreshold, decimal npcStaminaThreshold, decimal npcCooldownMilliseconds,
            ImmutableDictionary<string, PlantKind> plants, decimal gatherMillisecondsPerItem)
    {
        SalePrices = salePrices;
        NpcReserveItems = npcReserveItems;
        NpcHealthThreshold = npcHealthThreshold;
        NpcStaminaThreshold = npcStaminaThreshold;
        NpcCooldownMilliseconds = npcCooldownMilliseconds;
        Plants = plants;
        GatherMillisecondsPerItem = gatherMillisecondsPerItem;
    }

    internal ImmutableDictionary<string, int> SalePrices { get; }
    internal int NpcReserveItems { get; }
    internal decimal NpcHealthThreshold { get; }
    internal decimal NpcStaminaThreshold { get; }
    internal decimal NpcCooldownMilliseconds { get; }
    internal ImmutableDictionary<string, PlantKind> Plants { get; }
    internal decimal GatherMillisecondsPerItem { get; }
}
