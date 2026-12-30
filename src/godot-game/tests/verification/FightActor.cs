using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Verification.Tests;

/// <summary>Makes the own survivor of a player as the world shows it, for the buttons of the hands.</summary>
internal static class FightActor
{
    /// <summary>Gets a survivor with the two items and, when it is down, the time of its fall.</summary>
    internal static EquipmentProjectionSubject With(string left = "Empty", string right = "Empty", double? fell = null)
    {
        return new EquipmentProjectionSubject(id: "survivor-01", body: "CH-01", at: (0, 0), facing: 1,
                layers: [new EquipmentProjectionLayer(slot: "left", item: left, broken: false),
                    new EquipmentProjectionLayer(slot: "right", item: right, broken: false)], crowned: false,
                hostile: false, movement: "idle", strikeAt: null, strikeUntil: null,
                arrowReady: (left, right) is ("IT-07", "IT-02") or ("IT-02", "IT-07"))
        {
            Fall = fell is { } at ? new EquipmentProjectionFall { At = at, Until = at + 1400, Side = 1 } : null,
        };
    }
}
