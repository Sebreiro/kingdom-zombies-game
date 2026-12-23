using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Guards;

/// <summary>
/// Holds the structural archer slots that defend camp structures. Each completed, living tower fields the DT-11
/// archers of its completed tier at its authored sockets, and the guards slot of the camp tick fires their intrinsic
/// friendly arrows at the nearest hostile in range; guards are never survivors and spend or create no item. Where
/// each archer stands and releases comes from <see cref="GuardGeometry"/>.
/// </summary>
internal static class RunCampGuards
{
    internal static CampGuardsState Initial()
    {
        return new CampGuardsState(slots: []);
    }

    /// <summary>Names the slot of one socket or attachment: the structure ID, a dot and the socket ID.</summary>
    internal static string SlotId(string structureId, string socketId)
    {
        return structureId + "." + socketId;
    }

    /// <summary>
    /// Chooses a mount's target among living hostile population survivors whose contact x lies within the profile
    /// range of the post (inclusive, exact decimal): the smallest distance, then an attacker of the mount's defended
    /// structure, then the ordinal survivor ID (DT-11 equalDistancePriority). It reads only the population.
    /// </summary>
    internal static RunSurvivor? Target(GuardMount mount, RunPopulation population, RunWorld world,
            ImmutableArray<GuardAttacker> attackers)
    {
        ArgumentNullException.ThrowIfNull(argument: mount);
        ArgumentNullException.ThrowIfNull(argument: population);
        RunSurvivor? best = null;
        (decimal distance, int attacker) nearest = (0, 0);
        foreach (RunSurvivor survivor in population.Survivors)
        {
            if (!survivor.Hostile || survivor.Health <= 0)
            {
                continue;
            }

            decimal distance = Math.Abs(value: RunCombat.Contact(world: world, survivor: survivor).x - mount.PostX);
            if (distance > mount.Profile.RangeSubunits)
            {
                continue;
            }

            int attacker = attackers.Any(predicate: pair => StringComparer.Ordinal.Equals(x: pair.StructureId,
                    y: mount.StructureId) && StringComparer.Ordinal.Equals(x: pair.SurvivorId, y: survivor.Id)) ? 0 : 1;
            if (best is null || (distance, attacker).CompareTo(other: nearest) < 0
                    || ((distance, attacker) == nearest && string.CompareOrdinal(strA: survivor.Id, strB: best.Id) < 0))
            {
                best = survivor;
                nearest = (distance, attacker);
            }
        }

        return best;
    }

    /// <summary>
    /// Runs the guards slot of the camp tick: records this step's hostile Defense impacts on towers and the main
    /// building as attackers and prunes stale ones, re-derives the slot set from the mounts (kept slots keep their
    /// ReadyAt and target, new slots are ready at once), then visits the slots in ordinal ID order and fires each
    /// ready slot that has a target once. An empty interval changes nothing; the population and inventory never
    /// change.
    /// </summary>
    internal static CampBundle Advance(CampBundle candidate, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        CampGuardsState state = candidate.Camp.Guards;
        if (interval.Now <= interval.Previous)
        {
            return candidate;
        }

        ImmutableArray<GuardAttacker> attackers = Remember(known: state.Attackers, candidate: candidate);
        ImmutableArray<GuardMount> mounts = GuardGeometry.Mounts(sites: candidate.Camp.Sites, world: candidate.World,
                definitions: interval.Definitions);
        if (mounts.IsEmpty && state.Slots.IsEmpty && attackers.IsEmpty && state.Attackers.IsEmpty)
        {
            return candidate;
        }

        CombatState combat = candidate.Combat;
        ImmutableArray<GuardSlot>.Builder slots =
                ImmutableArray.CreateBuilder<GuardSlot>(initialCapacity: mounts.Length);
        foreach (GuardMount mount in mounts)
        {
            GuardSlot kept = state.Slots.FirstOrDefault(predicate: slot =>
                    StringComparer.Ordinal.Equals(x: slot.Id, y: mount.SlotId))
                    ?? new GuardSlot(id: mount.SlotId, structureId: mount.StructureId, readyAt: interval.Now,
                            targetId: null);
            (GuardSlot slot, combat) = Fire(slot: kept, mount: mount, candidate: candidate, combat: combat,
                    interval: interval, attackers: attackers);
            slots.Add(item: slot);
        }

        ImmutableArray<GuardSlot> derived = slots.MoveToImmutable();
        CampGuardsState next = derived.SequenceEqual(second: state.Slots)
                && attackers.SequenceEqual(second: state.Attackers)
                ? state : new CampGuardsState(slots: derived, attackers: attackers);
        if (ReferenceEquals(objA: next, objB: state) && ReferenceEquals(objA: combat, objB: candidate.Combat))
        {
            return candidate;
        }

        return new CampBundle(camp: candidate.Camp.WithGuards(guards: next), population: candidate.Population,
                inventory: candidate.Inventory, world: candidate.World, combat: combat);
    }

    /// <summary>
    /// Records that a hostile survivor struck a tower or the main building. The guards of the present step have fired
    /// already, so the memory acts from the next step on. A pair that is stale at the end of the step is pruned by
    /// <see cref="Reconcile"/>.
    /// </summary>
    internal static CampGuardsState Struck(CampGuardsState state, string structureId, string survivorId, decimal at)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        var pairs = new List<GuardAttacker>(collection: state.Attackers);
        Remember(pairs: pairs, entry: new GuardAttacker(structureId: structureId, survivorId: survivorId, at: at));
        return new CampGuardsState(slots: state.Slots, attackers: Ordered(pairs: pairs));
    }

    /// <summary>
    /// Clears the aim of each slot at one of the hostiles and every memory of them, for hostiles that leave the run.
    /// The next guards slot of the camp tick looks for new targets. The same state comes back when nothing names them.
    /// </summary>
    internal static CampGuardsState Forget(CampGuardsState state, HashSet<string> survivorIds)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        ArgumentNullException.ThrowIfNull(argument: survivorIds);
        ImmutableArray<GuardSlot> slots = [.. state.Slots.Select(selector: slot => slot.TargetId is { } target
                && survivorIds.Contains(item: target) ? Aimed(slot: slot, targetId: null) : slot)];
        ImmutableArray<GuardAttacker> kept = state.Attackers.RemoveAll(match: pair =>
                survivorIds.Contains(item: pair.SurvivorId));
        return slots.SequenceEqual(second: state.Slots) && kept.Length == state.Attackers.Length ? state
                : new CampGuardsState(slots: slots, attackers: kept);
    }

    /// <summary>Is true when the ID names a camp structure that can host guards: a Tower or Main.</summary>
    internal static bool Defended(CampSitesState sites, string id)
    {
        return RunCampSites.Find(state: sites, id: id) is
        {
            Kind: SiteKind.Tower or SiteKind.Main,
        };
    }

    /// <summary>
    /// Applies the publish-time attacker pruning: a pair is dropped when its survivor is no longer a living hostile
    /// or its structure has no living Defense row. Slots are re-derived by the next guards slot, so a slot row stays
    /// until then; the same state is returned when nothing changes.
    /// </summary>
    internal static CampGuardsState Reconcile(CampGuardsState state, RunPopulation population, RunInventory inventory,
            RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: state);
        ArgumentNullException.ThrowIfNull(argument: population);
        ArgumentNullException.ThrowIfNull(argument: inventory);
        ArgumentNullException.ThrowIfNull(argument: world);
        ImmutableArray<GuardAttacker> kept = Prune(pairs: state.Attackers, population: population, world: world);
        return kept.SequenceEqual(second: state.Attackers)
                ? state : new CampGuardsState(slots: state.Slots, attackers: kept);
    }

    internal static CampGuardsData Capture(CampGuardsState state)
    {
        return new CampGuardsData
        {
            Slots = [.. state.Slots.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: row => new GuardSlotData
                    {
                        Id = row.Id, StructureId = row.StructureId, ReadyAt = row.ReadyAt, TargetId = row.TargetId,
                    })],
            Attackers = [.. Ordered(pairs: state.Attackers).Select(selector: row => new GuardAttackerData
            {
                StructureId = row.StructureId, SurvivorId = row.SurvivorId, At = row.At,
            })],
        };
    }

    internal static CampGuardsState Restore(CampGuardsData data)
    {
        return new CampGuardsState(slots: [.. data.Slots.Select(selector: row => new GuardSlot(id: row.Id,
                structureId: row.StructureId, readyAt: row.ReadyAt, targetId: row.TargetId))],
                attackers: [.. Ordered(pairs: data.Attackers.Select(selector: row => new GuardAttacker(
                        structureId: row.StructureId, survivorId: row.SurvivorId, at: row.At)))]);
    }

    /// <summary>
    /// Validates the restored guard slots: unique valid IDs on camp structures with a non-negative ReadyAt, and
    /// (problem GUARD_SLOT_SOURCE) a target that names a hostile population survivor, alive or dead, and a ReadyAt no
    /// later than one longest DT-11 interval after the root's elapsed time.
    /// </summary>
    internal static void Validate(RunPublication root, CampGuardsState state)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: state);
        var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
        RunCamp.Require(valid: state.Slots.All(predicate: slot => RunCamp.ValidId(id: slot.Id) && ids.Add(item: slot.Id)
                && root.Camp.Sites.Structures.Any(predicate: structure =>
                        StringComparer.Ordinal.Equals(x: structure.Id, y: slot.StructureId))
                && slot.ReadyAt >= 0 && (slot.TargetId is null || RunCamp.ValidId(id: slot.TargetId))),
                problem: "GUARD");
        decimal latest = root.ElapsedMilliseconds + root.Definitions.Camp.Guards.Profiles.Max(selector: profile =>
                profile.IntervalMilliseconds);
        RunCamp.Require(valid: state.Slots.All(predicate: slot => Sourced(root: root, slot: slot)
                && slot.ReadyAt <= latest
                && (slot.TargetId is null || root.Population.Survivors.Any(predicate: survivor => survivor.Hostile
                        && StringComparer.Ordinal.Equals(x: survivor.Id, y: slot.TargetId)))),
                problem: "GUARD_SLOT_SOURCE");
        var pairs = new HashSet<(string, string)>();
        RunCamp.Require(valid: state.Attackers.All(predicate: pair => Defended(sites: root.Camp.Sites,
                id: pair.StructureId) && root.Population.Survivors.Any(predicate: survivor => survivor.Hostile
                        && StringComparer.Ordinal.Equals(x: survivor.Id, y: pair.SurvivorId))
                && pair.At >= 0 && pair.At <= root.ElapsedMilliseconds
                && pairs.Add(item: (pair.StructureId, pair.SurvivorId))), problem: "GUARD_ATTACKER");
    }

    /// <summary>
    /// Is true when a structure source ID names a guard slot that the camp structure can host: a valid ID that splits
    /// at its last dot into a structure ID and a socket ID, where the structure is a Tower and the socket a DT-11
    /// tower socket of any tier, or the structure is Main and the socket a DT-11 main attachment. Validity depends on
    /// the structure record, which persists through destruction, so in-flight arrows and old kills stay valid after
    /// the tower falls. It never throws.
    /// </summary>
    internal static bool ValidSource(RunPublication root, string sourceId)
    {
        if (root is null || sourceId is null || !RunCamp.ValidId(id: sourceId))
        {
            return false;
        }

        int dot = sourceId.LastIndexOf(value: '.');
        if (dot <= 0 || dot == sourceId.Length - 1)
        {
            return false;
        }

        string socket = sourceId[(dot + 1)..];
        GuardSettings guards = root.Definitions.Camp.Guards;
        return RunCampSites.Find(state: root.Camp.Sites, id: sourceId[..dot])?.Kind switch
        {
            SiteKind.Tower => guards.Sockets.Values.Any(predicate: row => row.Any(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.Id, y: socket))),
            SiteKind.Main => guards.MainAttachments.Attachments.Any(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.Id, y: socket)),
            _ => false,
        };
    }

    internal static ImmutableArray<GuardRow> Rows(RunPublication root)
    {
        return [.. root.Camp.Guards.Slots.OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal)
                .Select(selector: row => new GuardRow(id: row.Id, structureId: row.StructureId,
                        targetId: row.TargetId))];
    }

    /// <summary>
    /// Records this step's Defense impacts from hostile survivor arrows on Tower or Main structures as attacker
    /// pairs at the latest impact time, then prunes stale pairs; an unchanged list keeps its instance.
    /// </summary>
    private static ImmutableArray<GuardAttacker> Remember(ImmutableArray<GuardAttacker> known, CampBundle candidate)
    {
        var pairs = new List<GuardAttacker>(collection: known);
        foreach (ProjectileImpact impact in candidate.Combat.Impacts)
        {
            if (impact.Kind != ProjectileKind.Defense || impact.SourceKind != DamageSourceKind.Survivor
                    || !candidate.Population.Survivors.Any(predicate: survivor => survivor.Hostile
                            && StringComparer.Ordinal.Equals(x: survivor.Id, y: impact.SourceId))
                    || !Defended(sites: candidate.Camp.Sites, id: impact.TargetId))
            {
                continue;
            }

            Remember(pairs: pairs, entry: new GuardAttacker(structureId: impact.TargetId,
                    survivorId: impact.SourceId, at: impact.At));
        }

        ImmutableArray<GuardAttacker> kept = Prune(pairs: Ordered(pairs: pairs), population: candidate.Population,
                world: candidate.World);
        return kept.SequenceEqual(second: known) ? known : kept;
    }

    /// <summary>Adds the pair, or moves the pair of the same two to its time when that is later.</summary>
    private static void Remember(List<GuardAttacker> pairs, GuardAttacker entry)
    {
        int index = pairs.FindIndex(match: pair => StringComparer.Ordinal.Equals(x: pair.StructureId,
                y: entry.StructureId) && StringComparer.Ordinal.Equals(x: pair.SurvivorId, y: entry.SurvivorId));
        if (index < 0)
        {
            pairs.Add(item: entry);
        }
        else if (pairs[index].At < entry.At)
        {
            pairs[index] = entry;
        }
    }

    /// <summary>Keeps the pairs whose survivor is a living hostile and whose structure Defense is living.</summary>
    private static ImmutableArray<GuardAttacker> Prune(IEnumerable<GuardAttacker> pairs, RunPopulation population,
            RunWorld world)
    {
        return [.. pairs.Where(predicate: pair => population.Survivors.Any(predicate: survivor => survivor.Hostile
                && survivor.Health > 0 && StringComparer.Ordinal.Equals(x: survivor.Id, y: pair.SurvivorId))
                && RunCampSites.DefenseOf(world: world, id: pair.StructureId) is { Living: true })];
    }

    /// <summary>
    /// Is true when the slot ID is <c>{StructureId}.{socket}</c> for its own structure and passes
    /// <see cref="ValidSource"/>: a DT-11 tower socket on a Tower or a DT-11 main attachment on Main (rule a).
    /// </summary>
    private static bool Sourced(RunPublication root, GuardSlot slot)
    {
        string socket = slot.Id[(slot.Id.LastIndexOf(value: '.') + 1)..];
        return StringComparer.Ordinal.Equals(x: slot.Id, y: SlotId(structureId: slot.StructureId, socketId: socket))
                && ValidSource(root: root, sourceId: slot.Id);
    }

    private static ImmutableArray<GuardAttacker> Ordered(IEnumerable<GuardAttacker> pairs)
    {
        return [.. pairs.OrderBy(keySelector: pair => pair.StructureId, comparer: StringComparer.Ordinal)
                .ThenBy(keySelector: pair => pair.SurvivorId, comparer: StringComparer.Ordinal)];
    }

    private static (GuardSlot slot, CombatState combat) Fire(GuardSlot slot, GuardMount mount, CampBundle candidate,
            CombatState combat, CampInterval interval, ImmutableArray<GuardAttacker> attackers)
    {
        RunSurvivor? target = Target(mount: mount, population: candidate.Population,
                world: candidate.World, attackers: attackers);
        if (target is null || slot.ReadyAt > interval.Now || combat.LastArrowId == long.MaxValue)
        {
            return (Aimed(slot: slot, targetId: target?.Id), combat);
        }

        (decimal x, decimal y) contact = RunCombat.Contact(world: candidate.World, survivor: target);
        ProjectileArrow? arrow = RunProjectiles.LaunchFrom(combat: combat, definitions: interval.Definitions,
                now: interval.Now, sourceId: mount.SlotId,
                origin: GuardGeometry.Release(mount: mount, world: candidate.World),
                aim: new CombatAim(x: (double)contact.x, y: (double)contact.y), damage: mount.Profile.Damage);
        if (arrow is null)
        {
            return (Aimed(slot: slot, targetId: target.Id), combat);
        }

        return (new GuardSlot(id: slot.Id, structureId: slot.StructureId,
                readyAt: interval.Now + mount.Profile.IntervalMilliseconds, targetId: target.Id),
                combat.WithArrow(arrow: arrow));
    }

    private static GuardSlot Aimed(GuardSlot slot, string? targetId)
    {
        return StringComparer.Ordinal.Equals(x: slot.TargetId, y: targetId) ? slot
                : new GuardSlot(id: slot.Id, structureId: slot.StructureId, readyAt: slot.ReadyAt, targetId: targetId);
    }
}
