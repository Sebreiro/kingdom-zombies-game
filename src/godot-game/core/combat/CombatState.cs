using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace KingdomZombies.Core.Combat;

internal sealed class CombatState
{
    internal CombatState(ImmutableArray<DamageHit> fatalHits, ImmutableArray<ProjectileArrow> arrows,
            ImmutableArray<ProjectileImpact> impacts, long lastArrowId, ImmutableArray<PortalHit>? portalHits = null)
    {
        FatalHits = fatalHits;
        Arrows = arrows;
        Impacts = impacts;
        LastArrowId = lastArrowId;
        PortalHits = portalHits ?? [];
    }

    internal static CombatState Empty { get; } = new(fatalHits: [], arrows: [], impacts: [], lastArrowId: 0);
    internal ImmutableArray<DamageHit> FatalHits { get; }
    internal ImmutableArray<ProjectileArrow> Arrows { get; }
    internal ImmutableArray<ProjectileImpact> Impacts { get; }
    internal long LastArrowId { get; }

    /// <summary>
    /// Gets the hits on portals since the last published root. The campaign settles them before each publication.
    /// </summary>
    internal ImmutableArray<PortalHit> PortalHits { get; }

    internal CombatState WithHits(ImmutableArray<DamageHit> hits)
    {
        return hits.Any(predicate: hit => hit.Lethal)
                ? new CombatState(fatalHits: FatalHits.AddRange(items: hits.Where(predicate: hit => hit.Lethal)),
                        arrows: Arrows, impacts: Impacts, lastArrowId: LastArrowId, portalHits: PortalHits) : this;
    }

    internal CombatState WithArrow(ProjectileArrow arrow)
    {
        return new CombatState(fatalHits: FatalHits, arrows: Arrows.Add(item: arrow), impacts: Impacts,
                lastArrowId: arrow.Id, portalHits: PortalHits);
    }

    internal CombatState WithFlight(ImmutableArray<ProjectileArrow> arrows,
            ImmutableArray<ProjectileImpact> impacts)
    {
        IEnumerable<DamageHit> fatalities = impacts.Select(selector: impact => impact.Hit)
                .OfType<DamageHit>().Where(predicate: hit => hit.Lethal);
        return new CombatState(fatalHits: FatalHits.AddRange(items: fatalities), arrows: arrows, impacts: impacts,
                lastArrowId: LastArrowId, portalHits: PortalHits);
    }

    internal CombatState WithPortalHit(PortalHit hit)
    {
        return new CombatState(fatalHits: FatalHits, arrows: Arrows, impacts: Impacts, lastArrowId: LastArrowId,
                portalHits: PortalHits.Add(item: hit));
    }

    internal CombatState WithoutPortalHits()
    {
        return PortalHits.IsEmpty ? this : new CombatState(fatalHits: FatalHits, arrows: Arrows, impacts: Impacts,
                lastArrowId: LastArrowId);
    }
}
