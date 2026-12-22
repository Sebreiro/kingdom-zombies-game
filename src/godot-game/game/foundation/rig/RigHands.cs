using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// Chooses what the arms of a rigged actor do now. A blow comes before the bow in use, and both come before the bag,
/// eating, reaching, a bow that is still up, and camp work.
/// </summary>
internal sealed class RigHands
{
    internal RigHands(RigFacts facts)
    {
        _facts = facts;
        _bag = new RigBag(facts: facts);
    }

    internal RigAct? Choose(EquipmentProjectionSubject subject, long elapsed, RigAim aim, string? work)
    {
        RigAct? bag = _bag.Advance(subject: subject, elapsed: elapsed);
        _food = Food(item: subject.Right.Item) ?? Food(item: subject.Left.Item)
                ?? (subject.EatAt.HasValue ? _food : null);
        if (subject.StrikeAt is { } strike && !aim.Raised)
        {
            double until = subject.StrikeUntil ?? strike;
            return subject.Aim.HasValue ? Spit(age: elapsed - strike)
                    : RigStrike.Act(subject: subject, start: strike, until: until, elapsed: elapsed, facts: _facts);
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
                : Work(work: work, still: subject.Movement is "idle", elapsed: elapsed);
    }

    private const double EatMilliseconds = 1000;
    private const double ReachMilliseconds = 600;
    private const double FoodFrom = 0.06;
    private const double FoodUntil = 0.62;
    private const double SpitContact = 0.6;
    private const double SpitMilliseconds = 700;
    private const string Fruit = "IT-09";

    private readonly RigFacts _facts;
    private readonly RigBag _bag;

    /// <summary>The food a hand held last: a bite that uses it up still shows it.</summary>
    private string? _food;

    private static bool Showing(double at, long elapsed, double span)
    {
        return elapsed >= at && elapsed - at < span;
    }

    private static string? Food(string item)
    {
        return item is "IT-08" or "IT-09" or "IT-10" ? item : null;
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

    private static RigAct? Work(string? work, bool still, long elapsed)
    {
        double seconds = elapsed / 1000.0;
        return work switch
        {
            "Carry" => new RigAct(clip: RigNames.Carry, seek: seconds % RigNames.CarrySeconds)
            {
                HideLeft = true,
                HideRight = true,
            },
            "Build" or "Repair" when still => new RigAct(clip: RigNames.Hammer, seek: seconds % 1)
            {
                Tool = RigNames.Hammer,
                HideRight = true,
            },
            "Chop" when still => new RigAct(clip: RigNames.Chop, seek: seconds % 1)
            {
                Tool = RigNames.Axe,
                HideLeft = true,
                HideRight = true,
            },
            "Gather" when still => new RigAct(clip: RigNames.Gather, seek: seconds % RigNames.GatherSeconds)
            {
                Into = 0.3,
                Out = 0.3,
                HideLeft = true,
                HideRight = true,
            },
            _ => null,
        };
    }
}
