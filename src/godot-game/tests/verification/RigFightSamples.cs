using System.Collections.Generic;
using System.Linq;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;
using static KingdomZombies.Verification.Tests.RigSamples;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The published states of a fight that the tests of the drawn fight share. Every fight begins at
/// <see cref="Start"/>, and the actor looks to the right.
/// </summary>
internal static class RigFightSamples
{
    internal const long Start = 1000;

    internal static readonly EquipmentProjectionLayer Bat = Layer(slot: "right", item: "IT-06");
    internal static readonly EquipmentProjectionLayer Knife = Layer(slot: "left", item: "IT-03");

    /// <summary>Gets an actor with a fight state; what is left out is not published.</summary>
    internal static EquipmentProjectionSubject Fighter(bool hostile = false, string movement = "idle", double x = 0,
            EquipmentProjectionLayer? right = null, EquipmentProjectionLayer? left = null, double? strike = null,
            (string name, int turn)? hand = null, EquipmentProjectionWindUp? windUp = null, bool heavy = false,
            double? shove = null, EquipmentProjectionHit? hit = null, EquipmentProjectionFall? fall = null,
            double? flinch = null, bool hurt = false, bool standIn = false)
    {
        EquipmentProjectionLayer[] held = [.. new[] { left, right }.OfType<EquipmentProjectionLayer>()];
        EquipmentProjectionSubject actor = Actor(movement: movement, x: x, layers: [.. held], hostile: hostile);
        return new EquipmentProjectionSubject(id: actor.Id, body: hostile ? "CH-02" : "CH-01", at: actor.At, facing: 1,
                layers: actor.Layers, crowned: false, hostile: hostile, movement: movement, strikeAt: strike,
                strikeUntil: strike + 1200, flinchAt: flinch)
        {
            Stamina = 100,
            StandIn = standIn,
            Strike = 1,
            StrikeHand = hand?.name,
            StrikeTurn = hand?.turn,
            StrikeHeavy = heavy,
            WindUp = windUp,
            ShoveAt = shove,
            Hit = hit,
            Fall = fall,
            Hurt = hurt,
        };
    }

    internal static EquipmentProjectionHit Hit(string kind = "swing", int side = 1, string effect = "none",
            bool heavy = false, int push = 0, int number = 1, double at = Start)
    {
        return new EquipmentProjectionHit
        {
            At = at,
            Kind = kind,
            Heavy = heavy,
            Side = side,
            Effect = effect,
            Push = push,
            Number = number,
        };
    }

    internal static EquipmentProjectionFall Fall(int side = 1, double at = Start, double lasts = 1400)
    {
        return new EquipmentProjectionFall { At = at, Until = at + lasts, Side = side };
    }

    internal static EquipmentProjectionWindUp WindUp(double lands, string? hand = null, double at = Start)
    {
        return new EquipmentProjectionWindUp { At = at, LandsAt = at + lands, Hand = hand };
    }

    /// <summary>
    /// Plays an actor that is at peace before the start, and gets the frames by their time, in steps of 10 ms.
    /// </summary>
    internal static Dictionary<long, RigFrame> Show(System.Func<long, EquipmentProjectionSubject> fight,
            long until = 3500, bool hostile = false, double offset = 0)
    {
        List<RigFrame> frames = Play(motion: Motion(offset: offset), from: 0, until: until, step: 10,
                actor: time => time < Start ? Fighter(hostile: hostile) : fight(arg: time));
        return frames.Select(selector: (frame, index) => (frame, time: index * 10L))
                .ToDictionary(keySelector: pair => pair.time, elementSelector: pair => pair.frame);
    }
}
