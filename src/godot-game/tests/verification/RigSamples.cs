using System.Collections.Generic;
using System.Collections.Immutable;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// The rig numbers and the actors that the rig tests share. The numbers are those of the survivor body.
/// </summary>
internal static class RigSamples
{
    internal const double WalkStride = 1.6;
    internal const double RunStride = 3.4;
    internal const double BackStride = 1.4;
    internal const double Release = RigNames.ReleaseHeightSubunits;

    internal static readonly EquipmentProjectionLayer Bow = Layer(slot: "left", item: "IT-07");
    internal static readonly EquipmentProjectionLayer Arrows = Layer(slot: "right", item: "IT-02");

    internal static RigFacts Facts(double offset = 0)
    {
        return new RigFacts
        {
            Walk = new RigCycle(stride: WalkStride, near: 0, far: 0.5),
            Jog = new RigCycle(stride: 2.3, near: 0, far: 0.5),
            Run = new RigCycle(stride: RunStride, near: 0, far: 0.5),
            Back = new RigCycle(stride: BackStride, near: 0, far: 0.5),
            Punch = 0.18,
            Thrust = 0.18,
            Swing = 0.21,
            DrawnPunch = 0.09,
            DrawnThrust = 0.08,
            DrawnSwing = 0.09,
            Held = (0.2, 0.32),
            Heavy = 0.4,
            Chamber = 0.07,
            Kick = 0.14,
            Second = 0.49,
            PackFront = 0.2,
            PackBack = 0.24,
            Digs = [0.5, 1.2],
            Offset = offset,
        };
    }

    internal static RigMotion Motion(double offset = 0)
    {
        return new RigMotion(facts: Facts(offset: offset));
    }

    internal static EquipmentProjectionLayer Layer(string slot, string item, bool broken = false)
    {
        return new EquipmentProjectionLayer(slot: slot, item: item, broken: broken);
    }

    /// <summary>Plays an actor from one moment to another in steps and gets every frame.</summary>
    internal static List<RigFrame> Play(RigMotion motion, long from, long until,
            System.Func<long, EquipmentProjectionSubject> actor, long step = 16, string? work = null,
            (double x, double y)? cursor = null, (double x, double y)? target = null)
    {
        var frames = new List<RigFrame>();
        for (long elapsed = from; elapsed <= until; elapsed += step)
        {
            frames.Add(item: motion.Advance(subject: actor(arg: elapsed), elapsed: elapsed, cursor: cursor,
                    work: work, target: target));
        }

        return frames;
    }

    internal static EquipmentProjectionSubject Actor(string movement = "idle", double x = 0, double y = 0,
            int facing = 1, ImmutableArray<EquipmentProjectionLayer> layers = default,
            (double at, double until)? strike = null, (double x, double y)? aim = null, double? flinchAt = null,
            bool arrowReady = false, double? diedAt = null, bool hostile = false, bool crowned = true,
            (double at, double until)? draw = null, (double at, bool open)? bag = null, double? eatAt = null,
            double? reachAt = null, int? stamina = 100, int strikes = 1, (string name, int turn)? hand = null)
    {
        return new EquipmentProjectionSubject(id: "survivor-01", body: "CH-01", at: (x, y), facing: facing,
                layers: layers.IsDefault ? [] : layers, crowned: crowned, hostile: hostile, movement: movement,
                strikeAt: strike?.at, strikeUntil: strike?.until, aim: aim, flinchAt: flinchAt,
                arrowReady: arrowReady, diedAt: diedAt)
        {
            DrawAt = draw?.at,
            DrawUntil = draw?.until,
            BagAt = bag?.at,
            BagOpen = bag?.open ?? false,
            EatAt = eatAt,
            ReachAt = reachAt,
            Strike = strikes,
            StrikeHand = hand?.name,
            StrikeTurn = hand?.turn,
            Stamina = diedAt.HasValue ? null : stamina,
        };
    }
}
