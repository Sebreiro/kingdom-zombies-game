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

    /// <summary>Gets who a corpse was, a survivor or a zombie; none for a living character.</summary>
    internal string? SurvivorId { get; init; }

    internal EquipmentProjectionLayer Left => Hand(slot: "left");
    internal EquipmentProjectionLayer Right => Hand(slot: "right");

    private EquipmentProjectionLayer Hand(string slot)
    {
        return Layers.FirstOrDefault(predicate: layer => StringComparer.Ordinal.Equals(x: layer.Slot, y: slot))
                ?? new EquipmentProjectionLayer(slot: slot, item: "Empty", broken: false);
    }
}
