using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;

namespace KingdomZombies.Core.Population;

/// <summary>Stores the ordinary recruits independently of transport participation.</summary>
internal sealed class RunPopulation
{
    internal const long StartingPosition = -8000;

    internal RunPopulation(ImmutableArray<RunSurvivor> survivors, ImmutableArray<ControlLease> leases,
            ImmutableHashSet<string> issuedBindings, long lastControlGeneration)
    {
        Survivors = survivors;
        Leases = leases;
        IssuedBindings = issuedBindings;
        LastControlGeneration = lastControlGeneration;
    }

    internal ImmutableArray<RunSurvivor> Survivors { get; }
    internal ImmutableArray<ControlLease> Leases { get; }
    internal ImmutableHashSet<string> IssuedBindings { get; }
    internal long LastControlGeneration { get; }

    internal static RunPopulation Create(RunDefinitions definitions, string sessionId, string playerId)
    {
        ImmutableArray<RunSurvivor> survivors = [.. Enumerable.Range(start: 1, count: definitions.SurvivorCount)
                .Select(selector: ordinal => new RunSurvivor(id: SurvivorId(ordinal: ordinal),
                        positionSubunits: StartingPosition, facing: 1, health: definitions.MaximumHealth,
                        stamina: definitions.MaximumStamina, role: definitions.InitialRole))];
        return new RunPopulation(survivors: survivors, leases: [new ControlLease(sessionId: sessionId,
                playerId: playerId, bindingId: "local", slot: 1, survivorId: survivors[0].Id, generation: 1)],
                issuedBindings: ImmutableHashSet.Create(equalityComparer: StringComparer.Ordinal, item: "local"),
                lastControlGeneration: 1);
    }

    /// <summary>Formats the canonical survivor ID shared by the starting survivors and every recruit (D-22).</summary>
    internal static string SurvivorId(long ordinal)
    {
        return FormattableString.Invariant(formattable: $"survivor-{ordinal:D2}");
    }

    /// <summary>
    /// Reads the ordinal of a canonical survivor ID (<see cref="SurvivorId"/>: survivor- plus a positive ordinal of at
    /// least two digits, compared ordinally), or null for any other spelling. It is the single ordinal rule of the
    /// People projection and of restore (07-29 1A-IN-01).
    /// </summary>
    internal static long? Ordinal(string id)
    {
        const string Prefix = "survivor-";
        return id.StartsWith(value: Prefix, comparisonType: StringComparison.Ordinal)
                && long.TryParse(s: id.AsSpan(start: Prefix.Length), style: NumberStyles.None,
                        provider: CultureInfo.InvariantCulture, result: out long ordinal)
                && ordinal >= 1 && StringComparer.Ordinal.Equals(x: id, y: SurvivorId(ordinal: ordinal)) ? ordinal
                : null;
    }

    internal RunInventory CreateInitialInventory(RunDefinitions definitions)
    {
        ImmutableArray<InventoryItem>.Builder items = ImmutableArray.CreateBuilder<InventoryItem>();
        foreach (RunSurvivor survivor in Survivors)
        {
            foreach (string id in definitions.StartingOutfit)
            {
                ItemDefinition definition = definitions.Items[id];
                string slot = definition.Slot ?? throw new InvalidOperationException(message: "RUN_OUTFIT_SLOT");
                items.Add(item: new InventoryItem(id: items.Count + 1L, definitionId: id, quantity: 1,
                        condition: definition.MaximumCondition, location: new Equipment(
                                survivorId: survivor.Id, slot: slot), storageGrid: definition.Storage));
            }
        }

        var stash = new StashFilling(bounds: definitions.StashGrid);
        int pages = 1;
        foreach (StartingStack stack in definitions.StartingStash)
        {
            ItemDefinition definition = definitions.Items[stack.ItemId];
            for (int index = 0; index < stack.Count; index++)
            {
                StashCell cell = stash.Take(definition: definition)
                        ?? throw new InvalidOperationException(message: "RUN_STARTING_STASH_FIT");
                pages = Math.Max(val1: pages, val2: cell.Page + 1);
                items.Add(item: new InventoryItem(id: items.Count + 1L, definitionId: definition.Id,
                        quantity: stack.Quantity, condition: definition.MaximumCondition, location: cell,
                        storageGrid: definition.Storage));
            }
        }

        return new RunInventory(items: items.ToImmutable(), stashGrid: definitions.StashGrid, stashPageCount: pages,
                nextItemId: items.Count + 1L);
    }

    /// <summary>
    /// Gives a player a free survivor: the one of <paramref name="survivorId"/> when it is free, else the first one.
    /// Null means that nobody is free or that the player or its number is already there.
    /// </summary>
    internal RunPopulation? Reserve(string sessionId, string playerId, string bindingId, int slot,
            string? survivorId = null)
    {
        if (slot is < 2 or > 4 || Leases.Any(predicate: lease =>
                !StringComparer.Ordinal.Equals(x: sessionId, y: lease.SessionId))
                || string.IsNullOrWhiteSpace(value: bindingId) || IssuedBindings.Contains(item: bindingId)
                || Leases.Any(predicate: lease => lease.Slot == slot
                        || StringComparer.Ordinal.Equals(x: lease.PlayerId, y: playerId)))
        {
            return null;
        }

        ImmutableArray<RunSurvivor> free = Candidates();
        RunSurvivor? available = free.FirstOrDefault(predicate: survivor => StringComparer.Ordinal.Equals(
                x: survivor.Id, y: survivorId)) ?? free.FirstOrDefault();
        if (available is null || LastControlGeneration == long.MaxValue)
        {
            return null;
        }

        long generation = LastControlGeneration + 1;
        var reserved = new ControlLease(sessionId: sessionId, playerId: playerId, bindingId: bindingId, slot: slot,
                survivorId: available.Id, generation: generation);
        return new RunPopulation(survivors: Survivors, leases: Leases.Add(item: reserved),
                issuedBindings: IssuedBindings.Add(item: bindingId), lastControlGeneration: generation);
    }

    /// <summary>
    /// Gives out a binding without a survivor, for a player who waits for one. Null means that it cannot be used.
    /// </summary>
    internal RunPopulation? Issue(string bindingId)
    {
        return string.IsNullOrWhiteSpace(value: bindingId) || IssuedBindings.Contains(item: bindingId) ? null
                : new RunPopulation(survivors: Survivors, leases: Leases,
                        issuedBindings: IssuedBindings.Add(item: bindingId),
                        lastControlGeneration: LastControlGeneration);
    }

    /// <summary>
    /// Ends the control of a binding. The survivor that it led loses the heavy blow that it has in the air. With the
    /// time <paramref name="now"/> of a player who leaves, it also lets its string down and closes its bag, so a player
    /// who gets the survivor in the same moment does not hold what it never began. A survivor that dies keeps both
    /// until the postures settle.
    /// </summary>
    internal RunPopulation Release(string bindingId, decimal? now = null)
    {
        ImmutableArray<RunSurvivor> survivors = Survivors;
        if (FindLease(bindingId: bindingId) is { } ended && ForLease(lease: ended) is { } led)
        {
            RunSurvivor rested = now is { } time ? RunPosture.Rest(survivor: led, now: time)
                    : led.LandsAt.HasValue ? led with { LandsAt = null } : led;
            survivors = ReferenceEquals(objA: rested, objB: led) ? survivors
                    : survivors.Replace(oldValue: led, newValue: rested);
        }

        return new RunPopulation(survivors: survivors, leases: Leases.RemoveAll(match: lease =>
                StringComparer.Ordinal.Equals(x: lease.BindingId, y: bindingId)),
                issuedBindings: IssuedBindings, lastControlGeneration: LastControlGeneration);
    }

    /// <summary>
    /// Gets the survivor with this ID, or null. The rows never change, so the table is built once, on its first use.
    /// For a repeated ID the first row wins.
    /// </summary>
    internal RunSurvivor? Find(string id)
    {
        if (_byId is null)
        {
            var rows = new Dictionary<string, RunSurvivor>(capacity: Survivors.Length,
                    comparer: StringComparer.Ordinal);
            foreach (RunSurvivor survivor in Survivors)
            {
                _ = rows.TryAdd(key: survivor.Id, value: survivor);
            }

            _byId = rows;
        }

        return _byId.GetValueOrDefault(key: id);
    }

    internal ControlLease? FindLease(string bindingId)
    {
        return Leases.FirstOrDefault(predicate: lease => StringComparer.Ordinal.Equals(x: lease.BindingId,
                y: bindingId));
    }

    internal RunSurvivor ForLease(ControlLease lease)
    {
        return Survivors.First(predicate: survivor => StringComparer.Ordinal.Equals(x: survivor.Id,
                y: lease.SurvivorId));
    }

    internal ControlLease? FindLivingControl(string bindingId)
    {
        ControlLease? lease = FindLease(bindingId: bindingId);
        return lease is not null && ForLease(lease: lease).Health > 0 ? lease : null;
    }

    internal RunPopulation Replace(RunSurvivor previous, RunSurvivor current)
    {
        return previous == current ? this : new RunPopulation(
                survivors: Survivors.Replace(oldValue: previous, newValue: current), leases: Leases,
                issuedBindings: IssuedBindings, lastControlGeneration: LastControlGeneration);
    }

    internal RunPopulation Add(RunSurvivor survivor)
    {
        return new RunPopulation(survivors: Survivors.Add(item: survivor), leases: Leases,
                issuedBindings: IssuedBindings, lastControlGeneration: LastControlGeneration);
    }

    /// <summary>Admits a new survivor; every row is kept in the ordinal ID order snapshot restore produces.</summary>
    internal RunPopulation? Admit(RunSurvivor survivor)
    {
        if (Survivors.Any(predicate: existing => StringComparer.Ordinal.Equals(x: existing.Id, y: survivor.Id)))
        {
            return null;
        }

        return new RunPopulation(survivors: [.. Survivors.Add(item: survivor).OrderBy(keySelector: row => row.Id,
                comparer: StringComparer.Ordinal)], leases: Leases, issuedBindings: IssuedBindings,
                lastControlGeneration: LastControlGeneration);
    }

    /// <summary>
    /// Is true while a player lease controls the survivor: the one leased rule every camp duty skips (07-29
    /// 1B-IN-03).
    /// </summary>
    internal bool Leased(string survivorId)
    {
        return Leases.Any(predicate: lease => StringComparer.Ordinal.Equals(x: lease.SurvivorId, y: survivorId));
    }

    /// <summary>
    /// Lists living, non-hostile survivors in ordinal ID order; the single ordinary filter. The people never change, so
    /// the list is made once, and two threads that make it at the same time get equal answers.
    /// </summary>
    internal ImmutableArray<RunSurvivor> Ordinary()
    {
        if (_ordinary.IsDefault)
        {
            _ordinary = [.. Survivors.Where(predicate: survivor => survivor.EligibleForControl)
                    .OrderBy(keySelector: survivor => survivor.Id, comparer: StringComparer.Ordinal)];
        }

        return _ordinary;
    }

    internal ImmutableArray<RunSurvivor> Candidates()
    {
        return [.. Survivors.Where(predicate: survivor => survivor.EligibleForControl
                && !Leased(survivorId: survivor.Id))
                .OrderBy(keySelector: survivor => survivor.Id, comparer: StringComparer.Ordinal)];
    }

    internal RunPopulation AssignSuccessor(ControlLease retired, RunSurvivor successor)
    {
        long generation = checked(LastControlGeneration + 1);
        var lease = new ControlLease(sessionId: retired.SessionId, playerId: retired.PlayerId,
                bindingId: retired.BindingId, slot: retired.Slot, survivorId: successor.Id, generation: generation,
                reassigned: true);
        return new RunPopulation(survivors: Survivors, leases: Leases.Add(item: lease),
                issuedBindings: IssuedBindings, lastControlGeneration: generation);
    }

    private Dictionary<string, RunSurvivor>? _byId;
    private ImmutableArray<RunSurvivor> _ordinary;
}
