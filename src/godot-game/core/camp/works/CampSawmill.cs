using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.Clock;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Camp.Works;

/// <summary>
/// The sawmill pass of the works slot (specification 17.9, Sawmill) and the helpers of the sawmill stores.
/// <para>
/// Each lumberjack inside a standing sawmill gives it the daylight time of the step as work, and every full time of
/// one wood becomes one wood in the store of that sawmill. The count is exact: there is no chance and no clock of
/// the machine in it, and the work toward the next wood is saved. Work saved under a longer time of one wood counts
/// as one wood at most.
/// </para>
/// <para>
/// A full store stops the count and drops the work toward the next wood. A sawmill that does not stand, because it
/// was destroyed or was never built, loses its store at the next step. An upgrade keeps the store, because the old
/// level stands until the new one is complete.
/// </para>
/// </summary>
internal static class CampSawmill
{
    /// <summary>
    /// Runs the pass once in a step and writes the stores in ordinal id order. The same bundle comes back when no
    /// store changes.
    /// </summary>
    internal static CampBundle Advance(CampBundle candidate, CampInterval interval)
    {
        ArgumentNullException.ThrowIfNull(argument: candidate);
        ArgumentNullException.ThrowIfNull(argument: interval);
        decimal daylight = RunCampClock.Daylight(state: candidate.Camp.Clock, interval: interval);
        ImmutableArray<SawmillStore> stores = [.. candidate.Camp.Sites.Structures
                .Where(predicate: structure => structure.Kind == SiteKind.Sawmill)
                .OrderBy(keySelector: structure => structure.Id, comparer: StringComparer.Ordinal)
                .Select(selector: sawmill => Sawn(candidate: candidate, definitions: interval.Definitions,
                        sawmill: sawmill, daylight: daylight))
                .Where(predicate: store => store.Wood > 0 || store.WorkMilliseconds > 0)];
        RunCamp camp = candidate.Camp.WithWorks(works: candidate.Camp.Works.WithStores(stores: stores));
        return ReferenceEquals(objA: camp, objB: candidate.Camp) ? candidate : candidate.WithCamp(camp: camp);
    }

    /// <summary>Gets the wood in the store of the sawmill, 0 when it has no row.</summary>
    internal static int Wood(CampWorksState state, string id)
    {
        return Of(state: state, id: id).Wood;
    }

    /// <summary>
    /// Takes wood out of the store of the sawmill and keeps the work toward the next wood. The caller puts the same
    /// amount into the hands of a survivor in the same bundle. More than the store holds, or less than one, is a
    /// mistake of the caller and throws.
    /// </summary>
    internal static CampWorksState Take(CampWorksState state, string id, int quantity)
    {
        SawmillStore store = Of(state: state, id: id);
        ArgumentOutOfRangeException.ThrowIfLessThan(value: quantity, other: 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value: quantity, other: store.Wood);
        var left = new SawmillStore(id: id, wood: store.Wood - quantity, workMilliseconds: store.WorkMilliseconds);
        return state.WithStores(stores: [.. state.Stores
                .Select(selector: row => StringComparer.Ordinal.Equals(x: row.Id, y: id) ? left : row)
                .Where(predicate: row => row.Wood > 0 || row.WorkMilliseconds > 0)]);
    }

    /// <summary>
    /// Is true while the sawmill works: it is day, the sawmill stands, a lumberjack is inside and the store is not
    /// full. During an alarm nobody is inside, so the sawmill does not work then, and in the evening only a crew that a
    /// hostile near the door keeps inside goes on.
    /// </summary>
    internal static bool Working(RunPublication root, CampStructure structure)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: structure);
        return !root.Camp.Clock.Night
                && CampBuildingSites.Capacity(world: root.World, definitions: root.Definitions, structure: structure)
                        is { } level
                && Wood(state: root.Camp.Works, id: structure.Id) < level.WoodStore
                && CampShelter.Inside(population: root.Population, buildingId: structure.Id) > 0;
    }

    /// <summary>
    /// Refuses restored stores that the game never writes (<c>SAWMILL_STORE</c>): ids that do not ascend strictly in
    /// ordinal order or that name no sawmill record, wood outside 0 to the highest store a level may have, work
    /// outside 0 to below the longest time that one wood may take, and a row with neither wood nor work. The sawmill
    /// need not stand: a store is dropped one step after the sawmill fell.
    /// </summary>
    internal static void Validate(RunPublication root, CampWorksState state)
    {
        ArgumentNullException.ThrowIfNull(argument: root);
        ArgumentNullException.ThrowIfNull(argument: state);
        RunCamp.Require(valid: !state.Stores.IsDefault, problem: "SAWMILL_STORE");
        string? previous = null;
        foreach (SawmillStore store in state.Stores)
        {
            RunCamp.Require(valid: RunCamp.ValidId(id: store.Id)
                    && (previous is null || string.CompareOrdinal(strA: previous, strB: store.Id) < 0)
                    && RunCampSites.Find(state: root.Camp.Sites, id: store.Id) is { Kind: SiteKind.Sawmill }
                    && store.Wood is >= 0 and <= CampBuildingsReader.MaximumStore
                    && store.WorkMilliseconds >= 0 && store.WorkMilliseconds < MaximumSawMilliseconds
                    && (store.Wood > 0 || store.WorkMilliseconds > 0), problem: "SAWMILL_STORE");
            previous = store.Id;
        }
    }

    /// <summary>
    /// The longest time of one wood that a configuration may give, in milliseconds. The work toward the next wood is
    /// always below it.
    /// </summary>
    private const decimal MaximumSawMilliseconds = RunDefinitions.MaximumDurationSeconds * 1000m;

    /// <summary>Gets the store row of the sawmill, or an empty one when it has none.</summary>
    private static SawmillStore Of(CampWorksState state, string id)
    {
        return state.Stores.FirstOrDefault(predicate: store => StringComparer.Ordinal.Equals(x: store.Id, y: id))
                ?? new SawmillStore(id: id, wood: 0, workMilliseconds: 0);
    }

    /// <summary>
    /// Gives the store of one sawmill after the step. The lumberjacks that count are the survivors inside, at most
    /// the workers of the level. The rest of the work after the last full wood is taken with the exact remainder, so
    /// one long step and many short ones give the same wood.
    /// </summary>
    private static SawmillStore Sawn(CampBundle candidate, RunDefinitions definitions, CampStructure sawmill,
            decimal daylight)
    {
        if (CampBuildingSites.Capacity(world: candidate.World, definitions: definitions, structure: sawmill)
                is not { } level)
        {
            return new SawmillStore(id: sawmill.Id, wood: 0, workMilliseconds: 0);
        }

        SawmillStore store = Of(state: candidate.Camp.Works, id: sawmill.Id);
        int room = level.WoodStore - store.Wood;
        if (room <= 0)
        {
            return new SawmillStore(id: store.Id, wood: store.Wood, workMilliseconds: 0);
        }

        int crew = Math.Min(val1: level.Workers, val2: CampShelter.Inside(population: candidate.Population,
                buildingId: sawmill.Id));
        if (crew == 0 || daylight <= 0)
        {
            return store;
        }

        decimal perWood = definitions.Camp.Buildings.SawMillisecondsPerWood;
        decimal total = Math.Min(val1: store.WorkMilliseconds, val2: perWood) + crew * daylight;
        decimal rest = total % perWood;
        decimal made = (total - rest) / perWood;
        return made >= room ? new SawmillStore(id: store.Id, wood: level.WoodStore, workMilliseconds: 0)
                : new SawmillStore(id: store.Id, wood: store.Wood + (int)made, workMilliseconds: rest);
    }
}
