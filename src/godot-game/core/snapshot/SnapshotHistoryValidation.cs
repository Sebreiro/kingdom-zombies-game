using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Campaign.Zombies;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Snapshot.SnapshotPopulationValidation;

namespace KingdomZombies.Core.Snapshot;

/// <summary>
/// Checks the restored history of a run against its population and world: deaths and loot targets with their
/// serial IDs and ownership, arrows, impacts and fatal hits, successor waits, and request receipts. A long run has
/// many of these rows, so no check compares each row of one list with each row of another.
/// </summary>
internal static class SnapshotHistoryValidation
{
    /// <summary>
    /// Refuses a counter that a run cannot go on without when more than half of its numbers are used up: at the end of
    /// such a counter each step fails, and no run that plays comes near the half. Of the movements only the number of
    /// the host's own player counts: a guest chooses its number itself, and no step counts it on. The other counters
    /// need no rule here: at the end of the items, arrows, pages, recruits and controls the action is refused and the
    /// run goes on, at the end of the draws for a survivor the first one is taken, and the campaign checks its own
    /// counters.
    /// </summary>
    internal static void ValidateCounters(RunSnapshotDocument document)
    {
        foreach ((string name, long value, long end) in new[]
        {
            ("REVISION", document.Revision, long.MaxValue), ("ELAPSED", document.Elapsed, long.MaxValue),
            ("CAMP_EVENT", document.Camp.NextEventSequence, long.MaxValue),
            ("LOOT_TARGET", document.Loot.LastTargetId, long.MaxValue),
            ("INTENT", document.Intents.Where(predicate: intent => intent.BindingId is "local").Select(
                    selector: intent => intent.Sequence).DefaultIfEmpty().Max(), long.MaxValue),
        })
        {
            Require(valid: value <= end / 2, problem: "COUNTER_" + name);
        }
    }

    internal static void ValidateLoot(RunPublication root,
            Dictionary<string, RunSurvivor> survivors)
    {
        LootState loot = root.Loot;
        var corpses = new HashSet<string>(comparer: StringComparer.Ordinal);
        var serials = new Dictionary<long, string>();
        Require(valid: loot.LastTargetId >= 0, problem: "LOOT_COUNTER");
        foreach (LootDeath death in loot.Deaths.Values)
        {
            Require(valid: corpses.Add(item: death.CorpseId) && ValidPast(time: death.At, now: root.ElapsedMilliseconds)
                    && ValidPoint(point: death.Contact)
                    && survivors.TryGetValue(key: death.SurvivorId, value: out RunSurvivor? survivor)
                    && survivor.Health == 0 && (death.Lease is null || !survivor.Hostile), problem: "DEATH");
            CheckTargetSerial(id: death.CorpseId, kind: WorldAccess.Corpse, last: loot.LastTargetId,
                    serials: serials);
            if (loot.Targets.TryGetValue(key: death.CorpseId, value: out LootTarget? corpse))
            {
                Require(valid: corpse.Generated && corpse.Anchor.Kind == WorldAccess.Corpse
                        && corpse.Anchor.Contact == death.Contact
                        && (corpse.EmptySince is null || corpse.EmptySince >= death.At),
                        problem: "CORPSE_LINK");
            }
        }

        HashSet<WorldAnchor> placed = [.. root.World.Anchors];
        foreach (LootTarget target in loot.Targets.Values)
        {
            ValidateTarget(root: root, target: target, placed: placed, corpses: corpses, serials: serials);
        }

        var animals = root.Camp.Resources.Animals.Select(selector: animal => animal.Id)
                .ToHashSet(comparer: StringComparer.Ordinal);
        foreach (InventoryItem item in root.Inventory.Items)
        {
            Require(valid: item.Location switch
            {
                Ground pile => HasTarget(loot: loot, id: pile.PileId, kind: WorldAccess.Pile),
                CorpseEquipment corpse => HasTarget(loot: loot, id: corpse.CorpseId,
                        kind: WorldAccess.Corpse),
                _ => true,
            }, problem: "LOOT_OWNERSHIP");
            Require(valid: item.Location is not AnimalBody body || animals.Contains(item: body.AnimalId),
                    problem: "ANIMAL_OWNERSHIP");
        }

        Require(valid: root.World.Anchors.All(predicate: anchor => anchor.Kind is not
                (WorldAccess.Corpse or WorldAccess.Pile) || HasTarget(loot: loot, id: anchor.Id,
                        kind: anchor.Kind)), problem: "LOOT_ANCHOR");
    }

    internal static void ValidateCombat(RunPublication root,
            Dictionary<string, RunSurvivor> survivors)
    {
        CombatState combat = root.Combat;
        Require(valid: combat.LastArrowId >= 0, problem: "ARROW_COUNTER");
        var ids = new HashSet<long>();
        foreach (ProjectileArrow arrow in combat.Arrows)
        {
            Require(valid: arrow.Id > 0 && arrow.Id <= combat.LastArrowId && ids.Add(item: arrow.Id)
                    && ValidArrowSource(arrow: arrow, root: root, survivors: survivors)
                    && ValidType(type: arrow.Type, sourceKind: arrow.SourceKind, hostile: arrow.Hostile)
                    && ValidFlight(arrow: arrow, now: root.ElapsedMilliseconds), problem: "ARROW");
        }

        HashSet<DamageHit> fatal = [.. combat.FatalHits];
        foreach (ProjectileImpact impact in combat.Impacts)
        {
            Require(valid: impact.ArrowId > 0 && impact.ArrowId <= combat.LastArrowId && ids.Add(item: impact.ArrowId)
                    && ValidId(id: impact.TargetId) && Enum.IsDefined(value: impact.Kind)
                    && ValidPast(time: impact.At, now: root.ElapsedMilliseconds)
                    && ValidImpact(impact: impact, root: root, survivors: survivors)
                    && (impact.Hit is not { Lethal: true } hit || fatal.Contains(item: hit)),
                    problem: "ARROW_IMPACT");
        }

        var fatalities = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (DamageHit hit in combat.FatalHits)
        {
            Require(valid: ValidHit(hit: hit, root: root, survivors: survivors) && hit.Lethal
                    && fatalities.Add(item: hit.TargetId)
                    && root.Loot.Deaths.TryGetValue(key: hit.TargetId, value: out LootDeath? death)
                    && death.At == hit.At, problem: "FATAL_HIT");
        }

        Require(valid: fatalities.Count == root.Loot.Deaths.Count, problem: "FATAL_HIT_COUNT");
    }

    internal static void ValidateSuccession(RunPublication root, RunSnapshotDocument document)
    {
        SuccessionState state = root.Succession;
        var waiting = new HashSet<string>(comparer: StringComparer.Ordinal);
        Require(valid: state.DrawPosition is >= 0 and <= ReplayRandom.MaxDrawPosition
                && StringComparer.Ordinal.Equals(x: document.Succession.RuntimeContract,
                        y: ReplayRandom.PinnedRuntimeContract), problem: "RANDOM_CONTINUATION");
        foreach (SuccessionWait ticket in state.Waiting)
        {
            LootDeath? death = root.Loot.Deaths.Values.Where(predicate: previous =>
                    previous.Lease is { } lease && StringComparer.Ordinal.Equals(x: lease.BindingId,
                            y: ticket.BindingId)).MaxBy(keySelector: previous => previous.Lease?.Generation);
            Require(valid: waiting.Add(item: ticket.BindingId) && ticket.At <= root.ElapsedMilliseconds
                    && root.Population.FindLease(bindingId: ticket.BindingId) is null
                    && (ticket.Epoch == SuccessionWait.NeverControlled
                            ? death is null && ValidWatcher(root: root, ticket: ticket)
                            : death is not null && ValidSuccessor(root: root, document: document, ticket: ticket,
                                    death: death)),
                    problem: "WAITING_SUCCESSOR");
        }
    }

    internal static void ValidateReceipts(RunPublication root, RunSnapshotDocument document,
            Dictionary<string, RunSurvivor> survivors)
    {
        RunPopulation population = root.Population;
        Require(valid: document.Intents.All(predicate: row => ValidFence(population: population,
                binding: row.BindingId, generation: row.Generation) && row.Sequence > 0
                && row.Direction is >= -1 and <= 1 && row.Look is >= -1 and <= 1),
                problem: "MOTION_RECEIPT");
        Require(valid: document.FoodReceipts.All(predicate: row => ValidFence(population: population,
                binding: row.BindingId, generation: row.Generation) && row.Sequence > 0
                && Enum.IsDefined(value: row.Status)), problem: "FOOD_RECEIPT");
        Require(valid: document.AttackReceipts.All(predicate: row => Hostile(root: root, survivors: survivors,
                id: row.Id) is not null
                && row.Generation >= 0 && row.Generation <= population.LastControlGeneration && row.Sequence > 0
                && Enum.IsDefined(value: row.Status)), problem: "ATTACK_RECEIPT");
        HashSet<(string, long)> ended = [.. root.Loot.Deaths.Values.Select(selector: death => death.Lease)
                .OfType<ControlLease>().Select(selector: lease => (lease.BindingId, lease.Generation))];
        Require(valid: document.RespawnReceipts.All(predicate: row => row.Sequence > 0
                && Enum.IsDefined(value: row.Status) && ended.Contains(item: (row.BindingId, row.Epoch))),
                problem: "RESPAWN_RECEIPT");
        Require(valid: document.ItemReceipts.All(predicate: row => ValidItemReceipt(root: root, row: row)),
                problem: "ITEM_RECEIPT");
        Require(valid: document.CampReceipts.Select(selector: row => row.BindingId)
                .Distinct(comparer: StringComparer.Ordinal).Count() == document.CampReceipts.Length
                && document.CampReceipts.All(predicate: row => ValidFence(population: population,
                        binding: row.BindingId, generation: row.Generation) && row.Sequence > 0
                        && Enum.IsDefined(value: row.Status)
                        && RunCamp.ActionKinds.Contains(item: row.Kind, equalityComparer: StringComparer.Ordinal)),
                problem: "CAMP_RECEIPT");
    }

    /// <summary>
    /// Checks the place in the queue of a player who never had a survivor. It took it when it joined, so it can still
    /// load the world, and it asked for nothing.
    /// </summary>
    private static bool ValidWatcher(RunPublication root, SuccessionWait ticket)
    {
        return ticket.At >= 0 && root.Snapshot.Participants.Any(predicate: participant =>
                participant.Slot == ticket.Slot
                        && StringComparer.Ordinal.Equals(x: participant.BindingId, y: ticket.BindingId));
    }

    /// <summary>Checks the place in the queue that a player asked for after the death of its survivor.</summary>
    private static bool ValidSuccessor(RunPublication root, RunSnapshotDocument document, SuccessionWait ticket,
            LootDeath death)
    {
        return death.Lease is { } retired && retired.Generation == ticket.Epoch && retired.Slot == ticket.Slot
                && ticket.At >= death.At + root.Definitions.RespawnDelay
                && root.Snapshot.Participants.Any(predicate: participant => participant.Ready
                        && MatchesParticipant(participant: participant, lease: retired))
                && document.RespawnReceipts.Any(predicate: receipt => receipt.Epoch == ticket.Epoch
                        && receipt.Status == SuccessionStatus.Waiting
                        && StringComparer.Ordinal.Equals(x: receipt.BindingId, y: ticket.BindingId));
    }

    private static void ValidateTarget(RunPublication root, LootTarget target, HashSet<WorldAnchor> placed,
            HashSet<string> corpses, Dictionary<long, string> serials)
    {
        WorldAnchor anchor = target.Anchor;
        Require(valid: ValidId(id: anchor.Id) && ValidPoint(point: anchor.Contact)
                && anchor.Kind is WorldAccess.Corpse or WorldAccess.Pile
                && ValidPast(time: target.EmptySince, now: root.ElapsedMilliseconds)
                && root.Inventory.HasLoot(id: anchor.Id) == (target.EmptySince is null)
                && (target.EmptySince is not { } empty || root.ElapsedMilliseconds - empty
                        < root.Definitions.LootEmptyDelay), problem: "LOOT_TIMER");
        if (target.Generated)
        {
            Require(valid: placed.Contains(item: anchor)
                    && (anchor.Kind != WorldAccess.Corpse || corpses.Contains(item: anchor.Id)),
                    problem: "GENERATED_LOOT");
            CheckTargetSerial(id: anchor.Id, kind: anchor.Kind, last: root.Loot.LastTargetId, serials: serials);
        }
    }

    private static void CheckTargetSerial(string id, WorldAccess kind, long last,
            Dictionary<long, string> serials)
    {
        string prefix = kind == WorldAccess.Corpse ? "run.corpse." : "run.pile.";
        Require(valid: id.StartsWith(value: prefix, comparisonType: StringComparison.Ordinal)
                && long.TryParse(s: id.AsSpan(start: prefix.Length), style: NumberStyles.None,
                        provider: CultureInfo.InvariantCulture, result: out long serial)
                && serial > 0 && serial <= last && StringComparer.Ordinal.Equals(x: id,
                        y: prefix + serial.ToString(provider: CultureInfo.InvariantCulture))
                && (serials.TryAdd(key: serial, value: id) || StringComparer.Ordinal.Equals(x: id, y: serials[serial])),
                problem: "LOOT_ID");
    }

    private static bool HasTarget(LootState loot, string id, WorldAccess kind)
    {
        return loot.Targets.TryGetValue(key: id, value: out LootTarget? target)
                && target.Anchor.Kind == kind;
    }

    /// <summary>
    /// Gets the faction of a survivor source: that of its row, or hostile for a zombie of this run that is gone. The
    /// result is null for an ID that no body of this run ever had.
    /// </summary>
    private static bool? Hostile(RunPublication root, Dictionary<string, RunSurvivor> survivors, string id)
    {
        return survivors.TryGetValue(key: id, value: out RunSurvivor? row) ? row.Hostile
                : IssuedZombie(root: root, id: id) ? true : null;
    }

    /// <summary>
    /// Checks an arrow's source by kind: a survivor source keeps the delivered same-faction rule, and a structure
    /// source must be a friendly arrow named by a valid DT-11 tower socket or main attachment slot.
    /// </summary>
    private static bool ValidArrowSource(ProjectileArrow arrow, RunPublication root,
            Dictionary<string, RunSurvivor> survivors)
    {
        return arrow.SourceKind switch
        {
            DamageSourceKind.Survivor => Hostile(root: root, survivors: survivors, id: arrow.SourceId)
                    == arrow.Hostile,
            DamageSourceKind.Structure => !arrow.Hostile
                    && RunCampGuards.ValidSource(root: root, sourceId: arrow.SourceId),
            _ => false,
        };
    }

    /// <summary>Checks that type and kind of source are known and that only a hostile survivor spits.</summary>
    private static bool ValidType(ProjectileType type, DamageSourceKind sourceKind, bool hostile)
    {
        return Enum.IsDefined(value: type) && Enum.IsDefined(value: sourceKind)
                && (type != ProjectileType.Spit || hostile && sourceKind == DamageSourceKind.Survivor);
    }

    /// <summary>Checks an arrow's damage, times, launch, aim and a gravity that pulls down within its bound.</summary>
    private static bool ValidFlight(ProjectileArrow arrow, long now)
    {
        return arrow.Damage is >= 0 and <= RunCombatDefinitions.MaximumDamage
                && ValidPast(time: arrow.LaunchedAt, now: now)
                && arrow.ExpiresAt > now && arrow.ExpiresAt <= arrow.LaunchedAt + 600000
                && arrow.Aim.Valid && ValidVector(vector: arrow.Position) && ValidVector(vector: arrow.Velocity)
                && arrow.Velocity != (0, 0) && arrow.Path.Acceleration is <= 0 and >= -1;
    }

    /// <summary>
    /// Checks an impact by kind: a survivor impact repeats its hit's source, terrain names any valid source, a
    /// Defense impact needs a hostile survivor source and a Wildlife impact a friendly survivor source.
    /// </summary>
    private static bool ValidImpact(ProjectileImpact impact, RunPublication root,
            Dictionary<string, RunSurvivor> survivors)
    {
        bool survivor = impact.SourceKind == DamageSourceKind.Survivor;
        bool? hostile = Hostile(root: root, survivors: survivors, id: impact.SourceId);
        if (!ValidId(id: impact.SourceId) || !ValidType(type: impact.Type, sourceKind: impact.SourceKind,
                hostile: hostile is true))
        {
            return false;
        }

        return impact.Kind switch
        {
            ProjectileKind.Survivor => impact.Hit is { } hit && hit.At == impact.At
                    && hit.Damage == impact.Damage && StringComparer.Ordinal.Equals(x: hit.TargetId, y: impact.TargetId)
                    && StringComparer.Ordinal.Equals(x: hit.SourceId, y: impact.SourceId)
                    && hit.SourceKind == impact.SourceKind && ValidHit(hit: hit, root: root, survivors: survivors),
            ProjectileKind.Terrain => impact.Hit is null && impact.Damage == 0 && (survivor
                    ? hostile is not null : RunCampGuards.ValidSource(root: root, sourceId: impact.SourceId)),
            ProjectileKind.Defense => impact.Hit is null && impact.Damage is >= 0
                    and <= RunCombatDefinitions.MaximumDamage && survivor && hostile is true,
            ProjectileKind.Wildlife => impact.Hit is null && impact.Damage is >= 0
                    and <= RunCombatDefinitions.MaximumDamage && survivor && hostile is false,
            ProjectileKind.Portal => impact.Hit is null && impact.Damage is >= 0
                    and <= RunCombatDefinitions.MaximumDamage && survivor && hostile is false
                    && root.Camp.Territory.Portals.Any(predicate: portal => StringComparer.Ordinal.Equals(
                            x: portal.Id, y: impact.TargetId)),
            _ => false,
        };
    }

    /// <summary>
    /// Checks a hit's source and target by kind (a survivor source of the opposing faction, or a valid guard slot
    /// that hits only a hostile survivor), then the delivered raw, damage, health and time rules. The target always has
    /// a row.
    /// </summary>
    private static bool ValidHit(DamageHit hit, RunPublication root,
            Dictionary<string, RunSurvivor> survivors)
    {
        RunSurvivor? target = null;
        bool sourced = hit.SourceKind switch
        {
            DamageSourceKind.Survivor => survivors.TryGetValue(key: hit.TargetId, value: out target)
                    && Hostile(root: root, survivors: survivors, id: hit.SourceId) == !target.Hostile,
            DamageSourceKind.Structure => RunCampGuards.ValidSource(root: root, sourceId: hit.SourceId)
                    && survivors.TryGetValue(key: hit.TargetId, value: out target)
                    && target.Hostile,
            _ => false,
        };
        return sourced && target is not null && hit.Raw is >= 0 and <= RunCombatDefinitions.MaximumDamage
                && hit.Damage >= 0 && hit.Damage <= hit.Raw && hit.HealthBefore > 0
                && hit.HealthBefore <= ActorProfile.HealthLimit(definitions: root.Definitions, survivor: target)
                && hit.HealthAfter == Math.Max(val1: 0, val2: hit.HealthBefore - hit.Damage)
                && ValidPast(time: hit.At, now: root.ElapsedMilliseconds);
    }

    /// <summary>
    /// Checks an old answer. Its cells may lie outside of a stash grid that got smaller since, so they are compared
    /// with the largest grid that there is.
    /// </summary>
    private static bool ValidItemReceipt(RunPublication root, SnapshotItemReceiptData row)
    {
        return ValidFence(population: root.Population, binding: row.BindingId, generation: row.Generation)
                && row.Sequence >= 0 && Enum.IsDefined(value: row.Status)
                && (row.Selection is not { } selection || !row.SelectionLost && ValidId(id: selection.Id)
                        && Enum.IsDefined(value: selection.Kind) && selection.Token > 0
                        && selection.Token <= row.Sequence
                        && selection.PageIndex >= 0 && selection.PageIndex < root.Inventory.StashPageCount
                        && (selection.Kind == WorldAccess.Stash || selection.PageIndex == 0))
                && (row.StashEffect is not { } effect || effect.PageNumber >= 1
                        && effect.PageNumber <= root.Inventory.StashPageCount && effect.MorePages >= 0
                        && effect.ChangedCells.Select(selector: cell => (cell.X, cell.Y)).Distinct().Count()
                                == effect.ChangedCells.Length
                        && effect.ChangedCells.All(predicate: cell => cell.X >= 0
                                && cell.X < GridSize.Longest && cell.Y >= 0 && cell.Y < GridSize.Longest));
    }
}
