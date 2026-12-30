using System;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Combat;

/// <summary>Applies one opposing hit using equipment condition before that hit.</summary>
internal static class RunDamage
{
    /// <summary>
    /// Applies one hit from the named source; <paramref name="sourceKind"/> tells a survivor source from an intrinsic
    /// structural guard slot and is carried into the receipt for death attribution. A survivor that is inside a
    /// building takes no hit and gives no receipt (specification 17.9: inside means not attackable). A blow that the
    /// dead had in the air never lands.
    /// </summary>
    internal static (RunInventory inventory, RunSurvivor survivor, DamageHit? receipt) Apply(
            RunInventory inventory, RunCombatDefinitions definitions, RunSurvivor survivor, string sourceId,
            bool sourceHostile, decimal raw, decimal at, DamageSourceKind sourceKind = DamageSourceKind.Survivor)
    {
        if (raw < 0 || survivor.Health <= 0 || survivor.Hostile == sourceHostile || survivor.InsideId is not null)
        {
            return (inventory, survivor, null);
        }

        decimal remaining = 1;
        foreach (string slot in _armorSlots)
        {
            InventoryItem? gear = inventory.Equipped(survivorId: survivor.Id, slot: slot);
            if (gear is { Condition: > 0 } && definitions.ArmorByItem.TryGetValue(key: gear.DefinitionId,
                    value: out ArmorDefinition? rule))
            {
                remaining *= 1 - rule.Reduction;
                inventory = Wear(inventory: inventory, item: gear, amount: raw * rule.Wear);
            }
        }

        decimal harm = raw * Math.Max(val1: 1 - definitions.ArmorCap, val2: remaining);
        decimal health = Math.Max(val1: 0, val2: survivor.Health - harm);
        RunSurvivor next = health == survivor.Health ? survivor : survivor with
        {
            Health = health,
            FlinchAt = at,
            LandsAt = health > 0 ? survivor.LandsAt : null,
        };
        var hit = new DamageHit(sourceId: sourceId, targetId: survivor.Id, raw: raw, damage: harm, healthBefore:
                survivor.Health, healthAfter: health, at: at, sourceKind: sourceKind);
        return (inventory, next, hit);
    }

    internal static RunInventory Wear(RunInventory inventory, InventoryItem item, decimal amount)
    {
        return item.Condition is not { } condition || condition <= 0 || amount <= 0 ? inventory
                : inventory.WithItems(items: inventory.Items.Replace(oldValue: item,
                        newValue: item with { Condition = Math.Max(val1: 0, val2: condition - amount) }));
    }

    private static readonly string[] _armorSlots = ["body-armor", "headwear"];
}
