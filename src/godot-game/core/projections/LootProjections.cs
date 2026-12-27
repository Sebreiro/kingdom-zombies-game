using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using KingdomZombies.Core.World;

namespace KingdomZombies.Core.Projections;

/// <summary>Builds the public rows of the places where items lie: the stash, the piles and the corpses.</summary>
internal static class LootProjections
{
    /// <summary>
    /// The most items of one pile that everybody sees lying there. The rest is still in the pile, and the inventory
    /// shows it.
    /// </summary>
    internal const int MostItems = 24;

    /// <summary>
    /// Gets the stash, the piles and the corpses of survivors; the bodies are the corpses of zombies, which have rows
    /// of their own. A pile on unexplored ground has no row: it shows where a zombie died that nobody can know. A pile
    /// names the kinds of the items that lie openly in it, because everybody sees them, but not their number, their
    /// condition or what is inside a bag.
    /// </summary>
    internal static ImmutableArray<JsonElement> Loot(RunPublication root, HashSet<string> bodies)
    {
        ILookup<string, InventoryItem> lying = root.Inventory.Items.Where(predicate: item => item.Location is Ground)
                .ToLookup(keySelector: item => ((Ground)item.Location).PileId, comparer: StringComparer.Ordinal);
        return [.. root.World.Anchors.Where(predicate: anchor => anchor.Kind == WorldAccess.Stash
                || root.Loot.Targets.TryGetValue(key: anchor.Id, value: out LootTarget? target)
                        && target.Anchor == anchor && !bodies.Contains(item: anchor.Id)
                        && !CampaignProjections.HiddenLoot(root: root, id: anchor.Id))
                .Select(selector: anchor => JsonSerializer.SerializeToElement(value: new
                {
                    anchor.Id,
                    anchor.Contact.X,
                    anchor.Contact.Y,
                    Kind = anchor.Kind.ToString(),
                    Items = anchor.Kind == WorldAccess.Pile ? Kinds(items: lying[key: anchor.Id]) : [],
                }))];
    }

    private static ImmutableArray<string> Kinds(IEnumerable<InventoryItem> items)
    {
        return [.. items.OrderBy(keySelector: item => item.Id).Take(count: MostItems)
                .Select(selector: item => item.DefinitionId)];
    }
}
