using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>Transfers each victim's actual roots once and removes only continuously empty loot.</summary>
internal static class RunDeathAndLoot
{
    internal static LootFrame ApplyDeaths(RunWorld world, RunPopulation population, RunInventory inventory,
            LootState state, ImmutableArray<DamageHit> hits)
    {
        var frame = new LootFrame(world: world, population: population, inventory: inventory, state: state);
        foreach (DamageHit hit in hits)
        {
            if (hit.Lethal && !frame.Loot.Deaths.ContainsKey(key: hit.TargetId))
            {
                ApplyDeath(frame: frame, hit: hit);
            }
        }

        return frame;
    }

    internal static (RunWorld world, LootState loot) Reconcile(RunWorld world, RunInventory inventory, LootState loot,
            long now, decimal delay)
    {
        if (loot.Targets.IsEmpty && !world.Anchors.Any(predicate: anchor => IsLoot(kind: anchor.Kind)))
        {
            return (world, loot);
        }

        var targets = loot.Targets.ToBuilder();
        foreach (RunWorld.Anchor anchor in world.Anchors.Where(predicate: anchor => IsLoot(kind: anchor.Kind)))
        {
            if (!targets.ContainsKey(key: anchor.Id))
            {
                targets.Add(key: anchor.Id, value: new LootTarget(anchor: anchor, generated: false));
            }
        }

        ImmutableArray<RunWorld.Anchor> anchors = world.Anchors;
        foreach (LootTarget target in targets.Values.ToArray())
        {
            decimal? since = inventory.HasLoot(id: target.Anchor.Id) ? null : target.EmptySince ?? now;
            if (since is { } empty && now - empty >= delay)
            {
                targets.Remove(key: target.Anchor.Id);
                anchors = anchors.RemoveAll(match: anchor => Same(first: target.Anchor, second: anchor));
                continue;
            }

            targets[target.Anchor.Id] = target with { EmptySince = since };
            if (target.Generated && !anchors.Contains(item: target.Anchor))
            {
                anchors = anchors.RemoveAll(match: anchor => Same(first: target.Anchor, second: anchor))
                        .Add(item: target.Anchor);
            }
        }

        return (anchors == world.Anchors ? world : world.WithAnchors(anchors: anchors),
                new LootState(targets: targets.ToImmutable(), deaths: loot.Deaths, lastTargetId: loot.LastTargetId));
    }

    internal static LootDropSite? PreparePile(RunPublication current, RunSurvivor owner)
    {
        RunWorld.Point contact = current.World.ActorContact(survivor: owner);
        var ground = new RunWorld.Point(x: contact.X, y: current.World.Origin.Y + current.World.GroundContactSubunits);
        RunWorld.Anchor existing = current.World.Anchors.Where(predicate: anchor => anchor.Kind == RunWorld.Access.Pile
                && anchor.Contact == ground).OrderBy(keySelector: anchor => anchor.Id, comparer: StringComparer.Ordinal)
                .FirstOrDefault();
        if (existing.Kind == RunWorld.Access.Pile)
        {
            return new LootDropSite(id: existing.Id, world: current.World, loot: current.Loot);
        }

        try
        {
            return Allocate(world: current.World, loot: current.Loot, kind: RunWorld.Access.Pile, point: ground);
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    private static void ApplyDeath(LootFrame frame, DamageHit hit)
    {
        RunSurvivor? victim = frame.Population.Survivors.FirstOrDefault(predicate: survivor =>
                StringComparer.Ordinal.Equals(x: survivor.Id, y: hit.TargetId));
        if (victim is not { Health: 0 })
        {
            throw new InvalidDataException(message: "RUN_DEATH_VICTIM");
        }

        RunWorld.Point point = frame.World.ActorContact(survivor: victim);
        LootDropSite corpse = Allocate(world: frame.World, loot: frame.Loot, kind: RunWorld.Access.Corpse,
                point: point);
        frame.Inventory = frame.Inventory.MoveToCorpse(survivorId: victim.Id, corpseId: corpse.Id);
        ControlLease? lease = frame.Population.Leases.FirstOrDefault(predicate: item =>
                StringComparer.Ordinal.Equals(x: item.SurvivorId, y: victim.Id));
        if (lease is not null)
        {
            frame.Population = frame.Population.Release(bindingId: lease.BindingId);
        }

        frame.World = victim.Hostile ? corpse.World.WithHostiles(hostiles: corpse.World.Hostiles.RemoveAll(
                match: hostile => StringComparer.Ordinal.Equals(x: hostile.Id, y: victim.Id))) : corpse.World;
        var death = new LootDeath(survivorId: victim.Id, corpseId: corpse.Id, contact: point, at: hit.At, lease: lease);
        LootTarget target = corpse.Loot.Targets[corpse.Id];
        if (!frame.Inventory.HasLoot(id: corpse.Id))
        {
            target = target with { EmptySince = hit.At };
        }

        frame.Loot = new LootState(targets: corpse.Loot.Targets.SetItem(key: corpse.Id, value: target),
                deaths: corpse.Loot.Deaths.Add(key: victim.Id, value: death), lastTargetId: corpse.Loot.LastTargetId);
    }

    private static LootDropSite Allocate(RunWorld world, LootState loot, RunWorld.Access kind, RunWorld.Point point)
    {
        long next = loot.LastTargetId;
        string prefix = kind == RunWorld.Access.Pile ? "pile" : "corpse";
        string id;
        do
        {
            next = checked(next + 1);
            id = FormattableString.Invariant(formattable: $"run.{prefix}.{next}");
        }
        while (world.OccupiesId(id: id) || loot.Targets.ContainsKey(key: id));

        var anchor = new RunWorld.Anchor(id: id, contact: point, kind: kind);
        var target = new LootTarget(anchor: anchor, generated: true);
        var state = new LootState(targets: loot.Targets.Add(key: id, value: target),
                deaths: loot.Deaths, lastTargetId: next);
        return new LootDropSite(id: id, world: world.WithAnchors(anchors: world.Anchors.Add(item: anchor)),
                loot: state);
    }

    private static bool IsLoot(RunWorld.Access kind)
    {
        return kind is RunWorld.Access.Corpse or RunWorld.Access.Pile;
    }

    private static bool Same(RunWorld.Anchor first, RunWorld.Anchor second)
    {
        return first.Kind == second.Kind && StringComparer.Ordinal.Equals(x: first.Id, y: second.Id);
    }
}
