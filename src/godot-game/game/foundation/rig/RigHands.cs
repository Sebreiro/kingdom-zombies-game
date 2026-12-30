using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// Chooses what the arms of a rigged actor do now, as far as the fight leaves it to them (<see cref="RigFight"/>). A
/// blow comes before the bow in use, and both come before the bag, eating, reaching, a bow that is still up, and camp
/// work. A blow keeps the weapon it began with: hands that change in the middle of it do not turn it into another one.
/// Only a second hand that joins the blow of the first one makes it the blow of both.
/// </summary>
internal sealed class RigHands
{
    internal RigHands(RigFacts facts)
    {
        _facts = facts;
        _bag = new RigBag(facts: facts);
    }

    /// <summary>
    /// Chooses the action. The blow is the moment from which the running strike shows, or null when it does not show.
    /// </summary>
    internal RigAct? Choose(EquipmentProjectionSubject subject, long elapsed, RigAim aim, string? work, double? blow)
    {
        RigAct? bag = _bag.Advance(subject: subject, elapsed: elapsed);
        _food = Food(item: subject.Right.Item) ?? Food(item: subject.Left.Item)
                ?? (subject.EatAt.HasValue ? _food : null);
        if (blow is { } begins && subject.StrikeAt is { } strike && !aim.Raised && Strike(subject: subject,
                start: strike, age: elapsed - begins, span: (subject.StrikeUntil ?? begins) - begins) is { } struck)
        {
            return struck;
        }

        if (aim.Busy)
        {
            return Bow(subject: subject, aim: aim);
        }

        if (bag is not null)
        {
            return bag;
        }

        if (subject.EatAt is { } eat && Showing(at: eat, elapsed: elapsed, span: EatMilliseconds))
        {
            double seek = (elapsed - eat) / EatMilliseconds;
            return new RigAct(clip: RigNames.Eat, seek: seek)
            {
                HideRight = true,
                Food = seek is > FoodFrom and < FoodUntil ? _food ?? Fruit : null,
            };
        }

        if (subject.ReachAt is { } reach && Showing(at: reach, elapsed: elapsed, span: ReachMilliseconds))
        {
            return new RigAct(clip: RigNames.Reach, seek: (elapsed - reach) / ReachMilliseconds)
            {
                Into = 0.08,
                HideRight = true,
            };
        }

        return aim.Raised ? Bow(subject: subject, aim: aim)
                : Work(work: work, left: subject.Left.Item, still: subject.Movement is "idle", elapsed: elapsed);
    }

    private const double EatMilliseconds = 1000;
    private const double ReachMilliseconds = 600;
    private const double FoodFrom = 0.06;
    private const double FoodUntil = 0.62;
    private const double SpitContact = 0.6;
    private const double SpitMilliseconds = 700;
    private const string Fruit = "IT-09";
    private const string HammerItem = "IT-25";

    private readonly RigFacts _facts;
    private readonly RigBag _bag;

    /// <summary>The food a hand held last: a bite that uses it up still shows it.</summary>
    private string? _food;

    /// <summary>
    /// The start and the hand of the running blow, what it is, and the blow of the left hand that follows it when
    /// both hands struck together without a clip in common.
    /// </summary>
    private (double At, string? Hand, (string Clip, string Style) First, (string Clip, string Style)? Then)? _blow;

    /// <summary>
    /// Gets the blow or the spit of a running strike. A strike with an aim but without a bow is the spit of a zombie; a
    /// survivor has only put away the bow it shot with, which shows no blow. The blow of a zombie winds up, and one
    /// without a wind-up was cancelled. The stand-in of a test strikes as a person does.
    /// </summary>
    private RigAct? Strike(EquipmentProjectionSubject subject, double start, double age, double span)
    {
        if (subject.Aim.HasValue)
        {
            return subject.Hostile ? Spit(age: age) : null;
        }

        if (subject is { Hostile: true, StandIn: false, WindUp: null })
        {
            return null;
        }

        if (_blow is not { } blow || blow.At != start
                || !StringComparer.Ordinal.Equals(x: blow.Hand, y: subject.StrikeHand))
        {
            int number = subject.StrikeTurn ?? subject.Strike;
            blow = (start, subject.StrikeHand, RigStrike.Choose(left: subject.Left, right: subject.Right,
                    strike: number, hand: subject.StrikeHand), RigStrike.Follow(left: subject.Left,
                            right: subject.Right, strike: number, hand: subject.StrikeHand));
            _blow = blow;
        }

        (string clip, string style) = blow.First;
        if (subject is { Hostile: true, WindUp: { } windUp })
        {
            return RigStrike.WindUp(clip: clip, style: style, age: age, span: span, lands: windUp.LandsAt - start,
                    facts: _facts);
        }

        if (blow.Then is { } then && age >= RigStrike.FollowMilliseconds)
        {
            (clip, style) = then;
            age -= RigStrike.FollowMilliseconds;
            span -= RigStrike.FollowMilliseconds;
        }

        return RigStrike.Act(clip: clip, style: style, age: age, span: span, facts: _facts);
    }

    /// <summary>
    /// Gets the clip of the camp work. While the tool of the work shows, no hand shows the same tool a second time:
    /// hammering puts the right hand away and the left hand too when it holds a hammer, usable or broken; chopping
    /// puts both hands away.
    /// </summary>
    private RigAct? Work(string? work, string left, bool still, long elapsed)
    {
        return work switch
        {
            "Carry" => Repeat(clip: RigNames.Carry, seconds: RigNames.CarrySeconds, elapsed: elapsed) with
            {
                HideLeft = true,
                HideRight = true,
            },
            "Build" or "Repair" when still => Repeat(clip: RigNames.Hammer, seconds: 1, elapsed: elapsed) with
            {
                Tool = RigNames.Hammer,
                HideLeft = left is HammerItem,
                HideRight = true,
            },
            "Chop" when still => Repeat(clip: RigNames.Chop, seconds: 1, elapsed: elapsed) with
            {
                Tool = RigNames.Axe,
                HideLeft = true,
                HideRight = true,
            },
            "Gather" when still => Kneel(clip: RigNames.Gather, seconds: RigNames.GatherSeconds, elapsed: elapsed),
            "Forage" when still => Kneel(clip: RigNames.Forage, seconds: RigNames.ForageSeconds, elapsed: elapsed),
            _ => null,
        };
    }

    /// <summary>
    /// Gets a work clip that repeats, at the actor's own point in it, so that workers do not move in step.
    /// </summary>
    private RigAct Repeat(string clip, double seconds, long elapsed)
    {
        return new RigAct(clip: clip, seek: ((elapsed / 1000.0) + (_facts.Offset * seconds)) % seconds);
    }

    /// <summary>Gets a work clip on one knee. The hands are needed, so what they held is put away.</summary>
    private RigAct Kneel(string clip, double seconds, long elapsed)
    {
        return Repeat(clip: clip, seconds: seconds, elapsed: elapsed) with
        {
            Into = 0.3,
            Out = 0.3,
            HideLeft = true,
            HideRight = true,
        };
    }

    private static bool Showing(double at, long elapsed, double span)
    {
        return elapsed >= at && elapsed - at < span;
    }

    private static string? Food(string item)
    {
        return item is "IT-08" or "IT-09" or "IT-10" or "IT-28" ? item : null;
    }

    /// <summary>
    /// The bow comes up quickly for a draw and in one or two frames for a shot nobody saw coming; it sinks slowly.
    /// </summary>
    private static RigAct Bow(EquipmentProjectionSubject subject, RigAim aim)
    {
        return new RigAct(clip: subject.Right.Item is "IT-07" ? RigNames.BowFront : RigNames.BowBack, seek: aim.Seek)
        {
            Into = subject.StrikeAt.HasValue ? 0.03 : 0.14,
            Out = 0.32,
        };
    }

    /// <summary>A natural ranged attack leaves the mouth at the start of its interval, like every hit.</summary>
    private static RigAct Spit(double age)
    {
        double seek = age < RigStrike.LeadMilliseconds
                ? SpitContact - (0.1 * (1 - (Math.Max(val1: 0, val2: age) / RigStrike.LeadMilliseconds)))
                : SpitContact + ((1 - SpitContact) * (age - RigStrike.LeadMilliseconds) / SpitMilliseconds);
        return new RigAct(clip: RigNames.Spit, seek: Math.Min(val1: 1, val2: seek)) { Into = 0.04 };
    }
}
