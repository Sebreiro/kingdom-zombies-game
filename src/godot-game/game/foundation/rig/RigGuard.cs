using System;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// How far the shield of each hand is up. A shield comes up quickly and sinks a little slower. The rig lays the guard
/// pose over the arm of that hand only, so the legs and the other arm go on with what they do.
/// </summary>
internal sealed class RigGuard
{
    /// <summary>How long a shield takes to come up.</summary>
    internal const double UpSeconds = 0.12;

    /// <summary>How long a shield takes to go down.</summary>
    internal const double DownSeconds = 0.18;

    /// <summary>Gets how far the shield of the left hand is up, from 0 to 1.</summary>
    internal double Left { get; private set; }

    /// <summary>Gets how far the shield of the right hand is up, from 0 to 1.</summary>
    internal double Right { get; private set; }

    /// <summary>Gets whether a shield is up, on its way up or on its way down.</summary>
    internal bool Shows => Left > 0 || Right > 0;

    /// <summary>
    /// Moves both shields toward where their holder wants them. An actor that is first seen has them there at once.
    /// </summary>
    internal void Advance(bool left, bool right, double delta, bool snap)
    {
        Left = Toward(current: Left, up: left, delta: delta, snap: snap);
        Right = Toward(current: Right, up: right, delta: delta, snap: snap);
    }

    /// <summary>
    /// Gets which shields an actor holds up: the hand must hold a shield that is not broken, and the action of the
    /// moment must not put it away.
    /// </summary>
    internal static (bool left, bool right) Raised(EquipmentProjectionSubject subject, RigAct? act)
    {
        return (subject.LeftShieldUp && Usable(held: subject.Left) && act?.HideLeft is not true,
                subject.RightShieldUp && Usable(held: subject.Right) && act?.HideRight is not true);
    }

    /// <summary>
    /// Gets whether an actor holds a shield that is not up. The stance of a fight lifts both hands, so such an actor
    /// stands without it: a shield that is down or broken must never look raised.
    /// </summary>
    internal static bool Rests(EquipmentProjectionSubject subject)
    {
        return (subject.Left.Item is Shield && !(subject.LeftShieldUp && Usable(held: subject.Left)))
                || (subject.Right.Item is Shield && !(subject.RightShieldUp && Usable(held: subject.Right)));
    }

    private const string Shield = "IT-31";

    private static bool Usable(EquipmentProjectionLayer held)
    {
        return held.Item is Shield && !held.Broken;
    }

    private static double Toward(double current, bool up, double delta, bool snap)
    {
        if (snap)
        {
            return up ? 1 : 0;
        }

        return up ? Math.Min(val1: 1, val2: current + (delta / UpSeconds))
                : Math.Max(val1: 0, val2: current - (delta / DownSeconds));
    }
}
