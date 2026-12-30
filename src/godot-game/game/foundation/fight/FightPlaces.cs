using System;
using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Which place of a body each kind of blow meets, and what the body wears there. The picture and the sound of a hit
/// both ask here, so a blow that clanks also throws sparks.
/// </summary>
internal static class FightPlaces
{
    /// <summary>
    /// Gets the place that a kind of hit meets: a punch the head, a thrust the belly, a swing the chest and the
    /// shoulder by turns, a kick the hips, and an arrow or a spit the chest.
    /// </summary>
    internal static FightPlace Of(string kind, int number)
    {
        return kind switch
        {
            "punch" => FightPlace.Head,
            "thrust" => FightPlace.Belly,
            "kick" => FightPlace.Hips,
            "swing" when (number & 1) == 0 => FightPlace.Shoulder,
            _ => FightPlace.Chest,
        };
    }

    /// <summary>
    /// Gets what lies on top at a place. A broken plate or helmet protects nobody any more: it counts as cloth.
    /// </summary>
    internal static FightWear Wear(EquipmentProjectionSubject actor, FightPlace place)
    {
        if (place is FightPlace.Head)
        {
            return Wears(actor: actor, items: ["IT-18"]) ? FightWear.Helmet
                    : Covered(actor: actor, slots: ["headwear"]) ? FightWear.Cloth : FightWear.Nothing;
        }

        if (place is not FightPlace.Hips && Wears(actor: actor, items: ["IT-20"]))
        {
            return FightWear.Plate;
        }

        if (place is not FightPlace.Hips && Wears(actor: actor, items: ["IT-19"]))
        {
            return FightWear.Improvised;
        }

        return Covered(actor: actor, slots: place is FightPlace.Hips ? _low : _high) ? FightWear.Cloth
                : FightWear.Nothing;
    }

    /// <summary>
    /// Gets the point of a round part of the body that a blow meets, from the middle of the part. The blow is the line
    /// from the hand to the end of its weapon, also from that middle. Without one it comes from the side alone. The
    /// point is always on the part and never on the far side of it. What a helmet stops meets the helmet and not the
    /// face below it.
    /// </summary>
    internal static (double x, double y) Contact(double radius,
            ((double x, double y) hand, (double x, double y) tip)? blow, int side, bool helmet = false)
    {
        double most = radius * Surface;
        if (helmet)
        {
            return (side * most * 0.7, -most * 0.7);
        }

        if (blow is not { } line)
        {
            return (side * most, 0);
        }

        (double x, double y) way = (line.tip.x - line.hand.x, line.tip.y - line.hand.y);
        double length = (way.x * way.x) + (way.y * way.y);
        double share = length > 0 ? Math.Clamp(value: -((line.hand.x * way.x) + (line.hand.y * way.y)) / length,
                min: 0, max: 1) : 0;
        (double x, double y) = (line.hand.x + (way.x * share), line.hand.y + (way.y * share));
        x = x * side < 0 ? 0 : x;
        double away = Math.Sqrt(d: (x * x) + (y * y));
        return !double.IsFinite(d: away) ? (side * most, 0) : away > most ? (x / away * most, y / away * most) : (x, y);
    }

    /// <summary>How far from the middle of a part its drawn edge is, as a share of its radius.</summary>
    private const double Surface = 0.8;

    private static readonly string[] _high = ["torso", "armor", "cloak"];
    private static readonly string[] _low = ["legs", "torso", "cloak"];

    private static bool Wears(EquipmentProjectionSubject actor, IReadOnlyList<string> items)
    {
        return actor.Layers.Any(predicate: layer => !layer.Broken && items.Contains(value: layer.Item,
                comparer: StringComparer.Ordinal));
    }

    private static bool Covered(EquipmentProjectionSubject actor, IReadOnlyList<string> slots)
    {
        return actor.Layers.Any(predicate: layer => layer.Item is not "Empty" && slots.Contains(value: layer.Slot,
                comparer: StringComparer.Ordinal));
    }
}
