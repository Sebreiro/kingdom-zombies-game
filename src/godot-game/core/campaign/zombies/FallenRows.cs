using System;
using System.Linq;
using KingdomZombies.Core.Combat;

namespace KingdomZombies.Core.Campaign.Zombies;

/// <summary>Takes dead zombies out of the run after their corpse is gone.</summary>
internal static class FallenRows
{
    /// <summary>
    /// Removes the row, the record, the death and the fatal hit of every dead zombie whose corpse has no loot target
    /// any more. A corpse goes only after somebody emptied it, so this never deletes an item, however many zombies lie
    /// around. People and bodies without a zombie record keep their rows.
    /// </summary>
    internal static CampaignFrame Apply(CampaignFrame frame)
    {
        LootState loot = frame.Loot;
        var fallen = frame.Campaign.Zombies.Where(predicate: record => loot.Deaths.TryGetValue(key: record.Id,
                value: out LootDeath? death) && !loot.Targets.ContainsKey(key: death.CorpseId))
                .Select(selector: record => record.Id).ToHashSet(comparer: StringComparer.Ordinal);
        if (fallen.Count == 0)
        {
            return frame;
        }

        CombatState combat = frame.Candidate.Combat;
        return ZombieExit.Remove(frame: frame, ids: fallen, inventory: frame.Candidate.Inventory,
                combat: new CombatState(fatalHits: combat.FatalHits.RemoveAll(match: hit => fallen.Contains(
                        item: hit.TargetId)), arrows: combat.Arrows, impacts: combat.Impacts,
                        lastArrowId: combat.LastArrowId, marks: combat.Marks, portalHits: combat.PortalHits))
                .WithLoot(loot: new LootState(targets: loot.Targets, deaths: loot.Deaths.RemoveRange(keys: fallen),
                        lastTargetId: loot.LastTargetId));
    }
}
