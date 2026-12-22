using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// Knows the format of a chunk of zombies in the public world: it checks an arriving chunk and reads its entries. A
/// chunk holds one list for each value, and short rows that start with the index of a zombie for the rare values.
/// Places are in steps of 10 subunits.
/// </summary>
internal static class HostileRows
{
    internal const int MaximumEntries = 128;

    /// <summary>The archetypes in the order of their codes in <c>Bits</c>.</summary>
    internal static ImmutableArray<string> Archetypes { get; } =
            ["shambler", "runner", "brute", "armored", "spitter", "archer", "bloater"];

    /// <summary>The pairs of drawn slot and item in the order of their letters, A to Z and then a to e.</summary>
    internal static ImmutableArray<(string slot, string item)> Letters { get; } =
    [
        ("headwear", "IT-14"), ("headwear", "IT-18"), ("face", "IT-15"), ("torso", "IT-11"), ("torso", "IT-13"),
        ("legs", "IT-12"), ("armor", "IT-19"), ("armor", "IT-20"), ("gloves", "IT-16"), ("boots", "IT-17"),
        ("backpack", "IT-23"), ("backpack", "IT-24"), ("belt", "IT-21"),
        ("left", "IT-02"), ("left", "IT-03"), ("left", "IT-04"), ("left", "IT-05"), ("left", "IT-06"),
        ("left", "IT-07"), ("left", "IT-08"), ("left", "IT-09"), ("left", "IT-10"),
        ("right", "IT-02"), ("right", "IT-03"), ("right", "IT-04"), ("right", "IT-05"), ("right", "IT-06"),
        ("right", "IT-07"), ("right", "IT-08"), ("right", "IT-09"), ("right", "IT-10"),
    ];

    internal static bool IsCollection(string name)
    {
        return name is "Hostiles" or "Bodies";
    }

    /// <summary>Checks one arriving chunk or throws WIRE_HOSTILES or WIRE_BODIES.</summary>
    internal static void Validate(string collection, JsonElement row)
    {
        JsonElement[] columns = Columns(collection: collection, row: row);
        string[] names = Names(collection: collection);
        int count = columns[1].ValueKind == JsonValueKind.Array ? columns[1].GetArrayLength() : 0;
        Require(valid: count is >= 1 and <= MaximumEntries, collection: collection);
        for (int index = 1; index < columns.Length; index++)
        {
            Require(valid: columns[index].ValueKind == JsonValueKind.Array, collection: collection);
            int length = columns[index].GetArrayLength();
            Require(valid: IsSparse(name: names[index]) ? length <= count : length == count, collection: collection);
        }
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
                Layers = Layers(look: Text(value: looks[index: at])),
                Strike = striking ? (strike[index: 1].GetDouble(), strike[index: 2].GetDouble()) : null,
                Aim = striking && strike[index: 3].ValueKind == JsonValueKind.Number
                        ? (strike[index: 3].GetDouble(), strike[index: 4].GetDouble()) : null,
                FlinchAt = flinches[at].ValueKind == JsonValueKind.Array ? flinches[at][index: 1].GetDouble() : null,
                DiedAt = dead ? died[index: at].GetDouble() : null,
            });
        }

        return entries.MoveToImmutable();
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

    private const double Step = 10;

    private static readonly string[] _living =
            ["Id", "Ids", "X", "Bits", "Looks", "Strikes", "Flinches", "Heights"];

    private static readonly string[] _dead = ["Id", "Ids", "Targets", "X", "Bits", "Looks", "Heights", "Died"];
    private static readonly string[] _movements = ["idle", "walk", "faster", "jump"];
    private static readonly string[] _slots = [.. Letters.Select(selector: pair => pair.slot)
            .Distinct(comparer: StringComparer.Ordinal)];

    /// <summary>The place in the order of the slots and both layers of each letter, whole and broken.</summary>
    private static readonly (int order, EquipmentProjectionLayer whole, EquipmentProjectionLayer broken)[] _layers =
    [
        .. Letters.Select(selector: pair => (Array.IndexOf(array: _slots, value: pair.slot),
                new EquipmentProjectionLayer(slot: pair.slot, item: pair.item, broken: false),
                new EquipmentProjectionLayer(slot: pair.slot, item: pair.item, broken: true))),
    ];

    private static string[] Names(string collection)
    {
        return collection is "Bodies" ? _dead : _living;
    }

    private static bool IsSparse(string name)
    {
        return name is "Strikes" or "Flinches" or "Heights";
    }

    private static void Require(bool valid, string collection)
    {
        if (!valid)
        {
            throw new InvalidDataException(message: collection is "Bodies" ? "WIRE_BODIES" : "WIRE_HOSTILES");
        }
    }

    /// <summary>Gets the members in the order of their names. Each name must be there exactly once.</summary>
    private static JsonElement[] Columns(string collection, JsonElement row)
    {
        string[] names = Names(collection: collection);
        var columns = new JsonElement[names.Length];
        Require(valid: row.ValueKind == JsonValueKind.Object, collection: collection);
        int found = 0;
        foreach (JsonProperty property in row.EnumerateObject())
        {
            int index = Array.IndexOf(array: names, value: property.Name);
            Require(valid: index >= 0 && columns[index].ValueKind == JsonValueKind.Undefined, collection: collection);
            columns[index] = property.Value;
            found++;
        }

        Require(valid: found == names.Length, collection: collection);
        return columns;
    }

    private static string Text(JsonElement value)
    {
        return value.GetString() ?? throw new InvalidDataException(message: "WIRE_STRING");
    }

    private static double Height(JsonElement row, double ground)
    {
        return row.ValueKind == JsonValueKind.Array ? row[index: 1].GetInt64() * Step : ground;
    }

    /// <summary>Gets the short rows of a column by the index of their zombie.</summary>
    private static JsonElement[] Sparse(JsonElement row, string name, int count)
    {
        var found = new JsonElement[count];
        foreach (JsonElement entry in row.GetProperty(propertyName: name).EnumerateArray())
        {
            found[entry[index: 0].GetInt32()] = entry;
        }

        return found;
    }

    private static int Letter(char letter)
    {
        return letter is >= 'A' and <= 'Z' ? letter - 'A' : letter is >= 'a' and <= 'e' ? 26 + letter - 'a' : -1;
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

        return [.. worn.OfType<EquipmentProjectionLayer>()];
    }
}
