using System;
using System.Collections.Immutable;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Which hand strikes, with what, and when the drawn blow lands: the one place that must agree with the rig
/// (RigStrike). One weapon strikes with its own hand and two weapons strike one after the other, right then left.
/// Fists take turns, right and left, from the public start of the strike, so every computer hears the same hand.
/// </summary>
internal static class SoundHands
{
    /// <summary>The time from the start of a strike until its drawn blow lands.</summary>
    internal const double LeadMilliseconds = 50;

    /// <summary>The time until the second blow of a strike with two weapons lands.</summary>
    internal const double SecondMilliseconds = 190;

    internal static ImmutableArray<SoundBlow> Blows(EquipmentProjectionSubject actor)
    {
        string? right = SoundWear.Weapon(hand: actor.Right);
        string? left = SoundWear.Weapon(hand: actor.Left);
        if (right is not null && left is not null)
        {
            return [new SoundBlow { Right = true, Weapon = right, Contact = LeadMilliseconds },
                new SoundBlow { Right = false, Weapon = left, Contact = SecondMilliseconds }];
        }

        return
        [
            new SoundBlow
            {
                Right = (right ?? left) is null ? Fist(actor: actor) : right is not null,
                Weapon = right ?? left ?? "fist",
                Contact = LeadMilliseconds,
            },
        ];
    }

    /// <summary>Gets whether the right fist strikes: the free one, or both by turns.</summary>
    private static bool Fist(EquipmentProjectionSubject actor)
    {
        (EquipmentProjectionLayer right, EquipmentProjectionLayer left) = (actor.Right, actor.Left);
        bool rightFree = right.Item is "Empty" || right.Broken && left.Item is not "Empty";
        bool leftFree = left.Item is "Empty" || left.Broken && right.Item is not "Empty";
        if (!rightFree || !leftFree)
        {
            return !leftFree;
        }

        double start = actor.StrikeAt ?? 0;
        double span = Math.Max(val1: 1, val2: (actor.StrikeUntil ?? start) - start);
        return (long)Math.Floor(d: start / span + 0.000001) % 2 == 0;
    }
}
