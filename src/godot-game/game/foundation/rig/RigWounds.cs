using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The wounds of a rigged actor with little health left. A zombie drags a leg in its forward gaits. A survivor bends a
/// little and presses a hand on its side, as long as that hand is empty and does nothing else. The speed stays.
/// </summary>
internal sealed class RigWounds
{
    internal double Limp { get; private set; }
    internal double Left { get; private set; }
    internal double Right { get; private set; }
    internal double Hurt { get; private set; }

    /// <summary>
    /// Moves on. The act is what the actor does now, and the share is what the ground leaves of a standing body. An
    /// actor that is first seen shows its wounds at once. The bend is made for a body that stands at rest; one that is
    /// calm shows all of it, and any other one a part or nothing, or its feet would leave the ground.
    /// </summary>
    internal void Advance(EquipmentProjectionSubject subject, RigAct? act, double gait, double stance, double share,
            double step)
    {
        bool person = subject.Hurt && !subject.Hostile;
        if (!subject.Hurt && Limp + Left + Right + Hurt <= 0)
        {
            return;
        }

        Limp = Toward(current: Limp, goal: subject.Hurt && subject.Hostile ? 1 - (FastShare * Math.Clamp(value: gait,
                min: 0, max: 1)) : 0, step: step);
        double bend = person ? Bend(subject: subject, act: act, stance: stance) : 0;
        Hurt = Math.Min(val1: share, val2: Toward(current: Hurt, goal: bend,
                step: step * (act is null ? 1 : Straighten)));
        bool right = person && share >= 1 && Free(hand: subject.Right, act: act, other: "strike_left_");
        bool left = person && share >= 1 && !right && subject.Right.Item is not "Empty"
                && Free(hand: subject.Left, act: act, other: "strike_right_");
        Right = Toward(current: Right, goal: right ? 1 : 0, step: step * (right ? 1 : LetGo));
        Left = Toward(current: Left, goal: left ? 1 : 0, step: step * (left ? 1 : LetGo));
    }

    /// <summary>How much less a fast body limps: the clip has the short stride of the walk.</summary>
    private const double FastShare = 0.5;

    /// <summary>How much of the bend shows on guard and in a step; a blow shows none of it.</summary>
    private const double BusyShare = 0.35;

    /// <summary>How much faster a hand leaves the wound than it goes there.</summary>
    private const double LetGo = 4;

    /// <summary>How much faster the bend goes when an act begins: before the legs of the act carry the body.</summary>
    private const double Straighten = 12;

    private static double Bend(EquipmentProjectionSubject subject, RigAct? act, double stance)
    {
        return act is not null ? 0 : subject.Movement is "idle" && stance <= 0 ? 1 : BusyShare;
    }

    /// <summary>Gets whether a hand is empty and at most the other one strikes.</summary>
    private static bool Free(EquipmentProjectionLayer hand, RigAct? act, string other)
    {
        return hand.Item is "Empty"
                && (act is null || act.Clip.StartsWith(value: other, comparisonType: StringComparison.Ordinal));
    }

    private static double Toward(double current, double goal, double step)
    {
        return current + Math.Clamp(value: goal - current, min: -step, max: step);
    }
}
