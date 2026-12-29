using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The melee blows of a rigged actor. A knife thrusts, a club, machete, bat, hammer or axe swings, and a free hand
/// punches when neither hand holds a usable weapon. Weapons in both hands strike one after the other. Fists take
/// turns, right and left, and every hand has two different blows that alternate; both follow from the public count of
/// the strikes, so every machine shows the same blow, also one that joins in the middle of the fight.
/// <para>
/// A player strikes with each hand on its own, and the public strike names the hand. That hand shows its blow: the one
/// of its weapon, or a punch. Hands that struck together show the blow of two weapons, or their two blows one after
/// the other when a fist is among them, the right hand first.
/// </para>
/// <para>
/// The host counts the hit at the start of the attack interval. A blow with a full wind-up would land long after the
/// damage, so the drawn blow starts with the arm already drawn back and lands <see cref="LeadMilliseconds"/> later,
/// about three frames. The rest of the interval is the follow-through and the way back into the guard.
/// </para>
/// </summary>
internal static class RigStrike
{
    /// <summary>The time from the start of a strike until the drawn blow lands.</summary>
    internal const double LeadMilliseconds = 50;

    /// <summary>
    /// The age of a strike of both hands without a clip of their own at which the blow of the left hand begins. It
    /// lands when the second blow of two weapons lands.
    /// </summary>
    internal const double FollowMilliseconds = SecondMilliseconds - LeadMilliseconds;

    /// <summary>Gets the action of a blow at its age; the span is the attack interval.</summary>
    internal static RigAct Act(string clip, string style, double age, double span, RigFacts facts)
    {
        double contact = style is Thrust ? facts.Thrust : style is Swing ? facts.Swing : facts.Punch;
        double? second = clip.StartsWith(value: Both, comparisonType: StringComparison.Ordinal) ? facts.Second : null;
        return new RigAct(clip: clip, seek: Seek(age: age, span: Math.Max(val1: 1, val2: span), contact: contact,
                second: second))
        {
            Into = 0.03,
            Out = 0.18,
        };
    }

    /// <summary>
    /// Gets the clip and the style of its first blow for the strike with this number, which counts from one. The turns
    /// follow from the lowest bits of the number, so they also go on when the count wraps to below zero. The hand is
    /// "left", "right" or "both" for the strike of a player's hands, and nothing for the attack of the whole body.
    /// With a hand the number counts the strikes of that hand alone, so each hand changes its blow from one of its
    /// strikes to the next, whatever the other hand does in between.
    /// </summary>
    internal static (string Clip, string Style) Choose(EquipmentProjectionLayer left, EquipmentProjectionLayer right,
            int strike, string? hand = null)
    {
        long turn = strike - 1L;
        string? near = Style(hand: right);
        string? far = Style(hand: left);
        if (near is not null && far is not null && hand is null or Together)
        {
            return (Both + near + "_" + far, near);
        }

        if (hand is not null)
        {
            bool rightHand = hand is not "left";
            string blow = (rightHand ? near : far) ?? Punch;
            return (Clip(rightHand: rightHand, style: blow, second: (turn & 1) != 0), blow);
        }

        bool odd = (turn & 1) != 0;
        if ((near ?? far) is { } style)
        {
            return (Clip(rightHand: near is not null, style: style, second: odd), style);
        }

        bool rightFree = right.Item is "Empty" || right.Broken && left.Item is not "Empty";
        bool leftFree = left.Item is "Empty" || left.Broken && right.Item is not "Empty";
        return rightFree && leftFree
                ? (Clip(rightHand: !odd, style: Punch, second: (turn & 2) != 0), Punch)
                : (Clip(rightHand: !leftFree, style: Punch, second: odd), Punch);
    }

    /// <summary>
    /// Gets the blow of the left hand that follows the first blow of a strike, or null. Only hands that struck together
    /// and have no clip in common, because a fist is among them, show a second clip.
    /// </summary>
    internal static (string Clip, string Style)? Follow(EquipmentProjectionLayer left, EquipmentProjectionLayer right,
            int strike, string? hand)
    {
        string? far = Style(hand: left);
        if (hand is not Together || (far is not null && Style(hand: right) is not null))
        {
            return null;
        }

        return (Clip(rightHand: false, style: far ?? Punch, second: ((strike - 1L) & 1) != 0), far ?? Punch);
    }

    /// <summary>
    /// Gets the position in the clip: from the drawn-back arm the blow speeds up to its contact, stays there for a
    /// moment, as a blow that meets something does, and runs out over the rest of the interval.
    /// </summary>
    internal static double Seek(double age, double span, double contact, double? second)
    {
        if (age < LeadMilliseconds)
        {
            double share = Math.Max(val1: 0, val2: age) / LeadMilliseconds;
            return contact * (DrawnBack + ((1 - DrawnBack) * Math.Pow(x: share, y: 1.5)));
        }

        double from = LeadMilliseconds + BiteMilliseconds;
        double at = contact;
        if (second is { } late)
        {
            if (age < SecondMilliseconds)
            {
                return contact + ((late - contact) * Share(age: age, from: from, to: SecondMilliseconds));
            }

            from = SecondMilliseconds + BiteMilliseconds;
            at = late;
        }

        return at + ((1 - at) * Share(age: age, from: from, to: Math.Max(val1: from + 1, val2: span)));
    }

    private const string Both = "strike_both_";
    private const string Together = "both";
    private const string Punch = "punch";
    private const string Thrust = "thrust";
    private const string Swing = "swing";

    /// <summary>The part of the way to the contact at which the arm is drawn back farthest.</summary>
    private const double DrawnBack = 0.42;

    private const double BiteMilliseconds = 30;
    private const double SecondMilliseconds = 190;

    private static double Share(double age, double from, double to)
    {
        return Math.Clamp(value: (age - from) / (to - from), min: 0, max: 1);
    }

    private static string Clip(bool rightHand, string style, bool second)
    {
        return (rightHand ? "strike_right_" : "strike_left_") + style + (second ? "_b" : "_a");
    }

    private static string? Style(EquipmentProjectionLayer hand)
    {
        return hand.Broken ? null : hand.Item switch
        {
            "IT-03" => Thrust,
            "IT-04" or "IT-05" or "IT-06" or "IT-25" or "IT-26" => Swing,
            _ => null,
        };
    }
}
