using System.Collections.Generic;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Rig;

/// <summary>
/// Carries the audible moments of the drawn motion to the sounds, each of them once. A frame that draws no new state,
/// such as one of a guest that waits for the host, has none; without this the last steps would sound again in every
/// frame.
/// </summary>
internal sealed class RigBeats
{
    /// <summary>Starts a projection: what nobody took from the one before is too old to be heard.</summary>
    internal void Begin()
    {
        _beats.Clear();
    }

    internal void Add(EquipmentProjectionSubject actor, RigBeat beat)
    {
        _beats.Add(item: (actor, beat));
    }

    /// <summary>Gets the moments since the last call and forgets them.</summary>
    internal IReadOnlyList<(EquipmentProjectionSubject Actor, RigBeat Beat)> Take()
    {
        if (_beats.Count == 0)
        {
            return [];
        }

        (EquipmentProjectionSubject Actor, RigBeat Beat)[] taken = [.. _beats];
        _beats.Clear();
        return taken;
    }

    private readonly List<(EquipmentProjectionSubject Actor, RigBeat Beat)> _beats = [];
}
