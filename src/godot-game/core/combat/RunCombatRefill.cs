using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Combat;

/// <summary>
/// Survivor-based shared combat supply operations beside <see cref="RunCombat"/> (B-19): the automatic empty arrow
/// hand refill from actual carried arrows, the readiness test, stowing, persistent drop piles and the fallback to a
/// usable carried melee weapon or fists. They hold no camp knowledge: callers pass the item IDs they may not touch,
/// create no item and delete none, and every placement passes <see cref="RunInventoryRules.IsValid"/>.
/// </summary>
internal static class RunCombatRefill
{
    /// <summary>The bow item ID RunCombat treats as a bow that needs arrows in the other hand.</summary>
    internal const string BowItem = "IT-07";

    /// <summary>The arrow item ID RunCombat spends from the hand opposite a bow.</summary>
    internal const string ArrowItem = "IT-02";

    /// <summary>Gets the two hand slots in <see cref="RunDefinitions.EquipmentSlots"/> order.</summary>
    internal static ImmutableArray<string> Hands { get; } = ["left-hand", "right-hand"];

    /// <summary>
    /// Moves the survivor's carried, non-hand, non-excluded arrow stack with the lowest item ID whole into its empty
    /// hand when the other hand holds a usable bow; null when there is nothing to do or the result is invalid.
    /// </summary>
    internal static RunInventory? Refill(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string survivorId, ImmutableHashSet<long> excluded)
    {
        (string? bowHand, string? otherHand) = BowHands(inventory: inventory, survivorId: survivorId);
        if (bowHand is null || otherHand is null
                || !Usable(item: inventory.Equipped(survivorId: survivorId, slot: bowHand))
                || inventory.Equipped(survivorId: survivorId, slot: otherHand) is not null)
        {
            return null;
        }

        RunInventory.Item? reserve = inventory.CarriedBy(survivorId: survivorId)
                .Where(predicate: item => IsArrow(item: item) && item.Quantity >= 1 && !InHand(item: item)
                        && !excluded.Contains(item: item.Id))
                .OrderBy(keySelector: item => item.Id).FirstOrDefault();
        return reserve is null ? null : Checked(inventory: RunItemTransfer.Move(inventory: inventory,
                expected: inventory.PathTo(itemId: reserve.Id), destination: new RunInventory.Equipment(
                        survivorId: survivorId, slot: otherHand)), definitions: definitions, population: population);
    }

    /// <summary>
    /// Is true when the survivor can attack now: a usable bow with an arrow stack in the other hand, or a usable
    /// weapon with melee reach in a hand, or fists (no bow held, a hand empty and no usable carried melee weapon
    /// outside the hands to switch to).
    /// </summary>
    internal static bool Ready(RunInventory inventory, RunDefinitions definitions, string survivorId)
    {
        (string? bowHand, string? otherHand) = BowHands(inventory: inventory, survivorId: survivorId);
        if (bowHand is not null && otherHand is not null)
        {
            return Usable(item: inventory.Equipped(survivorId: survivorId, slot: bowHand))
                    && inventory.Equipped(survivorId: survivorId, slot: otherHand) is { } ammo && IsArrow(item: ammo)
                    && ammo.Quantity >= 1;
        }

        RunInventory.Item?[] held = [.. Hands.Select(selector: hand => inventory.Equipped(survivorId: survivorId,
                slot: hand))];
        if (held.Any(predicate: item => item is not null && Melee(item: item, definitions: definitions)))
        {
            return true;
        }

        return held.Any(predicate: item => item is null) && !inventory.CarriedBy(survivorId: survivorId)
                .Any(predicate: item => !InHand(item: item) && Melee(item: item, definitions: definitions));
    }

    /// <summary>
    /// Finds the first free cell for the item in the survivor's carried containers, excluding the item itself and its
    /// descendants: containers by ascending ID, then row, then column, unrotated before rotated.
    /// </summary>
    internal static RunInventory.ContainerCell? FreeCarriedCell(RunInventory inventory, RunDefinitions definitions,
            string survivorId, long itemId)
    {
        if (inventory.Find(itemId: itemId) is not { } item)
        {
            return null;
        }

        foreach (RunInventory.Item container in inventory.CarriedBy(survivorId: survivorId)
                .Where(predicate: candidate => candidate.StorageGrid.HasValue
                        && inventory.PathTo(itemId: candidate.Id)?.Items.Any(predicate: step => step.Id == itemId)
                                == false)
                .OrderBy(keySelector: candidate => candidate.Id))
        {
            if (CellIn(inventory: inventory, definitions: definitions, container: container, item: item)
                    is { } cell)
            {
                return cell;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds the first free cell for the item inside one container (row, then column, unrotated before rotated),
    /// ignoring the item's own current cell; null when nothing fits.
    /// </summary>
    internal static RunInventory.ContainerCell? CellIn(RunInventory inventory, RunDefinitions definitions,
            RunInventory.Item container, RunInventory.Item item)
    {
        if (container.StorageGrid is not { } bounds || container.Id == item.Id)
        {
            return null;
        }

        RunDefinitions.Item rule = definitions.Items[item.DefinitionId];
        RunInventory.ContainerCell[] occupied = [.. inventory.Items.Where(predicate: other => other.Id != item.Id)
                .Select(selector: other => other.Location).OfType<RunInventory.ContainerCell>()
                .Where(predicate: cell => cell.ContainerId == container.Id)];
        bool[] rotations = rule.Rotatable && rule.Footprint.Width != rule.Footprint.Height ? [false, true] : [false];
        for (int y = 0; y < bounds.Height; y++)
        {
            for (int x = 0; x < bounds.Width; x++)
            {
                foreach (bool rotated in rotations)
                {
                    RunInventory.ContainerCell cell = RunItemTransfer.Container(definition: rule,
                            containerId: container.Id, x: x, y: y, rotated: rotated);
                    if (RunInventoryRules.InBounds(cell: cell, bounds: bounds) && !occupied.Any(predicate: other =>
                            RunItemTransfer.Overlaps(first: cell, second: other)))
                    {
                        return cell;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Moves the item into <see cref="FreeCarriedCell"/> without merging, so its ID and Condition are kept; null when
    /// nothing fits or the result is invalid.
    /// </summary>
    internal static RunInventory? Stow(RunInventory inventory, RunDefinitions definitions, RunPopulation population,
            string survivorId, long itemId)
    {
        RunInventory.ContainerCell? cell = FreeCarriedCell(inventory: inventory, definitions: definitions,
                survivorId: survivorId, itemId: itemId);
        return cell is null ? null : Checked(inventory: RunItemTransfer.Move(inventory: inventory,
                expected: inventory.PathTo(itemId: itemId), destination: cell), definitions: definitions,
                population: population);
    }

    /// <summary>
    /// Drops the item at the owner's ground contact into persistent loot: the ordinally smallest Pile anchor at exactly
    /// that point, or a new one with ID <c>{owner}.drop.{n}</c> (the smallest free n from 1). FinishStep's reconcile
    /// adopts a new anchor as a loot target in the same Step, and non-empty loot never ages out; no item is deleted.
    /// </summary>
    internal static Result? DropToPile(RunInventory inventory, RunWorld world, RunDeathAndLoot.State loot,
            RunPopulation.Survivor owner, long itemId)
    {
        var point = new RunWorld.Point(x: world.ActorContact(survivor: owner).X,
                y: world.Origin.Y + world.GroundContactSubunits);
        RunWorld.Anchor? existing = world.Anchors.Where(predicate: anchor => anchor.Kind == RunWorld.Access.Pile
                && anchor.Contact == point).OrderBy(keySelector: anchor => anchor.Id, comparer: StringComparer.Ordinal)
                .Cast<RunWorld.Anchor?>().FirstOrDefault();
        RunWorld next = world;
        string? id = existing?.Id;
        if (id is null)
        {
            id = PileId(world: world, loot: loot, owner: owner.Id);
            if (id is null)
            {
                return null;
            }

            next = world.WithAnchors(anchors: world.Anchors.Add(item: new RunWorld.Anchor(id: id, contact: point,
                    kind: RunWorld.Access.Pile)));
        }

        RunInventory? dropped = RunItemTransfer.Drop(inventory: inventory, expected: inventory.PathTo(itemId: itemId),
                pileId: id);
        return dropped is null ? null : new Result(inventory: dropped, world: next);
    }

    /// <summary>
    /// Switches a survivor that cannot attack to its best usable carried melee weapon or fists (DT-07 fallback): null
    /// when <see cref="Ready"/> holds or nothing can change. The freed hand is the bow's hand, else a hand holding a
    /// broken weapon (left first) when a replacement exists or no hand is empty; its item is stowed first, or dropped
    /// into a persistent pile when no cell fits. The replacement (melee preference index, unlisted after listed, then
    /// higher Condition, then lower ID; excluded IDs never) then moves into the free hand.
    /// </summary>
    internal static Result? Fallback(FoundationSession.RunPublication current, RunPopulation.Survivor survivor,
            ImmutableArray<string> meleePreference, ImmutableHashSet<long> excluded)
    {
        RunInventory inventory = current.Inventory;
        RunDefinitions definitions = current.Definitions;
        if (Ready(inventory: inventory, definitions: definitions, survivorId: survivor.Id))
        {
            return null;
        }

        RunInventory.Item? replacement = Replacement(inventory: inventory, definitions: definitions,
                survivorId: survivor.Id, meleePreference: meleePreference, excluded: excluded);
        string? free = FreedHand(inventory: inventory, definitions: definitions, survivorId: survivor.Id,
                replace: replacement is not null);
        RunWorld world = current.World;
        if (free is not null && inventory.Equipped(survivorId: survivor.Id, slot: free) is { } held)
        {
            if (Stow(inventory: inventory, definitions: definitions, population: current.Population,
                    survivorId: survivor.Id, itemId: held.Id) is { } stowed)
            {
                inventory = stowed;
            }
            else if (DropToPile(inventory: inventory, world: world, loot: current.Loot, owner: survivor,
                    itemId: held.Id) is { } pile)
            {
                (inventory, world) = (pile.Inventory, pile.World);
            }
            else
            {
                return null;
            }
        }

        string? target = free ?? Hands.FirstOrDefault(predicate: hand => inventory.Equipped(survivorId: survivor.Id,
                slot: hand) is null);
        if (replacement is not null && target is not null && Checked(inventory: RunItemTransfer.Move(
                inventory: inventory, expected: inventory.PathTo(itemId: replacement.Id), destination:
                new RunInventory.Equipment(survivorId: survivor.Id, slot: target)), definitions: definitions,
                population: current.Population) is { } armed)
        {
            inventory = armed;
        }

        return ReferenceEquals(objA: inventory, objB: current.Inventory) ? null
                : new Result(inventory: inventory, world: world);
    }

    /// <summary>Is true for an item with Quantity at least 1 and a null or positive Condition.</summary>
    internal static bool Usable(RunInventory.Item? item)
    {
        return item is not null && item.Quantity >= 1 && (item.Condition is not { } condition || condition > 0);
    }

    /// <summary>Is true for a usable combat weapon with a melee reach.</summary>
    internal static bool Melee(RunInventory.Item item, RunDefinitions definitions)
    {
        return Usable(item: item) && definitions.Combat.Weapons.TryGetValue(key: item.DefinitionId,
                value: out RunCombatDefinitions.Attack? attack) && attack.Reach.HasValue;
    }

    /// <summary>Is true for an item held in either hand.</summary>
    internal static bool InHand(RunInventory.Item item)
    {
        return item.Location is RunInventory.Equipment { Slot: "left-hand" or "right-hand" };
    }

    /// <summary>Is true for an arrow item.</summary>
    internal static bool IsArrow(RunInventory.Item item)
    {
        return StringComparer.Ordinal.Equals(x: item.DefinitionId, y: ArrowItem);
    }

    /// <summary>Is true for a bow item.</summary>
    internal static bool IsBow(RunInventory.Item item)
    {
        return StringComparer.Ordinal.Equals(x: item.DefinitionId, y: BowItem);
    }

    private static (string? bowHand, string? otherHand) BowHands(RunInventory inventory, string survivorId)
    {
        foreach (string hand in Hands)
        {
            if (inventory.Equipped(survivorId: survivorId, slot: hand) is { } item && IsBow(item: item))
            {
                return (hand, Hands.Single(predicate: other => !StringComparer.Ordinal.Equals(x: other, y: hand)));
            }
        }

        return (null, null);
    }

    private static RunInventory.Item? Replacement(RunInventory inventory, RunDefinitions definitions,
            string survivorId, ImmutableArray<string> meleePreference, ImmutableHashSet<long> excluded)
    {
        return inventory.CarriedBy(survivorId: survivorId)
                .Where(predicate: item => !InHand(item: item) && !excluded.Contains(item: item.Id)
                        && Melee(item: item, definitions: definitions))
                .OrderBy(keySelector: item => Rank(preference: meleePreference, definitionId: item.DefinitionId))
                .ThenByDescending(keySelector: item => item.Condition ?? 0).ThenBy(keySelector: item => item.Id)
                .FirstOrDefault();
    }

    private static string? FreedHand(RunInventory inventory, RunDefinitions definitions, string survivorId,
            bool replace)
    {
        (string? bowHand, _) = BowHands(inventory: inventory, survivorId: survivorId);
        if (bowHand is not null)
        {
            return bowHand;
        }

        bool full = Hands.All(predicate: hand => inventory.Equipped(survivorId: survivorId, slot: hand) is not null);
        string? broken = Hands.FirstOrDefault(predicate: hand => inventory.Equipped(survivorId: survivorId,
                slot: hand) is { } item && definitions.Combat.Weapons.ContainsKey(key: item.DefinitionId)
                && !Usable(item: item));
        return full ? broken ?? Hands[0] : replace ? broken : null;
    }

    private static int Rank(ImmutableArray<string> preference, string definitionId)
    {
        int index = preference.IndexOf(item: definitionId, startIndex: 0, count: preference.Length,
                equalityComparer: StringComparer.Ordinal);
        return index < 0 ? int.MaxValue : index;
    }

    private static string? PileId(RunWorld world, RunDeathAndLoot.State loot, string owner)
    {
        for (long n = 1; ; n = checked(n + 1))
        {
            string id = FormattableString.Invariant(formattable: $"{owner}.drop.{n}");
            if (id.Length > 128)
            {
                return null;
            }

            if (!world.OccupiesId(id: id) && !loot.Targets.ContainsKey(key: id))
            {
                return id;
            }
        }
    }

    private static RunInventory? Checked(RunInventory? inventory, RunDefinitions definitions, RunPopulation population)
    {
        return inventory is not null && RunInventoryRules.IsValid(inventory: inventory, definitions: definitions,
                population: population) ? inventory : null;
    }

    /// <summary>The inventory and world after a drop or fallback; World changes only when a pile was used.</summary>
    internal sealed record Result
    {
        /// <summary>Creates a result.</summary>
        internal Result(RunInventory inventory, RunWorld world)
        {
            Inventory = inventory;
            World = world;
        }

        /// <summary>Gets the inventory after the operation.</summary>
        internal RunInventory Inventory { get; }

        /// <summary>Gets the world after the operation.</summary>
        internal RunWorld World { get; }
    }
}
