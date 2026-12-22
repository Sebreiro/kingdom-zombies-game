using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Inventory;

internal sealed class EquipmentProjectionFrame
{
    internal EquipmentProjectionFrame(long revision, long elapsed, long origin, long ground,
            ImmutableArray<EquipmentProjectionSubject> actors, ImmutableArray<EquipmentProjectionSubject> corpses,
            ImmutableArray<EquipmentProjectionArrow> arrows,
            ImmutableArray<EquipmentProjectionImpact> impacts = default)
    {
        Revision = revision;
        Elapsed = elapsed;
        Origin = origin;
        Ground = ground;
        Actors = actors;
        Corpses = corpses;
        Arrows = arrows;
        Impacts = impacts.IsDefault ? [] : impacts;
    }

    internal long Revision { get; }
    internal long Elapsed { get; }
    internal long Origin { get; }
    internal long Ground { get; }
    internal ImmutableArray<EquipmentProjectionSubject> Actors { get; }
    internal ImmutableArray<EquipmentProjectionSubject> Corpses { get; }
    internal ImmutableArray<EquipmentProjectionArrow> Arrows { get; }

    /// <summary>Gets the arrow ends of the last seconds, oldest first.</summary>
    internal ImmutableArray<EquipmentProjectionImpact> Impacts { get; }
}
