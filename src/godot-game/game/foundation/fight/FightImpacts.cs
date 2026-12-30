using System;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.Sound.Characters;

namespace KingdomZombies.Foundation.Fight;

/// <summary>Makes the impact of a hit, as soon as the figure told where it landed.</summary>
internal static class FightImpacts
{
    /// <summary>
    /// Gets the impact. The victim is the character or its body now, the place is in pixels of the world layer, and the
    /// distance is that to the own survivor in units. A kick gives dust at most: it bleeds nowhere, and a plate does
    /// not spark under a boot.
    /// </summary>
    internal static FightImpact Make(FightHit hit, EquipmentProjectionSubject victim, (double x, double y) at,
            double ground, double distance, double damage, double elapsed)
    {
        FightWear wear = FightPlaces.Wear(actor: victim, place: hit.Shot is null ? hit.Place : FightPlace.Chest);
        return new FightImpact
        {
            At = Math.Max(val1: hit.Contact, val2: elapsed),
            X = at.x,
            Y = Math.Min(val1: at.y, val2: ground - LeastHeight),
            Ground = ground,
            Way = hit.Shot is { } shot && shot.way != (0, 0) ? (shot.way.x, -shot.way.y) : (-hit.Side, Fall(hit: hit)),
            Blood = SoundStrikes.Bloated(actor: victim) ? FightBlood.Bloater : victim.Hostile ? FightBlood.Zombie
                    : FightBlood.Person,
            Damage = hit.Kind is RigNames.Kick ? 0 : damage,
            Force = hit.Force,
            Wear = hit.Kind is RigNames.Kick && wear is not FightWear.Nothing ? FightWear.Cloth : wear,
            Distance = distance,
            Victim = hit.Victim,
            Attacker = hit.Blow?.Actor.Id,
            Weapon = hit.Blow?.Stained,
        };
    }

    /// <summary>A lying body bleeds this far above the ground at least, so that its drops can fall.</summary>
    private const double LeastHeight = 0.5;

    /// <summary>Gets how far a blow goes down on its way of one: a swing comes from above.</summary>
    private static double Fall(FightHit hit)
    {
        return hit.Side == 0 ? 0 : hit.Kind switch
        {
            RigNames.Swing => 0.25,
            RigNames.Kick => -0.1,
            _ => 0,
        };
    }
}
