using System.Collections.Immutable;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Which hand strikes, with what, and when the drawn blow lands: the one place that must agree with the rig
/// (RigStrike). One weapon strikes with its own hand and two weapons strike one after the other, right then left.
/// Fists take turns, right and left, by the public count of the strikes, so every computer hears the same hand. A
/// player's strike names its hand: that hand strikes alone with what it holds, and hands that struck together strike
/// one after the other, right then left.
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
        if (actor.StrikeHand is "left" or "right")
        {
            bool rightHand = actor.StrikeHand is "right";
            return [new SoundBlow { Right = rightHand, Weapon = (rightHand ? right : left) ?? Fists,
                Contact = LeadMilliseconds }];
        }

        if (actor.StrikeHand is not null || (right is not null && left is not null))
        {
            return [new SoundBlow { Right = true, Weapon = right ?? Fists, Contact = LeadMilliseconds },
                new SoundBlow { Right = false, Weapon = left ?? Fists, Contact = SecondMilliseconds }];
        }

        return
        [
            new SoundBlow
            {
                Right = (right ?? left) is null ? Fist(actor: actor) : right is not null,
                Weapon = right ?? left ?? Fists,
                Contact = LeadMilliseconds,
            },
        ];
    }

    /// <summary>
    /// Gets the hand that struck first when the other hand has just joined its blow: in the frame before the strike
    /// was the one of that hand alone, and now it counts as a blow of both hands. Null in every other case.
    /// </summary>
    internal static string? Joined(EquipmentProjectionSubject actor, EquipmentProjectionSubject? before)
    {
        return actor is { StrikeHand: "both", StrikeAt: { } strike } && before is { StrikeHand: "left" or "right" }
                && before.StrikeAt == strike ? before.StrikeHand : null;
    }

    private const string Fists = "fist";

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

        return (actor.Strike & 1) != 0;
    }
}
