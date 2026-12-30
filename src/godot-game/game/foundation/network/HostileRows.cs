using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// Knows the format of a chunk of zombies in the public world: it checks an arriving chunk and reads its entries. A
/// chunk holds one list for each value, and short rows that start with the index of a zombie for the rare values.
/// Places are in steps of 10 subunits. The number in <c>Bits</c> holds the facing (1), the movement (2 and 4), the
/// archetype (8 to 32), a ready arrow (64) and, for a living zombie only, the raised shield of the left hand (128),
/// that of the right hand (256) and whether it is hurt (512). <see cref="HostileFights"/> knows the lists of a fight.
/// </summary>
internal static class HostileRows
{
    internal const int MaximumEntries = 128;

    /// <summary>The archetypes in the order of their codes in <c>Bits</c>.</summary>
    internal static ImmutableArray<string> Archetypes { get; } =
            ["shambler", "runner", "brute", "armored", "spitter", "archer", "bloater"];

    /// <summary>The pairs of drawn slot and item in the order of their letters, A to Z and then a to n.</summary>
    internal static ImmutableArray<(string slot, string item)> Letters { get; } =
    [
        ("headwear", "IT-14"), ("headwear", "IT-18"), ("face", "IT-15"), ("torso", "IT-11"), ("torso", "IT-13"),
        ("legs", "IT-12"), ("armor", "IT-19"), ("armor", "IT-20"), ("gloves", "IT-16"), ("boots", "IT-17"),
        ("backpack", "IT-23"), ("backpack", "IT-24"), ("belt", "IT-21"),
        ("left", "IT-02"), ("left", "IT-03"), ("left", "IT-04"), ("left", "IT-05"), ("left", "IT-06"),
        ("left", "IT-07"), ("left", "IT-08"), ("left", "IT-09"), ("left", "IT-10"),
        ("right", "IT-02"), ("right", "IT-03"), ("right", "IT-04"), ("right", "IT-05"), ("right", "IT-06"),
        ("right", "IT-07"), ("right", "IT-08"), ("right", "IT-09"), ("right", "IT-10"),
        ("left", "IT-25"), ("left", "IT-26"), ("left", "IT-28"),
        ("right", "IT-25"), ("right", "IT-26"), ("right", "IT-28"), ("cloak", "IT-30"),
        ("left", "IT-31"), ("right", "IT-31"),
    ];

    internal static bool IsCollection(string name)
    {
        return name is "Hostiles" or "Bodies";
    }

    /// <summary>
    /// Checks one arriving chunk or throws WIRE_HOSTILES or WIRE_BODIES: the exact columns with 1 to 128 entries of
    /// equal length, and each value within its limits. Only the lists of a fight can be missing.
    /// </summary>
    internal static void Validate(string collection, JsonElement row)
    {
        string[] names = collection is "Bodies" ? _dead : _living;
        JsonElement[] columns = Columns(collection: collection, names: names, row: row);
        int count = columns[1].ValueKind == JsonValueKind.Array ? columns[1].GetArrayLength() : 0;
        bool valid = count is >= 1 and <= MaximumEntries && Identity(value: columns[0]);
        for (int index = 1; valid && index < columns.Length; index++)
        {
            valid = columns[index].ValueKind == JsonValueKind.Undefined
                    || columns[index].ValueKind == JsonValueKind.Array
                            && Column(name: names[index], column: columns[index], count: count,
                                    bits: collection is "Bodies" ? 127 : 1023);
        }

        Require(valid: valid && Guards(bits: columns[Array.IndexOf(array: names, value: "Bits")],
                looks: columns[Array.IndexOf(array: names, value: "Looks")]), collection: collection);
    }

    /// <summary>
    /// Reads the entries of a chunk that the own host made or that <see cref="Validate"/> accepted. A zombie without
    /// a height stands on the ground.
    /// </summary>
    internal static ImmutableArray<HostileEntry> Read(string collection, JsonElement row, double ground)
    {
        bool dead = collection is "Bodies";
        JsonElement ids = row.GetProperty(propertyName: "Ids");
        JsonElement places = row.GetProperty(propertyName: "X");
        JsonElement bits = row.GetProperty(propertyName: "Bits");
        JsonElement looks = row.GetProperty(propertyName: "Looks");
        JsonElement targets = dead ? row.GetProperty(propertyName: "Targets") : default;
        JsonElement died = dead ? row.GetProperty(propertyName: "Died") : default;
        int count = ids.GetArrayLength();
        JsonElement[] heights = Sparse(row: row, name: "Heights", count: count);
        JsonElement[] strikes = dead ? new JsonElement[count] : Sparse(row: row, name: "Strikes", count: count);
        JsonElement[] flinches = dead ? new JsonElement[count] : Sparse(row: row, name: "Flinches", count: count);
        JsonElement[] windUps = Sparse(row: row, name: "WindUps", count: count);
        JsonElement[] hits = Sparse(row: row, name: "Hits", count: count);
        JsonElement[] falls = Sparse(row: row, name: "Falls", count: count);
        ImmutableArray<HostileEntry>.Builder entries = ImmutableArray.CreateBuilder<HostileEntry>(
                initialCapacity: count);
        for (int at = 0; at < count; at++)
        {
            int value = bits[index: at].GetInt32();
            JsonElement strike = strikes[at];
            bool striking = strike.ValueKind == JsonValueKind.Array;
            entries.Add(item: new HostileEntry
            {
                Id = Text(value: ids[index: at]),
                Corpse = dead ? Text(value: targets[index: at]) : null,
                Archetype = Archetypes[index: (value >> 3) & 7],
                At = (places[index: at].GetInt64() * Step, Height(row: heights[at], ground: ground)),
                Facing = (value & 1) == 0 ? -1 : 1,
                Movement = _movements[(value >> 1) & 3],
                ArrowReady = (value & 64) != 0,
                LeftShieldUp = (value & 128) != 0,
                RightShieldUp = (value & 256) != 0,
                Layers = Layers(look: Text(value: looks[index: at])),
                Strike = striking ? (strike[index: 1].GetDouble(), strike[index: 2].GetDouble()) : null,
                Aim = striking && strike[index: 3].ValueKind == JsonValueKind.Number
                        ? (strike[index: 3].GetDouble(), strike[index: 4].GetDouble()) : null,
                Blow = striking ? strike[index: 5].GetInt32() : 0,
                FlinchAt = flinches[at].ValueKind == JsonValueKind.Array ? flinches[at][index: 1].GetDouble() : null,
                WindUp = HostileFights.WindUp(row: windUps[at]),
                Hit = HostileFights.Hit(row: hits[at]),
                Fall = HostileFights.Fall(row: falls[at]),
                Hurt = (value & 512) != 0,
                DiedAt = dead ? died[index: at].GetDouble() : null,
            });
        }

        return entries.MoveToImmutable();
    }

    /// <summary>Counts the zombies in all chunks of a list of the public world.</summary>
    internal static int Count(JsonElement world, string collection)
    {
        return world.GetProperty(propertyName: collection).EnumerateArray().Sum(selector: row =>
                row.GetProperty(propertyName: "Ids").GetArrayLength());
    }

    /// <summary>Finds the place of a zombie corpse by its ID, or null when no chunk has it.</summary>
    internal static (double x, double y)? Place(JsonElement world, string corpse)
    {
        foreach (JsonElement row in world.GetProperty(propertyName: "Bodies").EnumerateArray())
        {
            JsonElement targets = row.GetProperty(propertyName: "Targets");
            int count = targets.GetArrayLength();
            for (int at = 0; at < count; at++)
            {
                if (targets[index: at].ValueEquals(text: corpse))
                {
                    return (row.GetProperty(propertyName: "X")[index: at].GetInt64() * Step,
                            Height(row: Sparse(row: row, name: "Heights", count: count)[at],
                                    ground: world.GetProperty(propertyName: "Ground").GetDouble()));
                }
            }
        }

        return null;
    }

    /// <summary>Is true for a number within the limits.</summary>
    internal static bool Number(JsonElement value, double minimum, double maximum = double.MaxValue)
    {
        return value.ValueKind == JsonValueKind.Number && value.TryGetDouble(value: out double number)
                && number >= minimum && number <= maximum;
    }

    /// <summary>Is true for a whole number within the limits.</summary>
    internal static bool Whole(JsonElement value, long minimum, long maximum)
    {
        return value.ValueKind == JsonValueKind.Number && value.TryGetInt64(value: out long number)
                && number >= minimum && number <= maximum;
    }

    private const double Step = 10;
    private const long MaximumPlace = 1_000_000;
    private const double MaximumAim = 1_000_000_000;

    private static readonly string[] _living =
    [
        "Id", "Ids", "X", "Bits", "Looks", "Strikes", "Flinches", "Heights", "Hits", "Falls", "WindUps",
    ];

    private static readonly string[] _dead = ["Id", "Ids", "Targets", "X", "Bits", "Looks", "Heights", "Died"];
    private static readonly string[] _movements = ["idle", "walk", "faster", "jump"];
    private static readonly string[] _slots =
    [
        "headwear", "face", "torso", "legs", "armor", "gloves", "boots", "backpack", "belt", "cloak", "left",
        "right",
    ];

    /// <summary>The place in the order of the slots and both layers of each letter, whole and broken.</summary>
    private static readonly (int order, EquipmentProjectionLayer whole, EquipmentProjectionLayer broken)[] _layers =
            Array.ConvertAll(array: [.. Letters], converter: pair => (Array.IndexOf(array: _slots, value: pair.slot),
                    new EquipmentProjectionLayer(slot: pair.slot, item: pair.item, broken: false),
                    new EquipmentProjectionLayer(slot: pair.slot, item: pair.item, broken: true)));

    private static void Require(bool valid, string collection)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: collection is "Bodies" ? "WIRE_BODIES" : "WIRE_HOSTILES");
        }
    }

    /// <summary>
    /// Gets the members in the order of their names. Each name must be there exactly once. Only a list of a fight can
    /// be missing; its place is undefined then.
    /// </summary>
    private static JsonElement[] Columns(string collection, string[] names, JsonElement row)
    {
        var columns = new JsonElement[names.Length];
        Require(valid: row.ValueKind == JsonValueKind.Object, collection: collection);
        foreach (JsonProperty property in row.EnumerateObject())
        {
            int index = Array.IndexOf(array: names, value: property.Name);
            Require(valid: index >= 0 && columns[index].ValueKind == JsonValueKind.Undefined, collection: collection);
            columns[index] = property.Value;
        }

        Require(valid: !names.Where(predicate: (name, index) => columns[index].ValueKind == JsonValueKind.Undefined
                && !HostileFights.IsColumn(name: name)).Any(), collection: collection);
        return columns;
    }

    /// <summary>
    /// Checks that a raised shield has its hand: the hand of each flag in the checked bits holds a thing that is not
    /// broken in the checked look.
    /// </summary>
    private static bool Guards(JsonElement bits, JsonElement looks)
    {
        for (int at = 0; at < bits.GetArrayLength(); at++)
        {
            int value = bits[index: at].GetInt32();
            if ((value & 384) != 0)
            {
                ImmutableArray<EquipmentProjectionLayer> worn = Layers(look: Text(value: looks[index: at]));
                if (((value & 128) != 0 && !worn.Any(predicate: layer => layer is { Slot: "left", Broken: false }))
                        || ((value & 256) != 0
                                && !worn.Any(predicate: layer => layer is { Slot: "right", Broken: false })))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool Column(string name, JsonElement column, int count, int bits)
    {
        if (name is "Strikes" or "Flinches" or "Heights" || HostileFights.IsColumn(name: name))
        {
            return (column.GetArrayLength() > 0 || !HostileFights.IsColumn(name: name))
                    && column.GetArrayLength() <= count && Rare(name: name, column: column, count: count);
        }

        if (column.GetArrayLength() != count)
        {
            return false;
        }

        var identities = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement value in column.EnumerateArray())
        {
            if (!(name switch
            {
                "X" => Whole(value: value, minimum: -MaximumPlace, maximum: MaximumPlace),
                "Bits" => Whole(value: value, minimum: 0, maximum: bits) && ((value.GetInt32() >> 3) & 7) < 7,
                "Looks" => Look(value: value),
                "Died" => Number(value: value, minimum: 0),
                _ => Identity(value: value) && identities.Add(item: Text(value: value)),
            }))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks a list of short rows: the index of a zombie, strictly rising, and then its values.</summary>
    private static bool Rare(string name, JsonElement column, int count)
    {
        int next = 0;
        int width = HostileFights.IsColumn(name: name) ? HostileFights.Width(name: name) : name is "Strikes" ? 6 : 2;
        foreach (JsonElement row in column.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Array || row.GetArrayLength() != width
                    || !Whole(value: row[index: 0], minimum: next, maximum: count - 1)
                    || !(name switch
                    {
                        "Strikes" => Strike(row: row),
                        "Flinches" => Number(value: row[index: 1], minimum: 0),
                        "Hits" or "Falls" or "WindUps" => HostileFights.Valid(name: name, row: row),
                        _ => Whole(value: row[index: 1], minimum: -MaximumPlace, maximum: MaximumPlace),
                    }))
            {
                return false;
            }

            next = row[index: 0].GetInt32() + 1;
        }

        return true;
    }

    private static bool Strike(JsonElement row)
    {
        return Number(value: row[index: 1], minimum: 0)
                && Number(value: row[index: 2], minimum: row[index: 1].GetDouble())
                && Whole(value: row[index: 5], minimum: int.MinValue, maximum: int.MaxValue)
                && (row[index: 3].ValueKind == JsonValueKind.Null && row[index: 4].ValueKind == JsonValueKind.Null
                        || Number(value: row[index: 3], minimum: -MaximumAim, maximum: MaximumAim)
                                && Number(value: row[index: 4], minimum: -MaximumAim, maximum: MaximumAim));
    }

    private static bool Identity(JsonElement value)
    {
        return value.ValueKind == JsonValueKind.String && Text(value: value).Length is >= 1 and <= 128;
    }

    /// <summary>Checks a look: known letters, one item for each slot, and a broken mark only after a letter.</summary>
    private static bool Look(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String || Text(value: value) is not { Length: <= 22 } look)
        {
            return false;
        }

        int taken = 0;
        for (int at = 0; at < look.Length; at++)
        {
            bool mark = look[index: at] == '!';
            int letter = mark ? 0 : Letter(letter: look[index: at]);
            int slot = mark || letter < 0 ? 0 : 1 << _layers[letter].order;
            if (letter < 0 || (taken & slot) != 0 || mark && (at == 0 || look[index: at - 1] == '!'))
            {
                return false;
            }

            taken |= slot;
        }

        return true;
    }

    private static string Text(JsonElement value)
    {
        return value.GetString() ?? throw new InvalidDataException(message: "WIRE_STRING");
    }

    private static double Height(JsonElement row, double ground)
    {
        return row.ValueKind == JsonValueKind.Array ? row[index: 1].GetInt64() * Step : ground;
    }

    /// <summary>Gets the short rows of a column by the index of their zombie; none for a missing column.</summary>
    private static JsonElement[] Sparse(JsonElement row, string name, int count)
    {
        var found = new JsonElement[count];
        if (!row.TryGetProperty(propertyName: name, value: out JsonElement column))
        {
            return found;
        }

        foreach (JsonElement entry in column.EnumerateArray())
        {
            found[entry[index: 0].GetInt32()] = entry;
        }

        return found;
    }

    private static int Letter(char letter)
    {
        int at = letter is >= 'A' and <= 'Z' ? letter - 'A' : letter is >= 'a' and <= 'z' ? 26 + letter - 'a' : -1;
        return at < _layers.Length ? at : -1;
    }

    private static ImmutableArray<EquipmentProjectionLayer> Layers(string look)
    {
        var worn = new EquipmentProjectionLayer?[_slots.Length];
        for (int at = 0; at < look.Length; at++)
        {
            (int order, EquipmentProjectionLayer whole, EquipmentProjectionLayer broken) =
                    _layers[Letter(letter: look[index: at])];
            bool marked = at + 1 < look.Length && look[index: at + 1] == '!';
            worn[order] = marked ? broken : whole;
            at += marked ? 1 : 0;
        }

        ImmutableArray<EquipmentProjectionLayer>.Builder layers =
                ImmutableArray.CreateBuilder<EquipmentProjectionLayer>(initialCapacity: worn.Length);
        foreach (EquipmentProjectionLayer? layer in worn)
        {
            if (layer is not null)
            {
                layers.Add(item: layer);
            }
        }

        return layers.ToImmutable();
    }
}
