using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Guards;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Snapshot;

/// <summary>Converts authoritative run state to and from detached, versioned data.</summary>
internal static class RunSnapshotCodec
{
    internal static byte[] Encode(RunSnapshotDocument document)
    {
        return JsonSerializer.SerializeToUtf8Bytes(value: document, options: _options);
    }

    internal static (RunSnapshotDocument document, FoundationSession.RunPublication publication) Decode(
            ReadOnlySpan<byte> data, RunDefinitions definitions)
    {
        var reader = new Utf8JsonReader(jsonData: data);
        using var json = JsonDocument.ParseValue(reader: ref reader);
        if (reader.Read())
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_DOCUMENT");
        }

        ValidateArrayEntries(element: json.RootElement);
        RunSnapshotDocument document = json.RootElement.Deserialize<RunSnapshotDocument>(options: _options)
                ?? throw new InvalidDataException(message: "RUN_SNAPSHOT_DOCUMENT");
        if (document.Version != Version || document.Elapsed < 0)
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_VERSION_OR_CLOCK");
        }

        RunWorld world = Restore(row: document.World);
        world.Validate();
        RunPopulation population = Restore(row: document.Population);
        RunInventory inventory = RestoreInventory(row: document.Inventory, definitions: definitions);
        if (!RunInventoryRules.IsValid(inventory: inventory, definitions: definitions, population: population))
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_INVENTORY");
        }

        var snapshot = new FoundationSnapshot(sessionId: document.SessionId, revision: document.Revision,
                participants: document.Participants.OrderBy(keySelector: row => row.Slot)
                        .Select(selector: row => RestoreParticipant(row: row, sessionId: document.SessionId)));
        var root = new FoundationSession.RunPublication(snapshot: snapshot, world: world,
                elapsedMilliseconds: document.Elapsed, definitions: definitions, population: population,
                inventory: inventory, combat: Restore(row: document.Combat), loot: Restore(row: document.Loot),
                succession: Restore(row: document.Succession), camp: RunCamp.Restore(data: document.Camp));
        ValidateRun(root: root, document: document);
        return (document, root);
    }

    internal static RunSnapshotDocument Capture(FoundationSession.RunPublication root, SnapshotIntentData[] intents,
            SnapshotFoodReceiptData[] foodReceipts, SnapshotAttackReceiptData[] attackReceipts,
            SnapshotRespawnReceiptData[] respawnReceipts, SnapshotItemReceiptData[] itemReceipts,
            SnapshotCampReceiptData[] campReceipts)
    {
        return new RunSnapshotDocument
        {
            Version = Version,
            SessionId = root.Snapshot.SessionId,
            Revision = root.Snapshot.Revision,
            Elapsed = root.ElapsedMilliseconds,
            Participants = [.. root.Snapshot.Participants.Select(selector: Capture)],
            World = Capture(row: root.World),
            Population = Capture(row: root.Population),
            Inventory = CaptureInventory(inventory: root.Inventory, definitions: root.Definitions),
            Combat = Capture(row: root.Combat),
            Loot = Capture(row: root.Loot),
            Succession = Capture(row: root.Succession),
            Intents = intents,
            FoodReceipts = foodReceipts,
            AttackReceipts = attackReceipts,
            RespawnReceipts = respawnReceipts,
            ItemReceipts = itemReceipts,
            Camp = RunCamp.Capture(camp: root.Camp),
            CampReceipts = campReceipts,
        };
    }

    private const int Version = 1;
    private static readonly JsonSerializerOptions _options = new()
    {
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private static void ValidateArrayEntries(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                ValidateArrayEntries(element: property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement entry in element.EnumerateArray())
            {
                Require(valid: entry.ValueKind != JsonValueKind.Null, problem: "NULL_RECORD");
                ValidateArrayEntries(element: entry);
            }
        }
    }

    private static void ValidateRun(FoundationSession.RunPublication root, RunSnapshotDocument document)
    {
        var survivors = root.Population.Survivors
                .ToDictionary(keySelector: survivor => survivor.Id, comparer: StringComparer.Ordinal);
        ValidatePopulation(root: root, survivors: survivors, issued: document.Population.IssuedBindings);
        ValidateLoot(root: root, survivors: survivors);
        ValidateCombat(root: root, survivors: survivors);
        ValidateSuccession(root: root, document: document);
        RunCamp.Validate(root: root);
        ValidateReceipts(root: root, document: document, survivors: survivors);
        Require(valid: ReferenceEquals(objA: root.Inventory, objB: RunQuickReferences.Invalidate(
                inventory: root.Inventory, definitions: root.Definitions)), problem: "QUICK_REFERENCES");
    }

    private static void ValidatePopulation(FoundationSession.RunPublication root,
            Dictionary<string, RunPopulation.Survivor> survivors, string[] issued)
    {
        RunPopulation population = root.Population;
        Require(valid: population.Survivors.Any(predicate: survivor => !survivor.Hostile)
                && population.LastControlGeneration >= 1
                && population.IssuedBindings.Count == issued.Length
                && issued.All(predicate: id => ValidId(id: id)), problem: "POPULATION");
        foreach (RunPopulation.Survivor survivor in survivors.Values)
        {
            Require(valid: ValidSurvivor(root: root, survivor: survivor), problem: "SURVIVOR");
        }

        var generations = new HashSet<long>();
        var occupied = new HashSet<string>(comparer: StringComparer.Ordinal);
        var bindings = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (RunPopulation.Lease lease in population.Leases)
        {
            Require(valid: ValidLease(root: root, lease: lease) && generations.Add(item: lease.Generation)
                    && occupied.Add(item: lease.SurvivorId) && bindings.Add(item: lease.BindingId)
                    && survivors.TryGetValue(key: lease.SurvivorId, value: out RunPopulation.Survivor? owner)
                    && owner.EligibleForControl && HasParticipant(root: root, lease: lease), problem: "LEASE");
        }

        foreach (RunDeathAndLoot.Death death in root.Loot.Deaths.Values)
        {
            if (death.Lease is { } retired)
            {
                Require(valid: ValidLease(root: root, lease: retired) && generations.Add(item: retired.Generation)
                        && StringComparer.Ordinal.Equals(x: retired.SurvivorId, y: death.SurvivorId),
                        problem: "RETIRED_LEASE");
            }
        }

        foreach (FoundationParticipantState participant in root.Snapshot.Participants)
        {
            bool death = root.Loot.Deaths.Values.Any(predicate: entry => entry.Lease is { } retired
                    && MatchesParticipant(participant: participant, lease: retired));
            Require(valid: population.IssuedBindings.Contains(item: participant.BindingId)
                    && participant.Actor.ElapsedMilliseconds <= root.ElapsedMilliseconds
                    && (bindings.Contains(item: participant.BindingId) || participant.Ready && death),
                    problem: "PARTICIPATION");
        }
    }

    private static bool ValidSurvivor(FoundationSession.RunPublication root, RunPopulation.Survivor survivor)
    {
        long now = root.ElapsedMilliseconds;
        return ValidId(id: survivor.Id) && ValidId(id: survivor.Role)
                && survivor.PositionSubunitsExact >= -RunWorld.TravelLimitSubunits
                && survivor.PositionSubunitsExact <= RunWorld.TravelLimitSubunits
                && survivor.Facing is -1 or 1 && survivor.Health >= 0
                && survivor.Health <= root.Definitions.MaximumHealth && survivor.Stamina >= 0
                && survivor.Stamina <= root.Definitions.MaximumStamina && survivor.HeightSubunits >= 0
                && survivor.HeightSubunits <= root.Definitions.Locomotion.JumpHeight * RunWorld.SubunitsPerUnit
                && (survivor.JumpStartedAt.HasValue || survivor.HeightSubunits == 0)
                && ValidPast(time: survivor.LastStaminaSpend, now: now)
                && ValidPast(time: survivor.RestStartedAt, now: now)
                && ValidPast(time: survivor.JumpStartedAt, now: now)
                && ValidMotion(survivor: survivor, now: now)
                && survivor.FoodAvailableAt is not < 0 && survivor.AttackAvailableAt is not < 0
                && Enum.IsDefined(value: survivor.SprintBlock)
                && (survivor.SprintFence is not { } stamp || stamp.generation >= 1
                        && stamp.generation <= root.Population.LastControlGeneration && stamp.sequence >= 1)
                && (survivor.Health > 0 || root.Loot.Deaths.ContainsKey(key: survivor.Id));
    }

    private static bool ValidMotion(RunPopulation.Survivor survivor, long now)
    {
        return (survivor.MovementAt.HasValue ? survivor.MovementPose is "walk" or "faster"
                : survivor.MovementPose is "idle")
                && ValidPast(time: survivor.MovementAt, now: now)
                && ValidPast(time: survivor.StrikeAt, now: now)
                && ValidPast(time: survivor.FlinchAt, now: now)
                && (survivor.StrikeAt is not { } strike || survivor.AttackAvailableAt > strike)
                && (survivor.StrikeAim is null || survivor.StrikeAt.HasValue && survivor.StrikeAim.Valid);
    }

    private static bool ValidLease(FoundationSession.RunPublication root, RunPopulation.Lease lease)
    {
        return StringComparer.Ordinal.Equals(x: lease.SessionId, y: root.Snapshot.SessionId)
                && root.Population.IssuedBindings.Contains(item: lease.BindingId) && ValidId(id: lease.PlayerId)
                && lease.Slot is >= 1 and <= 4 && lease.Generation >= 1
                && lease.Generation <= root.Population.LastControlGeneration;
    }

    private static bool HasParticipant(FoundationSession.RunPublication root, RunPopulation.Lease lease)
    {
        return root.Snapshot.Participants.Any(predicate: participant => MatchesParticipant(participant: participant,
                lease: lease));
    }

    private static bool MatchesParticipant(FoundationParticipantState participant, RunPopulation.Lease lease)
    {
        return StringComparer.Ordinal.Equals(x: participant.BindingId, y: lease.BindingId)
                && StringComparer.Ordinal.Equals(x: participant.Actor.PlayerId, y: lease.PlayerId)
                && participant.Slot == lease.Slot;
    }

    private static void ValidateLoot(FoundationSession.RunPublication root,
            Dictionary<string, RunPopulation.Survivor> survivors)
    {
        RunDeathAndLoot.State loot = root.Loot;
        var corpses = new HashSet<string>(comparer: StringComparer.Ordinal);
        var serials = new Dictionary<long, string>();
        Require(valid: loot.LastTargetId >= 0, problem: "LOOT_COUNTER");
        foreach (RunDeathAndLoot.Death death in loot.Deaths.Values)
        {
            Require(valid: corpses.Add(item: death.CorpseId) && ValidPast(time: death.At, now: root.ElapsedMilliseconds)
                    && ValidPoint(point: death.Contact)
                    && survivors.TryGetValue(key: death.SurvivorId, value: out RunPopulation.Survivor? survivor)
                    && survivor.Health == 0 && (death.Lease is null || !survivor.Hostile), problem: "DEATH");
            CheckTargetSerial(id: death.CorpseId, kind: RunWorld.Access.Corpse, last: loot.LastTargetId,
                    serials: serials);
            if (loot.Targets.TryGetValue(key: death.CorpseId, value: out RunDeathAndLoot.Target? corpse))
            {
                Require(valid: corpse.Generated && corpse.Anchor.Kind == RunWorld.Access.Corpse
                        && corpse.Anchor.Contact == death.Contact
                        && (corpse.EmptySince is null || corpse.EmptySince >= death.At),
                        problem: "CORPSE_LINK");
            }
        }

        foreach (RunDeathAndLoot.Target target in loot.Targets.Values)
        {
            ValidateTarget(root: root, target: target, corpses: corpses, serials: serials);
        }

        foreach (InventoryItem item in root.Inventory.Items)
        {
            Require(valid: item.Location switch
            {
                Ground pile => HasTarget(loot: loot, id: pile.PileId, kind: RunWorld.Access.Pile),
                CorpseEquipment corpse => HasTarget(loot: loot, id: corpse.CorpseId,
                        kind: RunWorld.Access.Corpse),
                _ => true,
            }, problem: "LOOT_OWNERSHIP");
            Require(valid: item.Location is not AnimalBody body
                    || root.Camp.Resources.Animals.Any(predicate: animal => StringComparer.Ordinal.Equals(
                            x: animal.Id, y: body.AnimalId)), problem: "ANIMAL_OWNERSHIP");
        }

        Require(valid: root.World.Anchors.All(predicate: anchor => anchor.Kind is not
                (RunWorld.Access.Corpse or RunWorld.Access.Pile) || HasTarget(loot: loot, id: anchor.Id,
                        kind: anchor.Kind)), problem: "LOOT_ANCHOR");
    }

    private static void ValidateTarget(FoundationSession.RunPublication root, RunDeathAndLoot.Target target,
            HashSet<string> corpses, Dictionary<long, string> serials)
    {
        RunWorld.Anchor anchor = target.Anchor;
        Require(valid: ValidId(id: anchor.Id) && ValidPoint(point: anchor.Contact)
                && anchor.Kind is RunWorld.Access.Corpse or RunWorld.Access.Pile
                && ValidPast(time: target.EmptySince, now: root.ElapsedMilliseconds)
                && root.Inventory.HasLoot(id: anchor.Id) == (target.EmptySince is null)
                && (target.EmptySince is not { } empty || root.ElapsedMilliseconds - empty
                        < root.Definitions.LootEmptyDelay), problem: "LOOT_TIMER");
        if (target.Generated)
        {
            Require(valid: root.World.Anchors.Contains(item: anchor)
                    && (anchor.Kind != RunWorld.Access.Corpse || corpses.Contains(item: anchor.Id)),
                    problem: "GENERATED_LOOT");
            CheckTargetSerial(id: anchor.Id, kind: anchor.Kind, last: root.Loot.LastTargetId, serials: serials);
        }
    }

    private static void CheckTargetSerial(string id, RunWorld.Access kind, long last,
            Dictionary<long, string> serials)
    {
        string prefix = kind == RunWorld.Access.Corpse ? "run.corpse." : "run.pile.";
        Require(valid: id.StartsWith(value: prefix, comparisonType: StringComparison.Ordinal)
                && long.TryParse(s: id.AsSpan(start: prefix.Length), style: NumberStyles.None,
                        provider: CultureInfo.InvariantCulture, result: out long serial)
                && serial > 0 && serial <= last && StringComparer.Ordinal.Equals(x: id,
                        y: prefix + serial.ToString(provider: CultureInfo.InvariantCulture))
                && (serials.TryAdd(key: serial, value: id) || StringComparer.Ordinal.Equals(x: id, y: serials[serial])),
                problem: "LOOT_ID");
    }

    private static bool HasTarget(RunDeathAndLoot.State loot, string id, RunWorld.Access kind)
    {
        return loot.Targets.TryGetValue(key: id, value: out RunDeathAndLoot.Target? target)
                && target.Anchor.Kind == kind;
    }

    private static void ValidateCombat(FoundationSession.RunPublication root,
            Dictionary<string, RunPopulation.Survivor> survivors)
    {
        RunCombat.State combat = root.Combat;
        Require(valid: combat.LastArrowId >= 0, problem: "ARROW_COUNTER");
        var ids = new HashSet<long>();
        foreach (RunProjectiles.Arrow arrow in combat.Arrows)
        {
            Require(valid: arrow.Id > 0 && arrow.Id <= combat.LastArrowId && ids.Add(item: arrow.Id)
                    && ValidArrowSource(arrow: arrow, root: root, survivors: survivors)
                    && arrow.Damage is >= 0 and <= 10000
                    && ValidPast(time: arrow.LaunchedAt, now: root.ElapsedMilliseconds)
                    && arrow.ExpiresAt > root.ElapsedMilliseconds && arrow.ExpiresAt <= arrow.LaunchedAt + 600000
                    && arrow.Aim.Valid && ValidVector(vector: arrow.Position) && ValidVector(vector: arrow.Velocity)
                    && arrow.Velocity != (0, 0), problem: "ARROW");
        }

        foreach (RunProjectiles.Impact impact in combat.Impacts)
        {
            Require(valid: impact.ArrowId > 0 && impact.ArrowId <= combat.LastArrowId && ids.Add(item: impact.ArrowId)
                    && ValidId(id: impact.TargetId) && Enum.IsDefined(value: impact.Kind)
                    && ValidPast(time: impact.At, now: root.ElapsedMilliseconds)
                    && ValidImpact(impact: impact, root: root, survivors: survivors), problem: "ARROW_IMPACT");
        }

        var fatalities = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (RunDamage.Hit hit in combat.FatalHits)
        {
            Require(valid: ValidHit(hit: hit, root: root, survivors: survivors) && hit.Lethal
                    && fatalities.Add(item: hit.TargetId)
                    && root.Loot.Deaths.TryGetValue(key: hit.TargetId, value: out RunDeathAndLoot.Death? death)
                    && death.At == hit.At, problem: "FATAL_HIT");
        }

        Require(valid: fatalities.Count == root.Loot.Deaths.Count, problem: "FATAL_HIT_COUNT");
    }

    /// <summary>
    /// Checks an arrow's source by kind: a survivor source keeps the delivered same-faction rule, and a structure
    /// source must be a friendly arrow named by a valid DT-11 tower socket or main attachment slot.
    /// </summary>
    private static bool ValidArrowSource(RunProjectiles.Arrow arrow, FoundationSession.RunPublication root,
            Dictionary<string, RunPopulation.Survivor> survivors)
    {
        return arrow.SourceKind switch
        {
            RunDamage.SourceKind.Survivor => survivors.TryGetValue(key: arrow.SourceId,
                    value: out RunPopulation.Survivor? shooter) && shooter.Hostile == arrow.Hostile,
            RunDamage.SourceKind.Structure => !arrow.Hostile
                    && RunCampGuards.ValidSource(root: root, sourceId: arrow.SourceId),
            _ => false,
        };
    }

    /// <summary>
    /// Checks an impact by kind: a survivor impact repeats its hit's source, terrain names any valid source, a
    /// Defense impact needs a hostile survivor source and a Wildlife impact a friendly survivor source.
    /// </summary>
    private static bool ValidImpact(RunProjectiles.Impact impact, FoundationSession.RunPublication root,
            Dictionary<string, RunPopulation.Survivor> survivors)
    {
        if (!ValidId(id: impact.SourceId) || !Enum.IsDefined(value: impact.SourceKind))
        {
            return false;
        }

        bool survivor = impact.SourceKind == RunDamage.SourceKind.Survivor;
        bool hostile = survivors.TryGetValue(key: impact.SourceId, value: out RunPopulation.Survivor? source)
                && source.Hostile;
        return impact.Kind switch
        {
            RunProjectiles.Kind.Survivor => impact.Hit is { } hit && hit.At == impact.At
                    && hit.Damage == impact.Damage && StringComparer.Ordinal.Equals(x: hit.TargetId, y: impact.TargetId)
                    && StringComparer.Ordinal.Equals(x: hit.SourceId, y: impact.SourceId)
                    && hit.SourceKind == impact.SourceKind && ValidHit(hit: hit, root: root, survivors: survivors)
                    && (!hit.Lethal || root.Combat.FatalHits.Contains(item: hit)),
            RunProjectiles.Kind.Terrain => impact.Hit is null && impact.Damage == 0 && (survivor ? source is not null
                    : RunCampGuards.ValidSource(root: root, sourceId: impact.SourceId)),
            RunProjectiles.Kind.Defense => impact.Hit is null && impact.Damage is >= 0 and <= 10000 && survivor
                    && hostile,
            RunProjectiles.Kind.Wildlife => impact.Hit is null && impact.Damage is >= 0 and <= 10000 && survivor
                    && source is { Hostile: false },
            _ => false,
        };
    }

    /// <summary>
    /// Checks a hit's source and target by kind (a survivor source of the opposing faction, or a valid guard slot
    /// that hits only a hostile survivor), then the delivered raw, damage, health and time rules.
    /// </summary>
    private static bool ValidHit(RunDamage.Hit hit, FoundationSession.RunPublication root,
            Dictionary<string, RunPopulation.Survivor> survivors)
    {
        bool sourced = hit.SourceKind switch
        {
            RunDamage.SourceKind.Survivor => survivors.TryGetValue(key: hit.SourceId,
                    value: out RunPopulation.Survivor? source)
                    && survivors.TryGetValue(key: hit.TargetId, value: out RunPopulation.Survivor? target)
                    && source.Hostile != target.Hostile,
            RunDamage.SourceKind.Structure => RunCampGuards.ValidSource(root: root, sourceId: hit.SourceId)
                    && survivors.TryGetValue(key: hit.TargetId, value: out RunPopulation.Survivor? struck)
                    && struck.Hostile,
            _ => false,
        };
        return sourced && hit.Raw is >= 0 and <= 10000
                && hit.Damage >= 0 && hit.Damage <= hit.Raw && hit.HealthBefore > 0
                && hit.HealthBefore <= root.Definitions.MaximumHealth
                && hit.HealthAfter == Math.Max(val1: 0, val2: hit.HealthBefore - hit.Damage)
                && ValidPast(time: hit.At, now: root.ElapsedMilliseconds);
    }

    private static void ValidateSuccession(FoundationSession.RunPublication root, RunSnapshotDocument document)
    {
        RunSuccession.State state = root.Succession;
        var waiting = new HashSet<string>(comparer: StringComparer.Ordinal);
        Require(valid: state.DrawPosition is >= 0 and <= ReplayRandom.MaxDrawPosition
                && StringComparer.Ordinal.Equals(x: document.Succession.RuntimeContract,
                        y: ReplayRandom.PinnedRuntimeContract), problem: "RANDOM_CONTINUATION");
        foreach (RunSuccession.Wait ticket in state.Waiting)
        {
            RunDeathAndLoot.Death? death = root.Loot.Deaths.Values.Where(predicate: previous =>
                    previous.Lease is { } lease && StringComparer.Ordinal.Equals(x: lease.BindingId,
                            y: ticket.BindingId)).MaxBy(keySelector: previous => previous.Lease?.Generation);
            Require(valid: waiting.Add(item: ticket.BindingId) && death?.Lease is { } retired
                    && retired.Generation == ticket.Epoch && retired.Slot == ticket.Slot
                    && ticket.At >= death.At + root.Definitions.RespawnDelay && ticket.At <= root.ElapsedMilliseconds
                    && root.Population.FindLease(bindingId: ticket.BindingId) is null
                    && root.Snapshot.Participants.Any(predicate: participant => participant.Ready
                            && MatchesParticipant(participant: participant, lease: retired))
                    && document.RespawnReceipts.Any(predicate: receipt => receipt.Epoch == ticket.Epoch
                            && receipt.Status == RunSuccession.Status.Waiting
                            && StringComparer.Ordinal.Equals(x: receipt.BindingId, y: ticket.BindingId)),
                    problem: "WAITING_SUCCESSOR");
        }
    }

    private static void ValidateReceipts(FoundationSession.RunPublication root, RunSnapshotDocument document,
            Dictionary<string, RunPopulation.Survivor> survivors)
    {
        RunPopulation population = root.Population;
        Require(valid: document.Intents.All(predicate: row => ValidFence(population: population,
                binding: row.BindingId, generation: row.Generation) && row.Sequence > 0
                && row.Direction is >= -1 and <= 1),
                problem: "MOTION_RECEIPT");
        Require(valid: document.FoodReceipts.All(predicate: row => ValidFence(population: population,
                binding: row.BindingId, generation: row.Generation) && row.Sequence > 0
                && Enum.IsDefined(value: row.Status)), problem: "FOOD_RECEIPT");
        Require(valid: document.AttackReceipts.All(predicate: row => survivors.ContainsKey(key: row.Id)
                && row.Generation >= 0 && row.Generation <= population.LastControlGeneration && row.Sequence > 0
                && Enum.IsDefined(value: row.Status)), problem: "ATTACK_RECEIPT");
        Require(valid: document.RespawnReceipts.All(predicate: row => row.Sequence > 0
                && Enum.IsDefined(value: row.Status) && root.Loot.Deaths.Values.Any(predicate: death =>
                        death.Lease is { } lease && lease.Generation == row.Epoch
                                && StringComparer.Ordinal.Equals(x: lease.BindingId, y: row.BindingId))),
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

    private static bool ValidItemReceipt(FoundationSession.RunPublication root, SnapshotItemReceiptData row)
    {
        GridSize stash = root.Inventory.StashGrid;
        return ValidFence(population: root.Population, binding: row.BindingId, generation: row.Generation)
                && row.Sequence >= 0 && Enum.IsDefined(value: row.Status)
                && (row.Selection is not { } selection || !row.SelectionLost && ValidId(id: selection.Id)
                        && Enum.IsDefined(value: selection.Kind) && selection.Token > 0
                        && selection.Token <= row.Sequence
                        && selection.PageIndex >= 0 && selection.PageIndex < root.Inventory.StashPageCount
                        && (selection.Kind == RunWorld.Access.Stash || selection.PageIndex == 0))
                && (row.StashEffect is not { } effect || effect.PageNumber >= 1
                        && effect.PageNumber <= root.Inventory.StashPageCount && effect.MorePages >= 0
                        && effect.ChangedCells.Select(selector: cell => (cell.X, cell.Y)).Distinct().Count()
                                == effect.ChangedCells.Length
                        && effect.ChangedCells.All(predicate: cell => cell.X >= 0 && cell.X < stash.Width
                                && cell.Y >= 0 && cell.Y < stash.Height));
    }

    private static bool ValidFence(RunPopulation population, string binding, long generation)
    {
        return population.IssuedBindings.Contains(item: binding) && generation >= 1
                && generation <= population.LastControlGeneration;
    }

    private static bool ValidId(string id)
    {
        return !string.IsNullOrWhiteSpace(value: id) && id.Length <= 128;
    }

    private static bool ValidPast(decimal? time, long now)
    {
        return time is null || time >= 0 && time <= now;
    }

    private static bool ValidPoint(RunWorld.Point point)
    {
        return point.X is >= -1000000000 and <= 1000000000 && point.Y is >= -1000000000 and <= 1000000000;
    }

    private static bool ValidVector((decimal x, decimal y) vector)
    {
        return vector.x is >= -1000100000 and <= 1000100000 && vector.y is >= -1000100000 and <= 1000100000;
    }

    private static void Require(bool valid, string problem)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_" + problem);
        }
    }

    private static SnapshotParticipantData Capture(FoundationParticipantState row)
    {
        return new SnapshotParticipantData
        {
            BindingId = row.BindingId,
            Label = row.Label,
            Slot = row.Slot,
            Ready = row.Ready,
            PlayerId = row.Actor.PlayerId,
            ActorId = row.Actor.ActorId,
            Position = row.Actor.PositionSubunits,
            Facing = row.Actor.Facing,
            Elapsed = row.Actor.ElapsedMilliseconds,
        };
    }

    private static FoundationParticipantState RestoreParticipant(SnapshotParticipantData row, string sessionId)
    {
        var actor = new FoundationActorState(sessionId: sessionId, playerId: row.PlayerId, actorId: row.ActorId,
                positionSubunits: row.Position, facing: row.Facing, elapsedMilliseconds: row.Elapsed);
        return new FoundationParticipantState(bindingId: row.BindingId, label: row.Label, slot: row.Slot,
                ready: row.Ready, actor: actor);
    }

    private static SnapshotInventoryData CaptureInventory(RunInventory inventory, RunDefinitions definitions)
    {
        return new SnapshotInventoryData
        {
            StashGrid = Capture(row: inventory.StashGrid),
            LegacyStash = inventory.SavedLayout?.LegacyStash == true,
            StashPageCount = inventory.StashPageCount,
            NextItemId = inventory.NextItemId,
            MaximumContainerLevels = inventory.SavedLayout?.MaximumContainerLevels
                    ?? definitions.MaximumContainerLevels,
            Items = [.. inventory.Items.OrderBy(keySelector: item => item.Id).Select(selector: item =>
                    CaptureItem(item: item, saved: inventory.SavedLayout, definitions: definitions))],
            QuickReferences = [.. inventory.QuickReferences.OrderBy(keySelector: entry => entry.Key.survivor,
                    comparer: StringComparer.Ordinal).ThenBy(keySelector: entry => entry.Key.slot)
                    .Select(selector: entry => new SnapshotQuickReferenceData
                    {
                        SurvivorId = entry.Key.survivor, Slot = entry.Key.slot, ItemId = entry.Value,
                    })],
        };
    }

    private static RunInventory RestoreInventory(SnapshotInventoryData row, RunDefinitions definitions)
    {
        ImmutableArray<InventoryItem>.Builder items =
                ImmutableArray.CreateBuilder<InventoryItem>(initialCapacity: row.Items.Length);
        ImmutableDictionary<long, (ItemDefinition definition, bool legacy)>.Builder layouts =
                ImmutableDictionary.CreateBuilder<long, (ItemDefinition definition, bool legacy)>();
        foreach (SnapshotItemData item in row.Items.OrderBy(keySelector: item => item.Id))
        {
            if (!definitions.Items.TryGetValue(key: item.DefinitionId, value: out ItemDefinition? current))
            {
                throw new InvalidDataException(message: $"RUN_SNAPSHOT_DEFINITION {item.DefinitionId}");
            }

            ItemDefinition original = RestoreLayout(row: item.Layout, current: current);
            RunSavedLayout.Validate(item: original);
            layouts.Add(key: item.Id, value: (original, item.Layout.Legacy
                    || RunSavedLayout.IsDifferent(saved: original, current: current)));
            items.Add(item: new InventoryItem(id: item.Id, definitionId: item.DefinitionId, quantity: item.Quantity,
                    condition: item.Condition, location: Restore(row: item.Location), storageGrid:
                    item.Storage is { } storage ? Restore(row: storage) : null));
        }

        if (row.MaximumContainerLevels <= 0)
        {
            throw new InvalidDataException(message: "RUN_SNAPSHOT_CONTAINER_LIMIT");
        }

        GridSize stash = Restore(row: row.StashGrid);
        var saved = new RunSavedLayout(maximumContainerLevels: row.MaximumContainerLevels,
                legacyStash: row.LegacyStash || stash != definitions.StashGrid,
                items: layouts.ToImmutable());
        return new RunInventory(items: items.MoveToImmutable(), stashGrid: stash,
                stashPageCount: row.StashPageCount, nextItemId: row.NextItemId, savedLayout: saved,
                quickReferences: row.QuickReferences.ToImmutableDictionary(
                        keySelector: reference => (reference.SurvivorId, reference.Slot),
                        elementSelector: reference => reference.ItemId));
    }

    private static SnapshotItemData CaptureItem(InventoryItem item, RunSavedLayout? saved, RunDefinitions definitions)
    {
        ItemDefinition rule = definitions.Items[item.DefinitionId];
        bool legacy = false;
        if (saved is not null && saved.Items.TryGetValue(key: item.Id,
                value: out (ItemDefinition definition, bool legacy) original))
        {
            (rule, legacy) = original;
        }

        return new SnapshotItemData
        {
            Id = item.Id,
            DefinitionId = item.DefinitionId,
            Quantity = item.Quantity,
            Condition = item.Condition,
            Storage = item.StorageGrid is { } storage ? Capture(row: storage) : null,
            Location = Capture(row: item.Location),
            Layout = CaptureLayout(rule: rule, legacy: legacy),
        };
    }

    private static SnapshotItemLayoutData CaptureLayout(ItemDefinition rule, bool legacy)
    {
        return new SnapshotItemLayoutData
        {
            Footprint = Capture(row: rule.Footprint),
            Rotatable = rule.Rotatable,
            MaximumStack = rule.MaxStack,
            Storage = rule.Storage is { } storage ? Capture(row: storage) : null,
            MaximumCondition = rule.MaximumCondition,
            Slot = rule.Slot,
            Pack = rule.Appearance.Pack,
            Icon = rule.Appearance.CanonicalIcon,
            FitFile = rule.Appearance.FitFile,
            FitItem = rule.Appearance.FitItem,
            Legacy = legacy,
        };
    }

    private static ItemDefinition RestoreLayout(SnapshotItemLayoutData row, ItemDefinition current)
    {
        var appearance = new ItemAppearance(pack: row.Pack, canonicalIcon: row.Icon,
                fitFile: row.FitFile, fitItem: row.FitItem);
        return new ItemDefinition(id: current.Id, footprint: Restore(row: row.Footprint),
                maxStack: row.MaximumStack, weightKilograms: current.WeightKilograms, rotatable: row.Rotatable,
                slot: row.Slot, storage: row.Storage is { } storage ? Restore(row: storage) : null,
                maximumCondition: row.MaximumCondition, appearance: appearance);
    }

    private static SnapshotLocationData Capture(InventoryLocation row)
    {
        (SnapshotLocationKind kind, string? target, string? slot) = row switch
        {
            Equipment held => (SnapshotLocationKind.Equipment, held.SurvivorId, held.Slot),
            CorpseEquipment corpse => (SnapshotLocationKind.CorpseEquipment, corpse.CorpseId, corpse.Slot),
            Ground pile => (SnapshotLocationKind.Ground, pile.PileId, null),
            AnimalBody body => (SnapshotLocationKind.AnimalBody, body.AnimalId, null),
            StashCell => (SnapshotLocationKind.Stash, null, null),
            ContainerCell => (SnapshotLocationKind.Container, null, null),
            _ => throw new InvalidDataException(message: "RUN_SNAPSHOT_LOCATION"),
        };
        var cell = row as GridCell;
        return new SnapshotLocationData
        {
            Kind = kind,
            TargetId = target,
            Slot = slot,
            GridId = cell?.Grid.id,
            X = cell?.X,
            Y = cell?.Y,
            Rotated = cell?.Rotated,
            Footprint = cell is null ? null : Capture(row: cell.Footprint),
        };
    }

    private static InventoryLocation Restore(SnapshotLocationData row)
    {
        if (row.TargetId is null && row.Slot is null && row.GridId is { } grid && row.X is { } x
                && row.Y is { } y && row.Rotated is { } rotated && row.Footprint is { } footprint)
        {
            GridSize size = Restore(row: footprint);
            if (row.Kind is SnapshotLocationKind.Stash && grid is >= 0 and <= int.MaxValue)
            {
                return new StashCell(page: (int)grid, x: x, y: y, rotated: rotated, footprint: size);
            }

            if (row.Kind is SnapshotLocationKind.Container)
            {
                return new ContainerCell(containerId: grid, x: x, y: y, rotated: rotated, footprint: size);
            }
        }

        if (row is { TargetId: { } target, GridId: null, X: null, Y: null, Rotated: null, Footprint: null })
        {
            return row.Kind switch
            {
                SnapshotLocationKind.Equipment when row.Slot is { } slot =>
                    new Equipment(survivorId: target, slot: slot),
                SnapshotLocationKind.CorpseEquipment when row.Slot is { } slot =>
                    new CorpseEquipment(corpseId: target, slot: slot),
                SnapshotLocationKind.Ground when row.Slot is null => new Ground(pileId: target),
                SnapshotLocationKind.AnimalBody when row.Slot is null => new AnimalBody(animalId: target),
                _ => throw new InvalidDataException(message: "RUN_SNAPSHOT_LOCATION"),
            };
        }

        throw new InvalidDataException(message: "RUN_SNAPSHOT_LOCATION");
    }

    private static SnapshotLootData Capture(RunDeathAndLoot.State row)
    {
        return new SnapshotLootData
        {
            Targets = [.. row.Targets.Values.OrderBy(keySelector: target => target.Anchor.Id,
                    comparer: StringComparer.Ordinal).Select(selector: Capture)],
            Deaths = [.. row.Deaths.Values.OrderBy(keySelector: death => death.SurvivorId,
                    comparer: StringComparer.Ordinal).Select(selector: Capture)],
            LastTargetId = row.LastTargetId,
        };
    }

    private static RunDeathAndLoot.State Restore(SnapshotLootData row)
    {
        return new RunDeathAndLoot.State(targets: row.Targets.ToImmutableDictionary(
                keySelector: target => target.Anchor.Id, elementSelector: Restore, keyComparer: StringComparer.Ordinal),
                deaths: row.Deaths.ToImmutableDictionary(keySelector: death => death.SurvivorId,
                        elementSelector: Restore, keyComparer: StringComparer.Ordinal), lastTargetId: row.LastTargetId);
    }

    private static SnapshotPointData Capture(RunWorld.Point row)
    {
        return new SnapshotPointData
        {
            X = row.X,
            Y = row.Y,
        };
    }

    private static RunWorld.Point Restore(SnapshotPointData row)
    {
        return new RunWorld.Point(x: row.X, y: row.Y);
    }

    private static SnapshotVectorData Capture((decimal x, decimal y) row)
    {
        return new SnapshotVectorData
        {
            X = row.x,
            Y = row.y,
        };
    }

    private static (decimal x, decimal y) Restore(SnapshotVectorData row)
    {
        return (row.X, row.Y);
    }

    private static SnapshotSizeData Capture(GridSize row)
    {
        return new SnapshotSizeData
        {
            Width = row.Width,
            Height = row.Height,
        };
    }

    private static GridSize Restore(SnapshotSizeData row)
    {
        return new GridSize(width: row.Width, height: row.Height);
    }

    private static SnapshotRangesData Capture(RunWorld.Ranges row)
    {
        return new SnapshotRangesData
        {
            RefugeUnits = row.RefugeUnits,
            DangerUnits = row.DangerUnits,
            LocalUnits = row.LocalUnits,
            StashUnits = row.StashUnits,
        };
    }

    private static RunWorld.Ranges Restore(SnapshotRangesData row)
    {
        return new RunWorld.Ranges(refugeUnits: row.RefugeUnits, dangerUnits: row.DangerUnits,
                localUnits: row.LocalUnits, stashUnits: row.StashUnits);
    }

    private static SnapshotWorldData Capture(RunWorld row)
    {
        return new SnapshotWorldData
        {
            Origin = Capture(row: row.Origin),
            Ground = row.GroundContactSubunits,
            MainBuilding = Capture(row: row.MainBuilding),
            Ranges = Capture(row: row.Settings),
            Defenses = [.. row.Defenses.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: Capture)],
            Blockers = [.. row.Blockers.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: Capture)],
            Hostiles = [.. row.Hostiles.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: Capture)],
            Anchors = [.. row.Anchors.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: Capture)],
        };
    }

    private static RunWorld Restore(SnapshotWorldData row)
    {
        return new RunWorld(origin: Restore(row: row.Origin), groundContactSubunits: row.Ground,
                mainBuilding: Restore(row: row.MainBuilding), ranges: Restore(row: row.Ranges),
                defenses: [.. row.Defenses.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: Restore)],
                blockers: [.. row.Blockers.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: Restore)],
                hostiles: [.. row.Hostiles.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: Restore)],
                anchors: [.. row.Anchors.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                        .Select(selector: Restore)]);
    }

    private static SnapshotDefenseData Capture(RunWorld.Defense row)
    {
        return new SnapshotDefenseData
        {
            Id = row.Id,
            Contact = Capture(row: row.Contact),
            Completed = row.Completed,
            Living = row.Living,
            IsWall = row.IsWall,
            Health = row.Health,
            Maximum = row.Maximum,
        };
    }

    private static RunWorld.Defense Restore(SnapshotDefenseData row)
    {
        return new RunWorld.Defense(id: row.Id, contact: Restore(row: row.Contact), completed: row.Completed,
                living: row.Living, isWall: row.IsWall, health: row.Health, maximum: row.Maximum);
    }

    private static SnapshotBlockerData Capture(RunWorld.Blocker row)
    {
        return new SnapshotBlockerData
        {
            Id = row.Id,
            Minimum = Capture(row: row.Minimum),
            Maximum = Capture(row: row.Maximum),
        };
    }

    private static RunWorld.Blocker Restore(SnapshotBlockerData row)
    {
        return new RunWorld.Blocker(id: row.Id, minimum: Restore(row: row.Minimum),
                maximum: Restore(row: row.Maximum));
    }

    private static SnapshotHostileData Capture(RunWorld.Hostile row)
    {
        return new SnapshotHostileData
        {
            Id = row.Id,
            Contact = Capture(row: row.Contact),
        };
    }

    private static RunWorld.Hostile Restore(SnapshotHostileData row)
    {
        return new RunWorld.Hostile(id: row.Id, contact: Restore(row: row.Contact));
    }

    private static SnapshotAnchorData Capture(RunWorld.Anchor row)
    {
        return new SnapshotAnchorData
        {
            Id = row.Id,
            Contact = Capture(row: row.Contact),
            Kind = row.Kind,
        };
    }

    private static RunWorld.Anchor Restore(SnapshotAnchorData row)
    {
        return new RunWorld.Anchor(id: row.Id, contact: Restore(row: row.Contact), kind: row.Kind);
    }

    private static SnapshotPopulationData Capture(RunPopulation row)
    {
        return new SnapshotPopulationData
        {
            Survivors = [.. row.Survivors.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                    .Select(selector: Capture)],
            Leases = [.. row.Leases.OrderBy(keySelector: item => item.Slot)
                    .Select(selector: Capture)],
            IssuedBindings = [.. row.IssuedBindings.Order(comparer: StringComparer.Ordinal)],
            LastControlGeneration = row.LastControlGeneration,
        };
    }

    private static RunPopulation Restore(SnapshotPopulationData row)
    {
        return new RunPopulation(survivors: [.. row.Survivors.OrderBy(keySelector: survivor => survivor.Id,
                comparer: StringComparer.Ordinal).Select(selector: Restore)],
                leases: [.. row.Leases.OrderBy(keySelector: lease => lease.Slot).Select(selector: Restore)],
                issuedBindings: row.IssuedBindings.ToImmutableHashSet(equalityComparer: StringComparer.Ordinal),
                lastControlGeneration: row.LastControlGeneration);
    }

    private static SnapshotSurvivorData Capture(RunPopulation.Survivor row)
    {
        return new SnapshotSurvivorData
        {
            Id = row.Id,
            Position = row.PositionSubunitsExact,
            Facing = row.Facing,
            Health = row.Health,
            Stamina = row.Stamina,
            Role = row.Role,
            Height = row.HeightSubunits,
            LastStaminaSpend = row.LastStaminaSpend,
            JumpStartedAt = row.JumpStartedAt,
            SprintFence = row.SprintFence is { } fence
                    ? new SnapshotFenceData { Generation = fence.generation, Sequence = fence.sequence } : null,
            SprintBlock = row.SprintBlock,
            RestStartedAt = row.RestStartedAt,
            FoodAvailableAt = row.FoodAvailableAt,
            AttackAvailableAt = row.AttackAvailableAt,
            MovementPose = row.MovementPose,
            MovementAt = row.MovementAt,
            StrikeAt = row.StrikeAt,
            StrikeAim = row.StrikeAim is { } aim ? Capture(row: aim) : null,
            FlinchAt = row.FlinchAt,
            Hostile = row.Hostile,
        };
    }

    private static RunPopulation.Survivor Restore(SnapshotSurvivorData row)
    {
        return new RunPopulation.Survivor(id: row.Id, positionSubunits: 0, facing: row.Facing,
                health: row.Health, stamina: row.Stamina, role: row.Role)
        {
            PositionSubunitsExact = row.Position,
            HeightSubunits = row.Height,
            LastStaminaSpend = row.LastStaminaSpend,
            JumpStartedAt = row.JumpStartedAt,
            SprintFence = row.SprintFence is { } fence ? (fence.Generation, fence.Sequence) : null,
            SprintBlock = row.SprintBlock,
            RestStartedAt = row.RestStartedAt,
            FoodAvailableAt = row.FoodAvailableAt,
            AttackAvailableAt = row.AttackAvailableAt,
            MovementPose = row.MovementPose,
            MovementAt = row.MovementAt,
            StrikeAt = row.StrikeAt,
            StrikeAim = row.StrikeAim is { } aim ? Restore(row: aim) : null,
            FlinchAt = row.FlinchAt,
            Hostile = row.Hostile,
        };
    }

    private static SnapshotLeaseData Capture(RunPopulation.Lease row)
    {
        return new SnapshotLeaseData
        {
            SessionId = row.SessionId,
            PlayerId = row.PlayerId,
            BindingId = row.BindingId,
            Slot = row.Slot,
            SurvivorId = row.SurvivorId,
            Generation = row.Generation,
            Reassigned = row.Reassigned,
        };
    }

    private static RunPopulation.Lease Restore(SnapshotLeaseData row)
    {
        return new RunPopulation.Lease(sessionId: row.SessionId, playerId: row.PlayerId,
                bindingId: row.BindingId, slot: row.Slot, survivorId: row.SurvivorId, generation: row.Generation,
                reassigned: row.Reassigned);
    }

    private static SnapshotCombatData Capture(RunCombat.State row)
    {
        return new SnapshotCombatData
        {
            FatalHits = [.. row.FatalHits.OrderBy(keySelector: hit => hit.At).ThenBy(
                    keySelector: hit => hit.TargetId, comparer: StringComparer.Ordinal).Select(selector: Capture)],
            Arrows = [.. row.Arrows.OrderBy(keySelector: item => item.Id)
                    .Select(selector: Capture)],
            Impacts = [.. row.Impacts.OrderBy(keySelector: impact => (impact.At, impact.ArrowId))
                    .Select(selector: Capture)],
            LastArrowId = row.LastArrowId,
        };
    }

    private static RunCombat.State Restore(SnapshotCombatData row)
    {
        return new RunCombat.State(fatalHits: [.. row.FatalHits.OrderBy(keySelector: hit => hit.At)
                .ThenBy(keySelector: hit => hit.TargetId, comparer: StringComparer.Ordinal)
                .Select(selector: Restore)],
                arrows: [.. row.Arrows.OrderBy(keySelector: arrow => arrow.Id).Select(selector: Restore)],
                impacts: [.. row.Impacts.OrderBy(keySelector: impact => (impact.At, impact.ArrowId))
                        .Select(selector: Restore)], lastArrowId: row.LastArrowId);
    }

    private static SnapshotHitData Capture(RunDamage.Hit row)
    {
        return new SnapshotHitData
        {
            SourceId = row.SourceId,
            SourceKind = row.SourceKind,
            TargetId = row.TargetId,
            Raw = row.Raw,
            Damage = row.Damage,
            HealthBefore = row.HealthBefore,
            HealthAfter = row.HealthAfter,
            At = row.At,
        };
    }

    private static RunDamage.Hit Restore(SnapshotHitData row)
    {
        return new RunDamage.Hit(sourceId: row.SourceId, targetId: row.TargetId, raw: row.Raw,
                damage: row.Damage, healthBefore: row.HealthBefore, healthAfter: row.HealthAfter, at: row.At,
                sourceKind: row.SourceKind);
    }

    private static SnapshotArrowData Capture(RunProjectiles.Arrow row)
    {
        return new SnapshotArrowData
        {
            Id = row.Id,
            SourceId = row.SourceId,
            SourceKind = row.SourceKind,
            Hostile = row.Hostile,
            Damage = row.Damage,
            LaunchedAt = row.LaunchedAt,
            ExpiresAt = row.ExpiresAt,
            Position = Capture(row: row.Position),
            Velocity = Capture(row: row.Velocity),
            Aim = Capture(row: row.Aim),
        };
    }

    private static RunProjectiles.Arrow Restore(SnapshotArrowData row)
    {
        return new RunProjectiles.Arrow(id: row.Id, sourceId: row.SourceId, hostile: row.Hostile,
                damage: row.Damage, launchedAt: row.LaunchedAt, expiresAt: row.ExpiresAt,
                position: Restore(row: row.Position), velocity: Restore(row: row.Velocity),
                aim: Restore(row: row.Aim), sourceKind: row.SourceKind);
    }

    private static SnapshotAimData Capture(RunCombat.Aim row)
    {
        return new SnapshotAimData
        {
            X = row.X,
            Y = row.Y,
        };
    }

    private static RunCombat.Aim Restore(SnapshotAimData row)
    {
        return new RunCombat.Aim(x: row.X, y: row.Y);
    }

    private static SnapshotImpactData Capture(RunProjectiles.Impact row)
    {
        return new SnapshotImpactData
        {
            ArrowId = row.ArrowId,
            SourceId = row.SourceId,
            SourceKind = row.SourceKind,
            TargetId = row.TargetId,
            Kind = row.Kind,
            At = row.At,
            Damage = row.Damage,
            Hit = row.Hit is { } valueHit ? Capture(row: valueHit) : null,
        };
    }

    private static RunProjectiles.Impact Restore(SnapshotImpactData row)
    {
        return new RunProjectiles.Impact(arrowId: row.ArrowId, targetId: row.TargetId, kind: row.Kind,
                at: row.At, damage: row.Damage, hit: row.Hit is { } valueHit ? Restore(row: valueHit) : null,
                sourceId: row.SourceId, sourceKind: row.SourceKind);
    }

    private static SnapshotLootTargetData Capture(RunDeathAndLoot.Target row)
    {
        return new SnapshotLootTargetData
        {
            Anchor = Capture(row: row.Anchor),
            Generated = row.Generated,
            EmptySince = row.EmptySince,
        };
    }

    private static RunDeathAndLoot.Target Restore(SnapshotLootTargetData row)
    {
        return new RunDeathAndLoot.Target(anchor: Restore(row: row.Anchor), generated: row.Generated)
        {
            EmptySince = row.EmptySince,
        };
    }

    private static SnapshotDeathData Capture(RunDeathAndLoot.Death row)
    {
        return new SnapshotDeathData
        {
            SurvivorId = row.SurvivorId,
            CorpseId = row.CorpseId,
            Contact = Capture(row: row.Contact),
            At = row.At,
            Lease = row.Lease is { } valueLease ? Capture(row: valueLease) : null,
        };
    }

    private static RunDeathAndLoot.Death Restore(SnapshotDeathData row)
    {
        return new RunDeathAndLoot.Death(survivorId: row.SurvivorId, corpseId: row.CorpseId,
                contact: Restore(row: row.Contact), at: row.At,
                lease: row.Lease is { } valueLease ? Restore(row: valueLease) : null);
    }

    private static SnapshotWaitData Capture(RunSuccession.Wait row)
    {
        return new SnapshotWaitData
        {
            BindingId = row.BindingId,
            Epoch = row.Epoch,
            Slot = row.Slot,
            At = row.At,
        };
    }

    private static RunSuccession.Wait Restore(SnapshotWaitData row)
    {
        return new RunSuccession.Wait(bindingId: row.BindingId, epoch: row.Epoch, slot: row.Slot, at: row.At);
    }

    private static SnapshotSuccessionData Capture(RunSuccession.State row)
    {
        return new SnapshotSuccessionData
        {
            Waiting = [.. row.Waiting.OrderBy(keySelector: item => (item.At, item.Slot))
                    .Select(selector: Capture)],
            Seed = row.Seed,
            DrawPosition = row.DrawPosition,
            RuntimeContract = ReplayRandom.PinnedRuntimeContract,
        };
    }

    private static RunSuccession.State Restore(SnapshotSuccessionData row)
    {
        return new RunSuccession.State(waiting: [.. row.Waiting.OrderBy(keySelector: ticket => (ticket.At, ticket.Slot))
                .Select(selector: Restore)], seed: row.Seed,
                drawPosition: row.DrawPosition);
    }
}
