using System;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The blows of a player that have clips in seconds: the heavy blow of a hand and the kick. The heavy blow winds up,
/// creeps back while the host counts the wind-up, and lands when the host says. The kick counts at once on the host, so
/// it begins with the knee up and lands with the lead of every strike.
/// </summary>
internal static class RigBlows
{
    /// <summary>Gets the heavy blow of a hand at its age, or null when it is over.</summary>
    internal static RigAct? Heavy(string hand, string style, double age, double lands, RigFacts facts)
    {
        double seek = HeavySeek(age: age / 1000, lands: lands / 1000, facts: facts);
        return seek >= RigNames.HeavySeconds - GuardSeconds ? null
                : new RigAct(clip: "heavy_" + hand + "_" + style, seek: seek) { Into = 0.08, Out = 0.2 };
    }

    /// <summary>Gets the kick at its age, or null when it is over.</summary>
    internal static RigAct? Kick(double age, bool stands, RigFacts facts)
    {
        if (age < 0 || age >= (stands ? KickMilliseconds : MovingKickMilliseconds))
        {
            return null;
        }

        double lead = RigStrike.LeadMilliseconds;
        double after = Math.Max(val1: 0, val2: age - lead - BiteMilliseconds) / 1000;
        double seek = age < lead ? facts.Chamber + ((facts.Kick - facts.Chamber) * (age / lead))
                : Math.Min(val1: RigNames.KickSeconds, val2: facts.Kick + after);
        return new RigAct(clip: RigNames.Kick, seek: seek) { Whole = true, Into = 0.03, Out = 0.16 };
    }

    /// <summary>The end of the clip of a heavy blow is a guard that stands, and the way there can be faster.</summary>
    private const double GuardSeconds = 0.12;

    /// <summary>The time in which the sole stays on what it met.</summary>
    private const double BiteMilliseconds = 40;
    private const double KickMilliseconds = 650;

    /// <summary>The leg of somebody who moves comes down into the next step.</summary>
    private const double MovingKickMilliseconds = 330;

    private static double HeavySeek(double age, double lands, RigFacts facts)
    {
        (double from, double until) = facts.Held;
        double swing = facts.Heavy - until;
        if (age >= lands)
        {
            return facts.Heavy + age - lands;
        }

        if (lands <= facts.Heavy)
        {
            return facts.Heavy * Math.Max(val1: 0, val2: age) / lands;
        }

        double loose = lands - swing;
        if (age < from)
        {
            return Math.Max(val1: 0, val2: age);
        }

        return age < loose ? from + ((until - from) * (age - from) / (loose - from)) : until + age - loose;
    }
}
