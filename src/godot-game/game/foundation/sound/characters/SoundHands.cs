using System;
using System.Collections.Immutable;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Which hand strikes, with what, and when the blow lands: the one place that must agree with the drawn strike. Bare
/// hands take turns and one weapon strikes with its own hand. Two weapons strike in one motion, right then left.
/// The contact times are the ones the rig's clips carry (contact_punch, contact_thrust, contact_swing and
/// contact_second in tools/character-rig).
/// </summary>
internal static class SoundHands
{
    internal const double PunchContact = 0.18;
    internal const double SwingContact = 0.21;
    internal const double SecondContact = 0.49;

    internal static ImmutableArray<SoundBlow> Blows(EquipmentProjectionSubject actor)
    {
        string? right = SoundWear.Weapon(hand: actor.Right);
        string? left = SoundWear.Weapon(hand: actor.Left);
        if (right is not null && left is not null)
        {
            return [Blow(right: true, weapon: right), Blow(right: false, weapon: left) with
            {
                Contact = SecondContact,
            }];
        }

        return (right ?? left) is { } weapon ? [Blow(right: right is not null, weapon: weapon)]
                : [Blow(right: Fist(actor: actor), weapon: "fist")];
    }

    /// <summary>Gets the length of the running strike in milliseconds.</summary>
    internal static double Interval(EquipmentProjectionSubject actor)
    {
        return actor is { StrikeAt: { } from, StrikeUntil: { } until } && until > from ? until - from : 700;
    }

    private static SoundBlow Blow(bool right, string weapon)
    {
        return new SoundBlow
        {
            Right = right,
            Weapon = weapon,
            Contact = weapon is "fist" or "knife" ? PunchContact : SwingContact,
        };
    }

    /// <summary>Gets whether the right fist strikes: the free one, or by turns from the public start of the strike.
    /// </summary>
    private static bool Fist(EquipmentProjectionSubject actor)
    {
        bool right = SoundWear.Free(hand: actor.Right);
        return right != SoundWear.Free(hand: actor.Left) ? right
                : (long)Math.Floor(d: (actor.StrikeAt ?? 0) / Interval(actor: actor)) % 2 == 0;
    }
}
