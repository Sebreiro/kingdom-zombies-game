using System;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Foundation.Inventory;

internal sealed class EquipmentProjectionSubject
{
    internal EquipmentProjectionSubject(string id, string body, (double x, double y) at, int facing,
            ImmutableArray<EquipmentProjectionLayer> layers, bool crowned, bool hostile, string movement,
            double? strikeAt = null, double? strikeUntil = null, (double x, double y)? aim = null,
            double? flinchAt = null, bool arrowReady = false, double? diedAt = null)
    {
        Id = id;
        Body = body;
        At = at;
        Facing = facing;
        Layers = layers;
        Crowned = crowned;
        Hostile = hostile;
        Movement = movement;
        StrikeAt = strikeAt;
        StrikeUntil = strikeUntil;
        Aim = aim;
        FlinchAt = flinchAt;
        ArrowReady = arrowReady;
        DiedAt = diedAt;
    }

    internal string Id { get; }
    internal string Body { get; }
    internal (double x, double y) At { get; }
    internal int Facing { get; }
    internal ImmutableArray<EquipmentProjectionLayer> Layers { get; }
    internal bool Crowned { get; }
    internal bool Hostile { get; }
    internal string Movement { get; }
    internal double? StrikeAt { get; }
    internal double? StrikeUntil { get; }
    internal (double x, double y)? Aim { get; }
    internal double? FlinchAt { get; }
    internal bool ArrowReady { get; }
    internal double? DiedAt { get; }

    /// <summary>Gets the archetype of a living or dead zombie; none for a survivor and for a test stand-in.</summary>
    internal string? Archetype { get; init; }

    /// <summary>
    /// Gets whether this is the hostile stand-in of a test: a hostile among the actors of the run, where no zombie is.
    /// It strikes as a person does, at once and without a wind-up, while every melee blow of a zombie winds up.
    /// </summary>
    internal bool StandIn { get; init; }

    /// <summary>
    /// Gets the start of the running bow draw; it can lie ahead while the arm recovers from the last shot. The aim
    /// then is the aim of the draw.
    /// </summary>
    internal double? DrawAt { get; init; }

    /// <summary>Gets the time when the running draw is full.</summary>
    internal double? DrawUntil { get; init; }

    /// <summary>Gets when the bag was last opened or closed; none when it never was.</summary>
    internal double? BagAt { get; init; }

    internal bool BagOpen { get; init; }

    /// <summary>Gets the start of the eating gesture while it shows, 1 s.</summary>
    internal double? EatAt { get; init; }

    /// <summary>Gets the start of the reaching gesture while it shows, 0.6 s.</summary>
    internal double? ReachAt { get; init; }

    /// <summary>
    /// Gets how many melee strikes were accepted so far. It chooses the hand and the blow, so every computer shows the
    /// same; it starts again far below zero after the highest number.
    /// </summary>
    internal int Strike { get; init; }

    /// <summary>
    /// Gets the hand of the running strike: "left" or "right" for a hand that a player used on its own, "both" when
    /// the two followed each other so closely that they count as one blow. None means the attack of the whole body,
    /// where the held things and the number of the strike choose the blow.
    /// </summary>
    internal string? StrikeHand { get; init; }

    /// <summary>
    /// Gets the number of the running strike among the melee strikes of its hand; none for the attack of the whole
    /// body. It chooses the blow of that hand, so a hand that strikes again and again changes its blow each time.
    /// </summary>
    internal int? StrikeTurn { get; init; }

    /// <summary>
    /// Gets whether the running strike is a heavy blow of its hand. Its picture then comes from <see cref="WindUp"/>
    /// alone, and without one the blow was cancelled.
    /// </summary>
    internal bool StrikeHeavy { get; init; }

    /// <summary>
    /// Gets the blow that winds up or that landed a moment ago, of a zombie or the heavy blow of a player; none when
    /// there is none or when it was cancelled. A heavy blow stays here while the other hand strikes.
    /// </summary>
    internal EquipmentProjectionWindUp? WindUp { get; init; }

    /// <summary>Gets when the character kicked, until it can kick again; none for a zombie.</summary>
    internal double? ShoveAt { get; init; }

    /// <summary>Gets the last hit while it shows, 1 s; none for a body.</summary>
    internal EquipmentProjectionHit? Hit { get; init; }

    /// <summary>Gets the fall of a character that lies on the ground or gets up; none for a body.</summary>
    internal EquipmentProjectionFall? Fall { get; init; }

    /// <summary>
    /// Gets whether a living character has so little health that everybody sees it. The health itself stays private.
    /// </summary>
    internal bool Hurt { get; init; }

    /// <summary>
    /// Gets how far a push moved the drawn body since the frame before, in subunits. The body does not walk this way.
    /// </summary>
    internal double Driven { get; init; }

    /// <summary>Gets which player controls the character; none for everybody else and for a body.</summary>
    internal string? Binding { get; init; }

    /// <summary>Gets who a body was, a survivor or a zombie; none for a living character.</summary>
    internal string? Survivor { get; init; }

    /// <summary>
    /// Gets the stamina in percent as far as it shows: 100 less the public fatigue, so 100 for everything above half,
    /// then 50 to 0 in steps of 10, and 0 only when it is empty; none for a corpse.
    /// </summary>
    internal int? Stamina { get; init; }

    internal EquipmentProjectionLayer Left => Hand(slot: "left");
    internal EquipmentProjectionLayer Right => Hand(slot: "right");

    /// <summary>Gets the same subject at another place, to which a push drove it by a part of the way.</summary>
    internal EquipmentProjectionSubject Moved((double x, double y) at, double driven = 0)
    {
        return new EquipmentProjectionSubject(id: Id, body: Body, at: at, facing: Facing, layers: Layers,
                crowned: Crowned, hostile: Hostile, movement: Movement, strikeAt: StrikeAt, strikeUntil: StrikeUntil,
                aim: Aim, flinchAt: FlinchAt, arrowReady: ArrowReady, diedAt: DiedAt)
        {
            Binding = Binding,
            DrawAt = DrawAt,
            DrawUntil = DrawUntil,
            BagAt = BagAt,
            BagOpen = BagOpen,
            EatAt = EatAt,
            ReachAt = ReachAt,
            Archetype = Archetype,
            StandIn = StandIn,
            Strike = Strike,
            StrikeHand = StrikeHand,
            StrikeTurn = StrikeTurn,
            StrikeHeavy = StrikeHeavy,
            WindUp = WindUp,
            ShoveAt = ShoveAt,
            Hit = Hit,
            Fall = Fall,
            Hurt = Hurt,
            Driven = driven,
            Survivor = Survivor,
            Stamina = Stamina,
        };
    }

    private EquipmentProjectionLayer Hand(string slot)
    {
        return Layers.FirstOrDefault(predicate: layer => StringComparer.Ordinal.Equals(x: layer.Slot, y: slot))
                ?? new EquipmentProjectionLayer(slot: slot, item: "Empty", broken: false);
    }
}
