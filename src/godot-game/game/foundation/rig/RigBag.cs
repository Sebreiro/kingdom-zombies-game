using System;
using System.Linq;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// The open bag of one rigged actor: it swings the pack to the front, searches it and swings it back, or pats its
/// pockets when it wears none. The hands are empty meanwhile. A bag that closes before it was open goes back from where
/// it was.
/// </summary>
internal sealed class RigBag
{
    internal RigBag(RigFacts facts)
    {
        _front = facts.PackFront;
        _back = facts.PackBack;
    }

    /// <summary>Gets the action of the bag, or none while it is closed.</summary>
    internal RigAct? Advance(EquipmentProjectionSubject subject, long elapsed)
    {
        if (subject.BagAt is not { } at || elapsed < at)
        {
            return null;
        }

        double age = (elapsed - at) / 1000;
        bool pack = subject.Layers.Any(predicate: layer => layer.Slot is "backpack");
        string style = pack ? "bag_" : "pocket_";
        if (subject.BagOpen)
        {
            _opened = Math.Min(val1: 1, val2: age / RigNames.OpenSeconds);
            return _opened < 1
                    ? Act(clip: style + "open", seek: age, front: pack && age >= _front)
                    : Act(clip: style + "search", seek: (age - RigNames.OpenSeconds) % RigNames.SearchSeconds,
                            front: pack);
        }

        double seek = age + ((1 - _opened) * RigNames.CloseSeconds);
        if (seek >= RigNames.CloseSeconds)
        {
            _opened = 1;
            return null;
        }

        return Act(clip: style + "close", seek: seek, front: pack && seek < _back);
    }

    private readonly double _front;
    private readonly double _back;
    private double _opened = 1;

    private static RigAct Act(string clip, double seek, bool front)
    {
        return new RigAct(clip: clip, seek: seek)
        {
            HideLeft = true,
            HideRight = true,
            PackFront = front,
        };
    }
}
