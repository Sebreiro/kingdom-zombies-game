using System;
using System.Collections.Generic;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Rig;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>What the sounds hear of one drawn frame.</summary>
internal sealed record SoundScene
{
    internal required EquipmentProjectionFrame Frame { get; init; }

    /// <summary>Gets the audible moments of the drawn motion, each only in the frame it happens.</summary>
    internal IReadOnlyList<(EquipmentProjectionSubject Actor, RigBeat Beat)> Beats { get; init; } = [];

    /// <summary>Gets the ID of the living survivor this computer controls; null for a spectator.</summary>
    internal string? Local { get; init; }

    /// <summary>Gets the middle of the view on the ground, in world subunits.</summary>
    internal required (double x, double y) Listener { get; init; }

    internal SoundTerrain Terrain { get; init; } = SoundTerrain.Soil;

    /// <summary>Gets what the camp at work does: the bell, the saws and the benches.</summary>
    internal SoundCampWorld Camp { get; init; } = SoundCampWorld.None;

    /// <summary>Gets whether this player lets blood show; without it no blood is heard either.</summary>
    internal bool Blood { get; init; } = true;

    /// <summary>Gets the name of the clip in which a character falls, or null when nobody knows it.</summary>
    internal Func<EquipmentProjectionSubject, string?> FallClip { get; init; } = _ => null;

    /// <summary>Gets a steady clock in milliseconds; delays and repeats run on it, because a guest's run time moves
    /// in steps.</summary>
    internal required double Now { get; init; }
}
