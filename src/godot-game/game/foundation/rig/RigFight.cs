using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// Decides which action of a fight a rigged actor shows. This is the order, the first one wins:
/// <list type="number">
/// <item>down: the fall, the lying body and the rise (<see cref="RigTumble"/>);</item>
/// <item>the heavy blow and the kick of a player, and the strike, as long as they began after the last blow that
/// shook the actor: the host lets nobody strike who still staggers, so such a blow tells that it found its feet;</item>
/// <item>the stumble (<see cref="RigReaction"/>). It ends every blow that began before it, and that one does not come
/// back;</item>
/// <item>the bow, the bag, eating, reaching and camp work (<see cref="RigHands"/>).</item>
/// </list>
/// Of a kick and a strike the later one shows. A kick or a strike of the other hand also shows in the middle of a heavy
/// blow that winds up, and then the arm goes back to its place; but nothing takes the moments around the landing from
/// the heavy blow, and a blow that begins in them shows right after it.
/// <para>
/// The reactions to a hit and the wounds are layers over all of these. They make way for the ground, and a hand that
/// acts does not press on a wound (<see cref="RigWounds"/>). Every layer fades, and <see cref="RigMix"/> softens the
/// change from one action to another.
/// </para>
/// </summary>
internal sealed class RigFight
{
    internal RigFight(RigFacts facts)
    {
        _facts = facts;
        _hands = new RigHands(facts: facts);
        Tumble = new RigTumble(offset: facts.Offset);
        Reaction = new RigReaction(offset: facts.Offset);
    }

    internal RigTumble Tumble { get; }
    internal RigReaction Reaction { get; }

    /// <summary>Gets how far a dead body rears up for its blow. A cancelled blow lets it sink.</summary>
    internal double WindUp { get; private set; }

    /// <summary>Gets whether the face shows pain: of a hit, a stumble or a fall.</summary>
    internal bool Pain { get; private set; }

    /// <summary>
    /// Chooses the action. The caller moves <see cref="Tumble"/> on before, because the legs need it too, and gives the
    /// action of the ground.
    /// </summary>
    internal RigAct? Choose(EquipmentProjectionSubject subject, long elapsed, double delta, RigAim aim, string? work,
            RigAct? ground)
    {
        if (ground is not null)
        {
            _shakenAt = elapsed;
        }
        else if (subject.Hit is { Effect: "stagger" } hit && hit.At <= elapsed)
        {
            _shakenAt = Math.Max(val1: _shakenAt, val2: hit.At);
        }

        Reaction.Advance(subject: subject, elapsed: elapsed, delta: delta, share: 1 - Tumble.Down);
        (RigAct? special, double? blow) = Blow(subject: subject, elapsed: elapsed);
        RigAct? stumble = special is null && blow is null
                ? Reaction.Stagger(hit: subject.Hit, facing: subject.Facing, elapsed: elapsed) : null;
        RigAct? plain = _hands.Choose(subject: subject, elapsed: elapsed, aim: aim, work: work, blow: blow);
        Pain = ground is not null || stumble is not null || Reaction.Pain;
        RigAct? act = ground ?? special ?? stumble ?? plain;
        WindUp = Math.Max(val1: act?.WindUp ?? 0, val2: WindUp - (delta * SinkRate));
        return act;
    }

    /// <summary>The time around the landing of a heavy blow that nothing takes from it.</summary>
    private const double BeforeMilliseconds = 120;
    private const double AfterMilliseconds = 130;
    private const double SinkRate = 10;

    private readonly RigFacts _facts;
    private readonly RigHands _hands;

    /// <summary>The last moment in which the ground had the actor or a blow made it stagger.</summary>
    private double _shakenAt = double.NegativeInfinity;

    /// <summary>The beginning of the heavy blow and its style: hands that change do not change it.</summary>
    private (double At, string Style)? _heavy;

    /// <summary>
    /// Gets the heavy blow or the kick to show, or the moment from which the running strike shows.
    /// </summary>
    private (RigAct? special, double? strike) Blow(EquipmentProjectionSubject subject, long elapsed)
    {
        double? strike = subject.StrikeAt > _shakenAt && !subject.StrikeHeavy ? subject.StrikeAt : null;
        double? kick = subject.ShoveAt > _shakenAt ? subject.ShoveAt : null;
        bool stands = subject.Movement is "idle";
        if (subject.WindUp is { Hand: { } hand } heavy && heavy.At > _shakenAt)
        {
            RigAct? act = Heavy(subject: subject, blow: heavy, hand: hand, elapsed: elapsed);
            double busy = heavy.LandsAt - BeforeMilliseconds;
            strike = Beside(start: strike, blow: heavy, busy: busy, elapsed: elapsed);
            kick = Beside(start: kick, blow: heavy, busy: busy, elapsed: elapsed);
            if (act is not null && strike is null && Kick(start: kick, stands: stands, elapsed: elapsed) is null)
            {
                return (act, null);
            }
        }

        return kick is not null && !(strike > kick) && Kick(start: kick, stands: stands, elapsed: elapsed) is { } leg
                ? (leg, null) : (null, strike);
    }

    private RigAct? Heavy(EquipmentProjectionSubject subject, EquipmentProjectionWindUp blow, string hand,
            long elapsed)
    {
        if (_heavy is not { } known || known.At != blow.At)
        {
            known = (blow.At, RigStrike.Style(hand: hand is "left" ? subject.Left : subject.Right) ?? RigNames.Punch);
            _heavy = known;
        }

        return RigBlows.Heavy(hand: hand, style: known.Style, age: elapsed - blow.At, lands: blow.LandsAt - blow.At,
                facts: _facts);
    }

    private RigAct? Kick(double? start, bool stands, long elapsed)
    {
        return start is { } at ? RigBlows.Kick(age: elapsed - at, stands: stands, facts: _facts) : null;
    }

    /// <summary>
    /// Gets from when a kick or a strike shows beside a heavy blow, or null while the heavy blow shows alone.
    /// </summary>
    private static double? Beside(double? start, EquipmentProjectionWindUp blow, double busy, long elapsed)
    {
        double free = blow.LandsAt + AfterMilliseconds;
        return start is not { } at || at <= blow.At || at < busy && elapsed >= busy ? null
                : at < busy ? at : elapsed < free ? null : Math.Max(val1: at, val2: free);
    }
}
