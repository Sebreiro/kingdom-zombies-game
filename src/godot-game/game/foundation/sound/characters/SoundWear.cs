using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Fight;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>What the worn and carried items of a character sound like.</summary>
internal static class SoundWear
{
    /// <summary>
    /// Gets the name of the usable melee weapon in a hand, or null. The hammer sounds like the club and the axe like
    /// the machete: they have no sounds of their own.
    /// </summary>
    internal static string? Weapon(EquipmentProjectionLayer hand)
    {
        return hand.Broken ? null : hand.Item switch
        {
            "IT-03" => "knife",
            "IT-04" or "IT-25" => "club",
            "IT-05" or "IT-26" => "machete",
            "IT-06" => "bat",
            _ => null,
        };
    }

    /// <summary>Gets whether a hand holds a usable bow.</summary>
    internal static bool Bow(EquipmentProjectionSubject actor)
    {
        return actor.Left is { Broken: false, Item: "IT-07" } || actor.Right is { Broken: false, Item: "IT-07" };
    }

    /// <summary>Gets whether the character wears a backpack; else the belongings are in the pockets.</summary>
    internal static bool Pack(EquipmentProjectionSubject actor)
    {
        return Wears(layers: actor.Layers, items: _packs);
    }

    /// <summary>Gets whether something on the body rattles with the motion: armour or a pack.</summary>
    internal static bool Loaded(EquipmentProjectionSubject actor)
    {
        return Wears(layers: actor.Layers, items: _armor) || Pack(actor: actor);
    }

    /// <summary>
    /// Gets the armour a blow meets: plate, light or null. The helmet is a metal shell and covers only the head, so it
    /// takes a third of the blows; <paramref name="place"/> from 0 to 1 says where this one goes.
    /// </summary>
    internal static string? Armor(EquipmentProjectionSubject actor, double place)
    {
        return Wears(layers: actor.Layers, items: ["IT-20"])
                || place < HelmetShare && Wears(layers: actor.Layers, items: ["IT-18"]) ? "plate"
                : Wears(layers: actor.Layers, items: ["IT-19"]) ? "light" : null;
    }

    /// <summary>
    /// Gets the armour that a kind of blow meets where it lands in the picture: plate, light or null.
    /// </summary>
    internal static string? Armor(EquipmentProjectionSubject actor, string kind)
    {
        return FightPlaces.Wear(actor: actor, place: FightPlaces.Of(kind: kind, number: 1)) switch
        {
            FightWear.Plate or FightWear.Helmet => "plate",
            FightWear.Improvised => "light",
            _ => null,
        };
    }

    /// <summary>Gets the sound of an item that breaks.</summary>
    internal static string Break(string item)
    {
        return item switch
        {
            "IT-04" or "IT-07" or "IT-25" or "IT-26" => "break.wood",
            "IT-03" or "IT-05" or "IT-06" or "IT-20" => "break.metal",
            _ => "break.cloth",
        };
    }

    /// <summary>Gets the sound of an item that is put on, taken off or taken in the hand; null for a silent one.
    /// </summary>
    internal static string? Equip(string slot, string item)
    {
        if (slot is "left" or "right")
        {
            return item is "IT-03" or "IT-04" or "IT-05" or "IT-06" or "IT-07" or "IT-25" or "IT-26"
                    ? "equip.weapon" : null;
        }

        return _gear.Contains(value: item, comparer: StringComparer.Ordinal) ? "equip.armor" : "equip.cloth";
    }

    private const double HelmetShare = 0.35;

    private static readonly ImmutableArray<string> _packs = ["IT-23", "IT-24"];
    private static readonly ImmutableArray<string> _armor = ["IT-18", "IT-19", "IT-20"];

    /// <summary>What has buckles, straps or plates: the armour, the belt and the packs.</summary>
    private static readonly ImmutableArray<string> _gear = [.. _armor, "IT-21", .. _packs];

    private static bool Wears(ImmutableArray<EquipmentProjectionLayer> layers, ImmutableArray<string> items)
    {
        return layers.Any(predicate: layer => !layer.Broken && items.Contains(value: layer.Item,
                comparer: StringComparer.Ordinal));
    }
}
