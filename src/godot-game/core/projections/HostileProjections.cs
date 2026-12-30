using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using KingdomZombies.Core.Campaign.Definitions;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;

namespace KingdomZombies.Core.Projections;

/// <summary>
/// Builds the public rows of the living zombies and of their corpses. One row is a chunk of up to
/// <see cref="ChunkSize"/> zombies in ordinal ID order with one list for each value. Places are in steps of 10
/// subunits. The rare values (strikes, flinches and heights) are lists of short rows that start with the index in the
/// chunk. The hits, falls and wind-ups of a fight are such lists too, and a chunk without any of them has no such list.
/// </summary>
internal static class HostileProjections
{
    internal const int ChunkSize = 128;

    /// <summary>The pairs of slot and item that a zombie shows, with the letter of each pair.</summary>
    internal static ImmutableArray<(string slot, string item, char letter)> Letters => _letters;

    /// <summary>Is true for a hostile row with the role of an archetype; a test stand-in is no zombie.</summary>
    internal static bool IsZombie(RunDefinitions definitions, RunSurvivor survivor)
    {
        return survivor.Hostile && definitions.Campaign.Zombies.Archetypes.ContainsKey(key: survivor.Role);
    }

    /// <summary>Gets the worn and held items of each survivor and zombie by its ID.</summary>
    internal static ILookup<string, InventoryItem> Worn(RunPublication root)
    {
        return Gear(root: root, owner: place => (place as Equipment)?.SurvivorId);
    }

    /// <summary>Gets the items that a corpse still wears by the ID of the corpse.</summary>
    internal static ILookup<string, InventoryItem> Buried(RunPublication root)
    {
        return Gear(root: root, owner: place => (place as CorpseEquipment)?.CorpseId);
    }

    /// <summary>
    /// Gets the chunks of the living zombies on explored ground. The lookup gives the worn items of each survivor ID.
    /// The chunks are cut after the hidden zombies are out, so no chunk has a gap that tells of them.
    /// </summary>
    internal static ImmutableArray<JsonElement> Alive(RunPublication root, ILookup<string, InventoryItem> worn)
    {
        return [.. root.Population.Survivors.Where(predicate: row => row.Health > 0
                && IsZombie(definitions: root.Definitions, survivor: row) && CampaignProjections.Visible(root: root,
                        x: RunCombat.Contact(world: root.World, survivor: row).x))
                .OrderBy(keySelector: row => row.Id, comparer: StringComparer.Ordinal).Chunk(size: ChunkSize)
                .Select(selector: (rows, index) => Hostiles(root: root, rows: rows, index: index, worn: worn))];
    }

    /// <summary>
    /// Gets the chunks of the zombie corpses on explored ground. The lookup gives the worn items of each corpse ID.
    /// </summary>
    internal static ImmutableArray<JsonElement> Dead(RunPublication root,
            ImmutableArray<(LootDeath death, RunSurvivor zombie)> fallen, ILookup<string, InventoryItem> worn)
    {
        return [.. fallen.Where(predicate: row => CampaignProjections.Visible(root: root, x: row.death.Contact.X))
                .Chunk(size: ChunkSize)
                .Select(selector: (rows, index) => Bodies(root: root, rows: rows, index: index, worn: worn))];
    }

    /// <summary>Lists the dead zombies whose corpse still lies there, in ordinal ID order.</summary>
    internal static ImmutableArray<(LootDeath death, RunSurvivor zombie)> Fallen(RunPublication root)
    {
        if (root.Loot.Deaths.IsEmpty)
        {
            return [];
        }

        var zombies = new List<(LootDeath death, RunSurvivor zombie)>();
        foreach (RunSurvivor row in root.Population.Survivors)
        {
            if (row.Health <= 0 && IsZombie(definitions: root.Definitions, survivor: row)
                    && root.Loot.Deaths.TryGetValue(key: row.Id, value: out LootDeath? death)
                    && root.Loot.Targets.ContainsKey(key: death.CorpseId))
            {
                zombies.Add(item: (death, row));
            }
        }

        return [.. zombies.OrderBy(keySelector: row => row.zombie.Id, comparer: StringComparer.Ordinal)];
    }

    // The client shows a flinch for this time, so an older one needs no row.
    private const long FlinchMilliseconds = 300;
    private const decimal Step = 10;
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmn";

    // A chunk leaves out the columns of a fight in which no zombie has a value.
    private static readonly JsonSerializerOptions _sparse =
            new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private static readonly string[] _held =
            ["IT-02", "IT-03", "IT-04", "IT-05", "IT-06", "IT-07", "IT-08", "IT-09", "IT-10"];

    private static readonly (string slot, string[] items)[] _slots =
    [
        ("headwear", ["IT-14", "IT-18"]), ("face", ["IT-15"]), ("torso-clothing", ["IT-11", "IT-13"]),
        ("legs", ["IT-12"]), ("body-armor", ["IT-19", "IT-20"]), ("gloves", ["IT-16"]), ("boots", ["IT-17"]),
        ("backpack", ["IT-23", "IT-24"]), ("belt", ["IT-21"]), ("cloak", []),
        ("left-hand", _held), ("right-hand", _held),
    ];

    // No zombie comes with a tool, potatoes, a cloak or a shield, but a player can put them on its corpse.
    private static readonly (string slot, string[] items)[] _placed =
    [
        ("left-hand", ["IT-25", "IT-26", "IT-28"]), ("right-hand", ["IT-25", "IT-26", "IT-28"]),
        ("cloak", ["IT-30"]), ("left-hand", ["IT-31"]), ("right-hand", ["IT-31"]),
    ];

    private static readonly ImmutableArray<(string slot, string item, char letter)> _letters = [.. _slots
            .Concat(second: _placed)
            .SelectMany(selector: place => place.items.Select(selector: item => (place.slot, item)))
            .Select(selector: (pair, index) => (pair.slot, pair.item, Alphabet[index: index]))];

    private static readonly FrozenDictionary<(string slot, string item), (int order, string whole, string broken)>
            _codes = _letters.ToFrozenDictionary(keySelector: row => (row.slot, row.item), elementSelector: row =>
                    (Array.FindIndex(array: _slots, match: place => StringComparer.Ordinal.Equals(x: place.slot,
                            y: row.slot)), row.letter.ToString(), row.letter + "!"));

    /// <summary>Groups the items by the owner that their place names; an item without one is left out.</summary>
    private static ILookup<string, InventoryItem> Gear(RunPublication root, Func<InventoryLocation, string?> owner)
    {
        var items = new List<(string owner, InventoryItem item)>();
        foreach (InventoryItem item in root.Inventory.Items)
        {
            if (owner(arg: item.Location) is { } id)
            {
                items.Add(item: (id, item));
            }
        }

        return items.ToLookup(keySelector: row => row.owner, elementSelector: row => row.item,
                comparer: StringComparer.Ordinal);
    }

    private static JsonElement Hostiles(RunPublication root, RunSurvivor[] rows, int index,
            ILookup<string, InventoryItem> worn)
    {
        long now = root.ElapsedMilliseconds;
        long[] places = new long[rows.Length];
        int[] bits = new int[rows.Length];
        string[] looks = new string[rows.Length];
        var strikes = new List<object?[]>();
        var flinches = new List<decimal[]>();
        var heights = new List<long[]>();
        var fights = new HostileFightColumns();
        for (int at = 0; at < rows.Length; at++)
        {
            RunSurvivor row = rows[at];
            (decimal x, decimal y) = RunCombat.Contact(world: root.World, survivor: row);
            places[at] = Steps(value: x);
            (looks[at], InventoryItem? left, InventoryItem? right) = Look(items: worn[key: row.Id]);
            bits[at] = Bits(row: row, movement: Movement(row: row, now: now),
                    ready: Ready(left: left, right: right), shields: RunShields.Raised(population: root.Population,
                            rules: root.Definitions.Combat, survivor: row, left: left, right: right, now: now),
                    hurt: FightProjections.Hurt(definitions: root.Definitions, survivor: row));
            AddHeight(heights: heights, root: root, index: at, y: y);
            if (row.StrikeAt is { } since && row.AttackAvailableAt is { } until && until > now)
            {
                strikes.Add(item: [at, since, until, row.StrikeAim?.X, row.StrikeAim?.Y, row.Strikes]);
            }

            if (row.FlinchAt is { } flinch && now - flinch < FlinchMilliseconds)
            {
                flinches.Add(item: [at, flinch]);
            }

            fights.Add(index: at, row: row, now: now);
        }

        return JsonSerializer.SerializeToElement(value: new
        {
            Id = FormattableString.Invariant(formattable: $"h.{index}"),
            Ids = rows.Select(selector: row => row.Id),
            X = places,
            Bits = bits,
            Looks = looks,
            Strikes = strikes,
            Flinches = flinches,
            Heights = heights,
            fights.Hits,
            fights.Falls,
            fights.WindUps,
        }, options: _sparse);
    }

    private static JsonElement Bodies(RunPublication root, (LootDeath death, RunSurvivor zombie)[] rows, int index,
            ILookup<string, InventoryItem> worn)
    {
        int[] bits = new int[rows.Length];
        string[] looks = new string[rows.Length];
        var heights = new List<long[]>();
        for (int at = 0; at < rows.Length; at++)
        {
            (LootDeath death, RunSurvivor zombie) = rows[at];
            (looks[at], InventoryItem? left, InventoryItem? right) = Look(items: worn[key: death.CorpseId]);
            bits[at] = Bits(row: zombie, movement: 0, ready: Ready(left: left, right: right));
            AddHeight(heights: heights, root: root, index: at, y: death.Contact.Y);
        }

        return JsonSerializer.SerializeToElement(value: new
        {
            Id = FormattableString.Invariant(formattable: $"b.{index}"),
            Ids = rows.Select(selector: row => row.zombie.Id),
            Targets = rows.Select(selector: row => row.death.CorpseId),
            X = rows.Select(selector: row => Steps(value: row.death.Contact.X)),
            Bits = bits,
            Looks = looks,
            Heights = heights,
            Died = rows.Select(selector: row => row.death.At),
        });
    }

    private static long Steps(decimal value)
    {
        return decimal.ToInt64(d: decimal.Round(d: value / Step, decimals: 0, mode: MidpointRounding.AwayFromZero));
    }

    private static void AddHeight(List<long[]> heights, RunPublication root, int index, decimal y)
    {
        if (y != root.World.Origin.Y + root.World.GroundContactSubunits)
        {
            heights.Add(item: [index, Steps(value: y)]);
        }
    }

    private static int Movement(RunSurvivor row, long now)
    {
        return row.JumpStartedAt.HasValue ? 3 : row.MovementAt != now ? 0 : row.MovementPose switch
        {
            "walk" => 1,
            "faster" => 2,
            _ => 0,
        };
    }

    /// <summary>
    /// Packs the facing, the movement, the archetype, a ready arrow, the raised shields of the left and of the right
    /// hand and whether the zombie is hurt into one number. A corpse has no shield up and is not hurt.
    /// </summary>
    private static int Bits(RunSurvivor row, int movement, bool ready, (bool left, bool right) shields = default,
            bool hurt = false)
    {
        int archetype = ProgressionReader.ArchetypeIds.IndexOf(item: row.Role, startIndex: 0,
                count: ProgressionReader.ArchetypeIds.Length, equalityComparer: StringComparer.Ordinal);
        return (row.Facing > 0 ? 1 : 0) | (movement << 1) | (archetype << 3) | (ready ? 1 << 6 : 0)
                | (shields.left ? 1 << 7 : 0) | (shields.right ? 1 << 8 : 0) | (hurt ? 1 << 9 : 0);
    }

    /// <summary>Is true when one hand holds a bow and the other one arrows.</summary>
    private static bool Ready(InventoryItem? left, InventoryItem? right)
    {
        return (left?.DefinitionId, right?.DefinitionId) is ("IT-07", "IT-02") or ("IT-02", "IT-07");
    }

    /// <summary>
    /// Gets the letters of the worn and held items in the order of the slots, and the things in the two hands. An
    /// item without a letter is left out: it must not stop the picture of everything else.
    /// </summary>
    private static (string look, InventoryItem? left, InventoryItem? right) Look(IEnumerable<InventoryItem> items)
    {
        string?[] letters = new string?[_slots.Length];
        InventoryItem? left = null;
        InventoryItem? right = null;
        foreach (InventoryItem item in items)
        {
            string slot = item.Location switch
            {
                Equipment worn => worn.Slot,
                CorpseEquipment body => body.Slot,
                _ => "",
            };
            left = slot is "left-hand" ? item : left;
            right = slot is "right-hand" ? item : right;
            if (_codes.TryGetValue(key: (slot, item.DefinitionId),
                    value: out (int order, string whole, string broken) code))
            {
                letters[code.order] ??= item.Condition == 0 ? code.broken : code.whole;
            }
        }

        return (string.Concat(values: letters), left, right);
    }
}
