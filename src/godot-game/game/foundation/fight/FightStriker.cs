using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;

namespace KingdomZombies.Foundation.Fight;

/// <summary>
/// Tells whose blow met a body. The host does not say it, so it is the enemy whose blow was due at the moment of the
/// hit: first one whose weapon fits the kind of the hit, then one on the side from which the hit came, then the
/// nearest. When a blow is due follows from <see cref="SoundHands"/>, so the picture and the sound name the same
/// attacker.
/// </summary>
internal static class FightStriker
{
    /// <summary>
    /// Gets the blows of the attack that met the body at a moment, the first one first, or none when nobody there can
    /// have struck it. Without a hit, as for a death, only the moment and the distance count.
    /// </summary>
    internal static ImmutableArray<FightBlow> Find(EquipmentProjectionFrame frame, EquipmentProjectionSubject victim,
            double at, EquipmentProjectionHit? hit)
    {
        ImmutableArray<FightBlow> best = [];
        (bool Misfit, bool Wrong, double Distance) rank = default;
        foreach (EquipmentProjectionSubject actor in frame.Actors)
        {
            double away = actor.At.x - victim.At.x;
            if (actor.Hostile == victim.Hostile || Math.Abs(value: away) > ReachSubunits)
            {
                continue;
            }

            ImmutableArray<FightBlow> blows = Blows(actor: actor, at: at, hit: hit);
            if (blows.IsEmpty)
            {
                continue;
            }

            (bool Misfit, bool Wrong, double Distance) own = (hit is not null && !blows.Any(predicate: blow =>
                    Fits(blow: blow, kind: hit.Kind)), hit is not null && away * hit.Side < 0,
                    Math.Abs(value: away) + Math.Abs(value: actor.At.y - victim.At.y));
            if (!(own.Misfit && own.Wrong) && (best.IsEmpty || own.CompareTo(other: rank) < 0))
            {
                (best, rank) = (blows, own);
            }
        }

        return best;
    }

    /// <summary>Gets whether a blow is of a kind: a fist punches, a knife thrusts and everything else swings.</summary>
    internal static bool Fits(FightBlow blow, string kind)
    {
        return StringComparer.Ordinal.Equals(x: kind, y: Kind(blow: blow));
    }

    internal static string Kind(FightBlow blow)
    {
        return blow.Kick ? RigNames.Kick : blow.Item switch
        {
            null => RigNames.Punch,
            "IT-03" => RigNames.Thrust,
            _ => RigNames.Swing,
        };
    }

    /// <summary>
    /// The farthest attacker of a blow. The longest weapon reaches 1.6 units, and the drawn bodies stand a little apart
    /// from their places in the rules.
    /// </summary>
    private const double ReachSubunits = 4000;

    private static ImmutableArray<FightBlow> Blows(EquipmentProjectionSubject actor, double at,
            EquipmentProjectionHit? hit)
    {
        if (hit is { Kind: RigNames.Kick })
        {
            return actor.ShoveAt is { } kick && Math.Abs(value: kick - at) < 1
                    ? [new FightBlow { Actor = actor, Right = true, Kick = true, Start = kick,
                        Contact = kick + SoundHands.KickMilliseconds }] : [];
        }

        return SoundHands.Landed(actor: actor, at: at, heavy: hit?.Heavy) is not { } landing ? []
                : [.. SoundHands.Blows(actor: actor, landing: landing).Select(selector: blow => new FightBlow
                {
                    Actor = actor,
                    Right = blow.Right,
                    Item = Item(hand: blow.Right ? actor.Right : actor.Left,
                            broken: hit is { Kind: not RigNames.Punch }),
                    Start = landing.Start,
                    Contact = landing.Start + blow.Contact,
                })];
    }

    /// <summary>
    /// Gets the melee weapon in a hand, or null. A weapon that is broken counts only when the hit was not that of a
    /// fist: then it broke with this very blow.
    /// </summary>
    private static string? Item(EquipmentProjectionLayer hand, bool broken)
    {
        return RigStrike.Style(hand: hand) is not null || (broken && RigStrike.Style(hand: new EquipmentProjectionLayer(
                slot: hand.Slot, item: hand.Item, broken: false)) is not null) ? hand.Item : null;
    }
}
