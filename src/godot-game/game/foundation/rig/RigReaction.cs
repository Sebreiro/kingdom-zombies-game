using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// What a blow does to a rigged actor that stays on its feet. The kind and the side of the last public hit choose the
/// reaction: a punch throws the head back, a thrust or a kick folds the body, a swing turns the shoulders, and a blow
/// from behind drives the chest forward. A heavy blow does it more. An arrow, a spit and a loss of health without a
/// blow keep the plain flinch, and the two never show together.
/// <para>
/// A blow that makes the actor stagger plays one of two stumbles. The number of the hit chooses it, so the two take
/// turns, and each actor begins with one of its own. Its first moments are the reaction, so no other one lies over
/// it. After a blow from behind the chest is driven forward first, and then the second half of a stumble shows, in
/// which the body catches itself on its front leg. The host publishes only the last hit, so the stumble is remembered
/// here: a weaker hit does not end it, only its own end, a newer stumble or a fall does.
/// </para>
/// </summary>
internal sealed class RigReaction
{
    /// <summary>How long a hit shows.</summary>
    internal const double Milliseconds = 300;

    internal RigReaction(double offset)
    {
        _first = (int)(offset * 1000) & 1;
    }

    internal double Head { get; private set; }
    internal double Fold { get; private set; }
    internal double Turn { get; private set; }
    internal double Back { get; private set; }

    /// <summary>Gets how far the plain flinch shows.</summary>
    internal double Flinch { get; private set; }

    /// <summary>Gets whether the face shows the pain of a hit.</summary>
    internal bool Pain => Flinch + Head + Fold + Turn + Back > 0;

    /// <summary>
    /// Moves on to a moment. A reaction that a new hit interrupts fades out beside the new one. The share is what the
    /// ground leaves of the reactions.
    /// </summary>
    internal void Advance(EquipmentProjectionSubject subject, long elapsed, double delta, double share)
    {
        _stumble = subject.Hit is null || subject.Fall is not null ? null
                : subject.Hit.Effect is "stagger" ? subject.Hit : _stumble;
        double fade = delta * FadeRate;
        double pulse = 0;
        string? kind = null;
        if (subject.Hit is { } hit && hit.Kind is not ("arrow" or "spit"))
        {
            bool behind = hit.Side != subject.Facing;
            kind = behind ? Behind : hit.Kind;
            pulse = share * Pulse(age: elapsed - hit.At) * (hit.Effect is "none" ? hit.Heavy ? HeavyPeak
                    : hit.Kind is RigNames.Kick ? KickPeak : PlainPeak : behind ? 1 : 0);
        }

        Head = Follow(shown: Head, wanted: kind is RigNames.Punch ? pulse : 0, fade: fade);
        Fold = Follow(shown: Fold, wanted: kind is RigNames.Thrust or RigNames.Kick ? pulse : 0, fade: fade);
        Turn = Follow(shown: Turn, wanted: kind is RigNames.Swing ? pulse : 0, fade: fade);
        Back = Follow(shown: Back, wanted: kind is Behind ? pulse : 0, fade: fade);
        Flinch = subject.FlinchAt is { } at && (kind is null || subject.Hit?.At < at)
                ? share * Pulse(age: elapsed - at) : 0;
    }

    /// <summary>
    /// Gets how long the drawn body answers to a hit, in milliseconds: a stumble by its push, and every other hit for a
    /// reaction. A fall has its own times.
    /// </summary>
    internal static double Length(EquipmentProjectionHit hit)
    {
        return hit.Effect is "stagger" ? Math.Clamp(value: hit.Push * MillisecondsPerTenth, min: ShortestMilliseconds,
                max: RigNames.StaggerSeconds * 1000) : Milliseconds;
    }

    /// <summary>
    /// Gets the stumble at a moment, or null. <see cref="Advance"/> takes the hits of that moment before.
    /// </summary>
    internal RigAct? Stagger(int facing, long elapsed)
    {
        if (_stumble is not { } blow)
        {
            return null;
        }

        double age = elapsed - blow.At;
        double length = Length(hit: blow);
        if (age < 0 || age >= length)
        {
            return null;
        }

        bool behind = blow.Side != facing;
        double seek = behind ? ForwardSeconds + ((RigNames.StaggerSeconds - ForwardSeconds) * age / length)
                : age / 1000;
        return new RigAct(clip: behind || ((blow.Number + _first) & 1) != 0 ? "stagger_b" : "stagger_a", seek: seek)
        {
            Into = 0.06,
            Out = 0.2,
        };
    }

    /// <summary>
    /// Gets the share of a reaction at an age in milliseconds. The blow of a person counts at the start of its
    /// interval, and the drawn blow lands a few frames later; the body answers at its peak just after that.
    /// </summary>
    internal static double Pulse(double age)
    {
        if (age is <= Delay or >= Milliseconds)
        {
            return 0;
        }

        return age < Peak ? (age - Delay) / (Peak - Delay) : 1 - ((age - Peak) / (Milliseconds - Peak));
    }

    private const string Behind = "behind";
    private const double Delay = 20;
    private const double Peak = 70;
    private const double PlainPeak = 0.9;
    private const double HeavyPeak = 1.25;
    private const double KickPeak = 0.6;

    /// <summary>How fast a reaction goes that a new hit interrupts.</summary>
    private const double FadeRate = 10;

    /// <summary>
    /// The time of a stumble for each tenth of a unit of the push. The host counts 150 ms and pushes by 0.4 units for
    /// each point of force that is too much.
    /// </summary>
    private const double MillisecondsPerTenth = 37.5;

    /// <summary>The second of the stumble from which the body is bent forward over its front leg.</summary>
    private const double ForwardSeconds = 0.34;

    /// <summary>A shorter stumble would end before anybody sees it.</summary>
    private const double ShortestMilliseconds = 420;

    private readonly int _first;

    /// <summary>The last hit that made the actor stagger, while the host publishes it or a later one.</summary>
    private EquipmentProjectionHit? _stumble;

    private static double Follow(double shown, double wanted, double fade)
    {
        return Math.Max(val1: wanted, val2: shown - fade);
    }
}
