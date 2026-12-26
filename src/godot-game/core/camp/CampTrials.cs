using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;

namespace KingdomZombies.Core.Camp;

/// <summary>
/// Remembers the answers of the costly trials of the camp duties, so that a trial does not run again on every step. A
/// trial moves things on a copy of the inventory to see whether it helps, for example a walk that makes room or a
/// weapon that shall come into a hand. The host steps once for each drawn frame, and between two frames mostly nothing
/// changes.
/// <para>
/// An answer holds while everything it can depend on is the same: the job of the survivor, the goods on its record,
/// the things that it carries, the things in the stash, and the question, which names whatever else the trial reads.
/// So a new thing in the stash or in the pack brings a new trial at once. As a second guard no answer is older than
/// the decision interval of equipment (DT-07).
/// </para>
/// <para>
/// This memory changes no decision: a trial that would run again gives the same answer. So it is no part of the run, it
/// is not saved, and a restored run starts with an empty one, also when the session goes on with it. An answer also
/// depends on the saved rules of old things (<see cref="RunSavedLayout"/>). They stay the same as long as a run goes
/// on, and only a restore brings others, so an answer does not list them. Each session owns one memory and hands it on
/// with <see cref="CampInterval.Trials"/>.
/// </para>
/// <para>
/// Each answer holds a whole inventory. So the first question of a step drops every answer that nobody asked for in the
/// step before, and the memory holds only the answers of two steps.
/// </para>
/// </summary>
internal sealed class CampTrials
{
    /// <summary>
    /// Gives the remembered answer to the question, or runs the trial and remembers what it says. The answer must hold
    /// no part of the inventory, only ids and flags, because the rest of the inventory may have changed since.
    /// </summary>
    internal T Ask<T>(CampPolicyContext context, RunSurvivor survivor, CampActivity activity, string question,
            Func<T> trial) where T : notnull
    {
        ArgumentNullException.ThrowIfNull(argument: context);
        ArgumentNullException.ThrowIfNull(argument: survivor);
        ArgumentNullException.ThrowIfNull(argument: activity);
        ArgumentNullException.ThrowIfNull(argument: trial);
        (string, string) key = (survivor.Id, question);
        RunInventory inventory = context.Candidate.Inventory;
        CampInterval interval = context.Interval;
        Enter(interval: interval);
        if ((_answers.TryGetValue(key: key, value: out Answer? known)
                || _before.TryGetValue(key: key, value: out known)) && known.Given is T given
                && StringComparer.Ordinal.Equals(x: known.Role, y: survivor.Role)
                && known.Cargo.SequenceEqual(second: activity.Cargo)
                && interval.Now - known.At < interval.Definitions.Camp.Jobs.Equipment.DecisionIntervalMilliseconds
                && (ReferenceEquals(objA: known.Inventory, objB: inventory) || known.Things.SequenceEqual(
                        second: Things(inventory: inventory, survivorId: survivor.Id))))
        {
            _answers[key] = known with { Inventory = inventory };
            return given;
        }

        T answer = trial();
        _answers[key] = new Answer(given: answer, role: survivor.Role, cargo: activity.Cargo, inventory: inventory,
                things: Things(inventory: inventory, survivorId: survivor.Id), at: interval.Now);
        return answer;
    }

    /// <summary>The key of the stash among the owners. No survivor has an empty id.</summary>
    private const string StashOwner = "";

    /// <summary>The answers that somebody asked for in the current step.</summary>
    private Dictionary<(string survivorId, string question), Answer> _answers = [];

    /// <summary>The answers that somebody asked for in the step before.</summary>
    private Dictionary<(string survivorId, string question), Answer> _before = [];
    private CampInterval? _step;
    private RunInventory? _sorted;
    private ILookup<string, InventoryItem> _owners = Array.Empty<InventoryItem>().ToLookup(
            keySelector: _ => StashOwner, comparer: StringComparer.Ordinal);

    /// <summary>
    /// Begins a new step at its first question. The answers of the last step stay for this one, unless nobody asked
    /// anything in the step before, and all older answers go.
    /// </summary>
    private void Enter(CampInterval interval)
    {
        if (ReferenceEquals(objA: _step, objB: interval))
        {
            return;
        }

        (_before, _answers) = (_answers, _before);
        _answers.Clear();
        if (_step?.Now != interval.Previous)
        {
            _before.Clear();
        }

        _step = interval;
    }

    /// <summary>
    /// Lists what the survivor carries and what lies in the stash, at any depth, in the order of the inventory. An
    /// inventory is sorted by its owners once, for all survivors that ask about it.
    /// </summary>
    private ImmutableArray<InventoryItem> Things(RunInventory inventory, string survivorId)
    {
        if (!ReferenceEquals(objA: _sorted, objB: inventory))
        {
            var items = inventory.Items.ToDictionary(keySelector: item => item.Id);
            _owners = inventory.Items.Select(selector: item => (item, root: Root(items: items, item: item)))
                    .Where(predicate: row => row.root is StashCell or Equipment)
                    .ToLookup(keySelector: row => row.root is Equipment held ? held.SurvivorId : StashOwner,
                            elementSelector: row => row.item, comparer: StringComparer.Ordinal);
            _sorted = inventory;
        }

        return [.. _owners[key: survivorId], .. _owners[key: StashOwner]];
    }

    /// <summary>Gets the outermost location of an item. In a valid inventory no container holds itself.</summary>
    private static InventoryLocation Root(Dictionary<long, InventoryItem> items, InventoryItem item)
    {
        InventoryItem current = item;
        while (current.Location is ContainerCell cell && items.TryGetValue(key: cell.ContainerId,
                value: out InventoryItem? container))
        {
            current = container;
        }

        return current.Location;
    }

    /// <summary>One remembered answer with everything that it depends on.</summary>
    private sealed record Answer
    {
        internal Answer(object given, string role, ImmutableArray<long> cargo, RunInventory inventory,
                ImmutableArray<InventoryItem> things, long at)
        {
            Given = given;
            Role = role;
            Cargo = cargo;
            Inventory = inventory;
            Things = things;
            At = at;
        }

        internal object Given { get; }
        internal string Role { get; }
        internal ImmutableArray<long> Cargo { get; }
        internal RunInventory Inventory { get; init; }
        internal ImmutableArray<InventoryItem> Things { get; }
        internal long At { get; }
    }
}
