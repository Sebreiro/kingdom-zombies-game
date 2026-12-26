using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Core.Camp.People;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Camp.Duty;

/// <summary>
/// The haul choices that all people of one decide pass share: each loot source with its unclaimed items and their best
/// category rank, worked out when the first person asks for it. A board lives for one
/// <see cref="RunCampPolicy.Decide"/> call. It follows the changes that the people decided before make: another
/// inventory or other anchors drop every answer, and another reservation list drops the answers of the sources whose
/// items were reserved or released. It also knows once for all warriors which side of the camp is attacked, and once
/// for everybody at the bell where the known hostiles stand, because no decision moves or kills a zombie.
/// </summary>
internal sealed class HaulBoard
{
    /// <summary>
    /// Gets the sources with unclaimed items that a survivor at x may walk to, from left to right, each with its items
    /// in (rank, ID) order. The permission must end for good along each direction: a source behind a refused one is
    /// refused too, as <see cref="RunCampSafety.Permit"/> does by day. So a few questions find both ends.
    /// </summary>
    internal IEnumerable<(WorldAnchor anchor, ImmutableArray<InventoryItem> available, int rank)> Choices(
            CampBundle bundle, RunDefinitions definitions, decimal x, Func<decimal, bool> permits)
    {
        Follow(bundle: bundle);
        int middle = Prefix(count: _anchors.Length, holds: index => _anchors[index].Contact.X < x);
        int left = Prefix(count: middle, holds: step => permits(arg: _anchors[middle - 1 - step].Contact.X));
        int right = Prefix(count: _anchors.Length - middle, holds: step =>
                permits(arg: _anchors[middle + step].Contact.X));
        for (int index = middle - left; index < middle + right; index++)
        {
            WorldAnchor anchor = _anchors[index];
            if (!_answers.TryGetValue(key: anchor.Id, value: out (ImmutableArray<InventoryItem> items, int rank) known))
            {
                known = Answer(bundle: bundle, definitions: definitions, sourceId: anchor.Id);
                _answers.Add(key: anchor.Id, value: known);
            }

            if (!known.items.IsEmpty)
            {
                yield return (anchor, known.items, known.rank);
            }
        }
    }

    /// <summary>
    /// Is true for a warrior whose side is attacked (<see cref="SideAttacks"/>). Such a warrior carries no loot. People
    /// of the other roles have no side.
    /// </summary>
    internal bool Attacked(CampPolicyContext context, RunSurvivor survivor)
    {
        _attacks ??= SideAttacks.Of(campaign: context.Interval.Campaign, candidate: context.Candidate);
        return _attacks is (true, _) or (_, true) && SideAllocation.SideOf(definitions: context.Interval.Definitions,
                campaign: context.Interval.Campaign, candidate: context.Candidate, survivorId: survivor.Id) is { } side
                && (side == SiteSide.Left ? _attacks.Value.left : _attacks.Value.right);
    }

    /// <summary>
    /// Gets the world x of the known hostile (<see cref="KnownHostiles"/>) that is nearest to the survivor, or null
    /// without one. It chooses like <see cref="RunCampPolicy.NearestHostile"/>: by the squared contact distance, ties
    /// by ordinal ID.
    /// </summary>
    internal decimal? NearestKnown(CampPolicyContext context, RunSurvivor survivor)
    {
        _hostiles ??= KnownHostiles.Of(campaign: context.Interval.Campaign, candidate: context.Candidate);
        (decimal x, decimal y) origin = RunCombat.Contact(world: context.Candidate.World, survivor: survivor);
        decimal? nearest = null;
        decimal least = decimal.MaxValue;
        foreach ((decimal x, decimal y) in _hostiles.Value)
        {
            decimal square = (x - origin.x) * (x - origin.x) + (y - origin.y) * (y - origin.y);
            if (square < least)
            {
                (nearest, least) = (x, square);
            }
        }

        return nearest;
    }

    /// <summary>
    /// Is true once in a decide pass. A guard tries on what the stash has for it, and that checks the whole inventory a
    /// few times. So only one guard does it in a step, and the next one does it in the next step.
    /// </summary>
    internal bool TakeTrial()
    {
        bool free = !_tried;
        _tried = true;
        return free;
    }

    private readonly Dictionary<string, (ImmutableArray<InventoryItem> items, int rank)> _answers =
            new(comparer: StringComparer.Ordinal);
    private WorldAnchor[] _anchors = [];
    private CampBundle? _seen;
    private (HashSet<long> reserved, HashSet<long> holding)? _claims;
    private (bool left, bool right)? _attacks;
    private ImmutableArray<(decimal x, decimal y)>? _hostiles;
    private bool _tried;

    /// <summary>Counts the first steps for which the condition holds; it must fail for every step after one.</summary>
    private static int Prefix(int count, Func<int, bool> holds)
    {
        int low = 0;
        int high = count;
        while (low < high)
        {
            int half = (low + high) / 2;
            if (holds(arg: half))
            {
                low = half + 1;
            }
            else
            {
                high = half;
            }
        }

        return low;
    }

    /// <summary>Drops every answer that the bundle changed since the last question.</summary>
    private void Follow(CampBundle bundle)
    {
        ImmutableArray<CampReservation> reservations = bundle.Camp.People.Reservations;
        if (_seen is not { } seen || !ReferenceEquals(objA: seen.Inventory, objB: bundle.Inventory)
                || seen.World.Anchors != bundle.World.Anchors)
        {
            _anchors = [.. RunCampLoot.Sources(world: bundle.World).OrderBy(keySelector: anchor => anchor.Contact.X)];
            _answers.Clear();
            _claims = null;
        }
        else if (seen.Camp.People.Reservations != reservations)
        {
            var changed = seen.Camp.People.Reservations.Select(selector: row => row.ItemId).ToHashSet();
            changed.SymmetricExceptWith(other: reservations.Select(selector: row => row.ItemId));
            foreach (long item in changed)
            {
                if (RunCampLoot.SourceOf(inventory: bundle.Inventory, itemId: item) is { } source)
                {
                    _ = _answers.Remove(key: source);
                }
            }

            _claims = null;
        }

        _seen = bundle;
    }

    private (ImmutableArray<InventoryItem> items, int rank) Answer(CampBundle bundle, RunDefinitions definitions,
            string sourceId)
    {
        _claims ??= RunCampLoot.Claims(inventory: bundle.Inventory, people: bundle.Camp.People);
        ImmutableArray<InventoryItem> items = RunCampLoot.Available(inventory: bundle.Inventory,
                definitions: definitions, claims: _claims.Value, sourceId: sourceId);
        return (items, items.IsEmpty ? 0 : RunCampLoot.Rank(definitions: definitions, item: items[0]));
    }
}
