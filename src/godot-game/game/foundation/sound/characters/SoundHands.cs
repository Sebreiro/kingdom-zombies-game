using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// Which hand strikes, with what, and when the drawn blow lands: the one place that must agree with the rig
/// (RigStrike). One weapon strikes with its own hand and two weapons strike one after the other, right then left.
/// Fists take turns, right and left, by the public count of the strikes, so every computer hears the same hand. A
/// player's strike names its hand: that hand strikes alone with what it holds, and hands that struck together strike
/// one after the other, right then left. The blow of a zombie and the heavy blow of a player wind up first and are
/// drawn to land when the rules let them land.
/// </summary>
internal static class SoundHands
{
    /// <summary>The time from the start of a strike until its drawn blow lands.</summary>
    internal const double LeadMilliseconds = 50;

    /// <summary>The time until the second blow of a strike with two weapons lands.</summary>
    internal const double SecondMilliseconds = 190;

    /// <summary>
    /// The time from a shove until the drawn foot meets the body. The shove counts at once, so the rig begins the kick
    /// with the knee up and the foot lands with the lead of every strike.
    /// </summary>
    internal const double KickMilliseconds = LeadMilliseconds;

    /// <summary>The longest step of the host for which a hit still belongs to the blow that was due.</summary>
    internal const double StepMilliseconds = 100;

    /// <summary>
    /// Gets the melee attacks that the character shows: the strike, and the blow that winds up or landed a moment ago.
    /// A zombie strikes only with a wind-up, so a strike of it without one is a shot, a spit or a cancelled blow. The
    /// stand-in of a test strikes as a person does.
    /// </summary>
    internal static IEnumerable<SoundLanding> Landings(EquipmentProjectionSubject actor)
    {
        if (actor is { Aim: null, StrikeHeavy: false, StrikeAt: { } strike } && (!actor.Hostile || actor.StandIn))
        {
            yield return new SoundLanding { Start = strike, At = strike, Heavy = false };
        }

        if (actor.WindUp is { } blow)
        {
            yield return new SoundLanding { Start = blow.At, At = blow.LandsAt, Heavy = blow.Hand is not null };
        }
    }

    /// <summary>
    /// Gets the attack of a character that can have hit at that moment, or null. A blow with a wind-up lands in the
    /// first step of the host at or after its time. A <paramref name="heavy"/> of null means that both kinds count.
    /// </summary>
    internal static SoundLanding? Landed(EquipmentProjectionSubject actor, double at, bool? heavy)
    {
        foreach (SoundLanding landing in Landings(actor: actor))
        {
            double late = at - landing.At;
            double most = landing.At > landing.Start ? StepMilliseconds
                    : actor.StrikeHand is "both" ? LeadMilliseconds : 0;
            if (late >= 0 && late <= most && landing.Heavy == (heavy ?? landing.Heavy))
            {
                return landing;
            }
        }

        return null;
    }

    /// <summary>Gets the blows of an attack; their contacts count from its start.</summary>
    internal static ImmutableArray<SoundBlow> Blows(EquipmentProjectionSubject actor, SoundLanding landing)
    {
        if (landing.Heavy)
        {
            bool rightHand = actor.WindUp?.Hand is "right";
            return
            [
                new SoundBlow
                {
                    Right = rightHand,
                    Weapon = SoundWear.Weapon(hand: rightHand ? actor.Right : actor.Left) ?? Fists,
                    Contact = landing.At - landing.Start,
                    Heavy = true,
                },
            ];
        }

        ImmutableArray<SoundBlow> blows = Blows(actor: actor);
        double shift = landing.At - landing.Start - LeadMilliseconds;
        return landing.At > landing.Start ? [.. blows.Select(selector: blow => blow with
        {
            Contact = blow.Contact + shift,
        })] : blows;
    }

    /// <summary>Gets the blows of a strike without a wind-up.</summary>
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
