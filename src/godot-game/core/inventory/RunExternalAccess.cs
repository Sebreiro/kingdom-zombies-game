using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Projections;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Inventory;

/// <summary>Resolves local inventory permission from the current authority publication.</summary>
internal static class RunExternalAccess
{
    internal static FoundationParticipantState? Controller(RunPublication current,
            ControlLease lease)
    {
        return current.Snapshot.Participants.FirstOrDefault(predicate: participant => participant.Ready
                && StringComparer.Ordinal.Equals(x: participant.BindingId, y: lease.BindingId)
                && StringComparer.Ordinal.Equals(x: participant.Actor.PlayerId, y: lease.PlayerId));
    }

    /// <summary>
    /// Gets what is in reach. The corpses are the last ones: after an attack there can be more of them than a page
    /// holds, and what somebody has just dropped must not lie behind them.
    /// </summary>
    internal static ImmutableArray<ExternalAccessTarget> Nearby(RunPublication current,
            FoundationParticipantState participant)
    {
        WorldPoint actor = Contact(current: current, participant: participant);
        IEnumerable<ExternalAccessTarget> anchored = current.World.Anchors.Where(predicate: anchor =>
                ReachAnchor(current: current, actor: actor, anchor: anchor)).Select(selector: anchor =>
                        new ExternalAccessTarget(kind: anchor.Kind, id: anchor.Id));
        IEnumerable<ExternalAccessTarget> recruits = current.Population.Survivors.Where(predicate: survivor =>
                ReachRecruit(current: current, actor: actor, id: survivor.Id)).Select(selector: survivor =>
                        new ExternalAccessTarget(kind: WorldAccess.Npc, id: survivor.Id));
        return [.. anchored.Concat(second: recruits)
                .OrderBy(keySelector: target => target.Kind == WorldAccess.Corpse)
                .ThenBy(keySelector: target => target.Kind)
                .ThenBy(keySelector: target => target.Id, comparer: StringComparer.Ordinal)];
    }

    internal static bool Allows(RunPublication current, FoundationParticipantState participant,
            ExternalAccessTarget target)
    {
        RunWorld world = current.World;
        WorldPoint actor = Contact(current: current, participant: participant);
        if (target.Kind == WorldAccess.Npc)
        {
            return ReachRecruit(current: current, actor: actor, id: target.Id);
        }

        return world.Anchors.Any(predicate: anchor => anchor.Kind == target.Kind
                && StringComparer.Ordinal.Equals(x: anchor.Id, y: target.Id)
                && ReachAnchor(current: current, actor: actor, anchor: anchor));
    }

    internal static bool Contains(ExternalAccessSelection selection, InventoryLocation location)
    {
        return location switch
        {
            Equipment equipment => selection.Target.Kind is WorldAccess.Npc or WorldAccess.Corpse
                    && StringComparer.Ordinal.Equals(x: equipment.SurvivorId, y: selection.Target.Id),
            CorpseEquipment corpse => selection.Target.Kind == WorldAccess.Corpse
                    && StringComparer.Ordinal.Equals(x: corpse.CorpseId, y: selection.Target.Id),
            StashCell cell => selection.Target.Kind == WorldAccess.Stash
                    && cell.Page == selection.PageIndex,
            Ground ground => selection.Target.Kind is WorldAccess.Pile or WorldAccess.Corpse
                    && StringComparer.Ordinal.Equals(x: ground.PileId, y: selection.Target.Id),
            _ => false,
        };
    }

    internal static ImmutableArray<InventoryItem> Contents(RunInventory inventory,
            ExternalAccessSelection selection)
    {
        ILookup<long, InventoryItem> children = inventory.Items
                .Where(predicate: item => item.Location is ContainerCell)
                .ToLookup(keySelector: item => ((ContainerCell)item.Location).ContainerId);
        var visible = new List<InventoryItem>(collection: inventory.Items.Where(predicate: item =>
                Contains(selection: selection, location: item.Location)));
        for (int index = 0; index < visible.Count; index++)
        {
            visible.AddRange(collection: children[visible[index].Id]);
        }

        return [.. visible.OrderBy(keySelector: item => item.Id)];
    }

    private static WorldPoint Contact(RunPublication current,
            FoundationParticipantState participant)
    {
        return current.Population.FindLivingControl(bindingId: participant.BindingId) is { } lease
                ? current.World.ActorContact(survivor: current.Population.ForLease(lease: lease))
                : current.World.ActorContact(actor: participant.Actor);
    }

    private static bool ReachAnchor(RunPublication current, WorldPoint actor,
            WorldAnchor anchor)
    {
        return anchor.Kind switch
        {
            WorldAccess.Stash => StringComparer.Ordinal.Equals(x: anchor.Id, y: RunWorld.StashId)
                    && current.World.Reachable(actor: actor, kind: anchor.Kind, contact: anchor.Contact),
            WorldAccess.Corpse => !current.Population.Survivors.Any(predicate: survivor => survivor.Health > 0
                    && StringComparer.Ordinal.Equals(x: survivor.Id, y: anchor.Id))
                    && ReachKnownLoot(current: current, actor: actor, anchor: anchor),
            WorldAccess.Pile => ReachKnownLoot(current: current, actor: actor, anchor: anchor),
            _ => false,
        };
    }

    private static bool ReachRecruit(RunPublication current, WorldPoint actor, string id)
    {
        RunPopulation population = current.Population;
        RunSurvivor? survivor = population.Survivors.FirstOrDefault(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.Id, y: id));
        if (survivor is null || survivor.Hostile || survivor.Health <= 0 || survivor.InsideId is not null
                || population.Leases.Any(predicate: lease =>
                        StringComparer.Ordinal.Equals(x: lease.SurvivorId, y: id)))
        {
            return false;
        }

        RunWorld world = current.World;
        WorldPoint contact = world.ActorContact(survivor: survivor);
        return world.Reachable(actor: actor, kind: WorldAccess.Npc, contact: contact);
    }

    /// <summary>
    /// Is true for loot in reach that the public world shows. A host can set the distance of the discovery so low that
    /// loot in reach lies on ground that nobody knows.
    /// </summary>
    private static bool ReachKnownLoot(RunPublication current, WorldPoint actor,
            WorldAnchor anchor)
    {
        return current.Loot.Targets.TryGetValue(key: anchor.Id, value: out LootTarget? target)
                && target.Anchor.Kind == anchor.Kind
                && !CampaignProjections.HiddenLoot(root: current, id: anchor.Id)
                && current.World.Reachable(actor: actor, kind: anchor.Kind, contact: anchor.Contact);
    }
}
