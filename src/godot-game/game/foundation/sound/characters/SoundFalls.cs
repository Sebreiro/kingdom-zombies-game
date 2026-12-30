using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// A living character that is thrown down: the thud when the drawn body meets the ground, and the breath or the snarl
/// with which it starts to get up. Both follow the run time of the fall, so they wait with a run that stands still, and
/// a character that dies on the ground does not get up.
/// </summary>
internal static class SoundFalls
{
    /// <summary>The time in which the drawn body gets up, which ends when it acts again.</summary>
    internal const double RiseMilliseconds = 600;

    internal static void Hear(SoundSheet sheet, EquipmentProjectionSubject actor, EquipmentProjectionSubject before)
    {
        if (actor.Fall is not { } fall)
        {
            return;
        }

        bool fresh = before.Fall?.At != fall.At;
        double thud = fall.At + Ground(clip: sheet.Scene.FallClip(arg: actor)) - ThudMilliseconds;
        if (sheet.Reached(moment: thud, fresh: fresh) is { } late and <= ThudMilliseconds)
        {
            sheet.Say(actor: actor, cue: "fall.body", skip: late / 1_000);
        }

        if (sheet.Reached(moment: fall.Until - RiseMilliseconds, fresh: fresh) is <= LateRiseMilliseconds)
        {
            sheet.Say(actor: actor, cue: actor.Hostile ? "zombie.rise" : "effort.rise");
        }
    }

    /// <summary>
    /// Gets the milliseconds from the start of a fall until the drawn body strikes the ground: its back, its hip, its
    /// seat, its knees and hands, or its whole front. They are measured on the clips of the rig generator. Without the
    /// name of the clip it is the middle of all of them, at most 55 ms from each.
    /// </summary>
    internal static double Ground(string? clip)
    {
        return clip switch
        {
            "fall_back_a" => 370,
            "fall_back_b" => 300,
            "fall_back_c" => 260,
            "fall_front_a" => 290,
            "fall_front_b" => 350,
            _ => 315,
        };
    }

    /// <summary>The time from the start of the sound to its thud.</summary>
    private const double ThudMilliseconds = 70;

    /// <summary>A guest that hears of the fall later than this stays silent: the body is half up by then.</summary>
    private const double LateRiseMilliseconds = 200;
}
