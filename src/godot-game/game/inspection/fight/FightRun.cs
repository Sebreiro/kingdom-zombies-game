using System;
using System.Globalization;
using System.IO;
using KingdomZombies.Foundation.Rig;
using KingdomZombies.Foundation.World;

namespace KingdomZombies.Inspection.Fight;

/// <summary>
/// One playing of a situation: its names, its moments on the clock of the run and its length. Each playing has names
/// of its own, so its figures start fresh. The rig chooses a stumble, a fall and a rise by the name and the moment, so
/// a situation that asks for one of them begins at the first moment that gives it.
/// </summary>
internal sealed class FightRun
{
    /// <summary>
    /// Plans a playing. The number names its figures, and <paramref name="from"/> is the earliest time of its start.
    /// </summary>
    internal FightRun(FightSituation situation, FightOutcome outcome, int number, long from)
    {
        Situation = situation;
        Outcome = outcome;
        string suffix = number.ToString(provider: CultureInfo.InvariantCulture);
        Striker = "striker-" + suffix;
        Target = "target-" + suffix;
        double offset = RigBodies.Hash(text: FoundationActorNode.Name(actorId: Target)) % 1000 / 1000.0;
        Hit = situation.Clip is not "stagger_b" ^ ((int)(offset * 1000) & 1) != 0 ? 2 : 1;
        From = from;
        while (outcome.Down > 0 && !Shows(offset: offset))
        {
            From++;
            if (From - from > Tries)
            {
                throw new InvalidDataException(message: "FIGHT_VARIANT " + situation.Id);
            }
        }
    }

    internal FightSituation Situation { get; }

    internal FightOutcome Outcome { get; }

    /// <summary>Gets the actor ID of the striker.</summary>
    internal string Striker { get; }

    /// <summary>Gets the actor ID of the target.</summary>
    internal string Target { get; }

    /// <summary>Gets the number of the hit, which chooses the stumble.</summary>
    internal int Hit { get; }

    /// <summary>Gets the time of the run at which the playing starts.</summary>
    internal long From { get; private set; }

    /// <summary>Gets the time at which the blow begins.</summary>
    internal long Begins => From + Lead;

    /// <summary>Gets the time at which the blow lands.</summary>
    internal long Lands => Begins + Outcome.WindUp;

    /// <summary>Gets the length of the playing in milliseconds.</summary>
    internal int Length => Situation.Striker is null ? Calm : Lead + Math.Max(val1: Outcome.Interval,
            val2: Outcome.WindUp + Math.Max(val1: Outcome.Down, val2: Situation.Kills ? Dying : Reacting)) + Tail;

    private const int Lead = 600;
    private const int Tail = 900;
    private const int Calm = 4000;
    private const int Reacting = 800;
    private const int Dying = 2500;
    private const int Tries = 5000;

    private bool Shows(double offset)
    {
        bool front = Situation.Striker is { } striker
                && Math.Sign(value: striker.X - Situation.Target.X) == Situation.Target.Facing;
        (string down, string up) = RigTumble.Clips(at: Lands, front: front, offset: offset);
        return (Situation.Clip is null || StringComparer.Ordinal.Equals(x: down, y: Situation.Clip))
                && (Situation.Rise is null || StringComparer.Ordinal.Equals(x: up, y: Situation.Rise));
    }
}
