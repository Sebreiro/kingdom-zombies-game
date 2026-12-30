using System.Collections.Immutable;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// Knows the lists of a fight in a chunk of living zombies. A list is there only when a zombie of the chunk has a value
/// in it. Its short rows start with the index of the zombie: <c>Hits</c> with the time, the look, the push in tenths of
/// a unit and the number of the hit, <c>Falls</c> with the time of the throw, the time when the zombie acts again and
/// the side of the blow, and <c>WindUps</c> with the beginning and the landing time of a blow. The look of a hit holds
/// its kind (0 to 5), a heavy blow (8), the right side (16) and its effect (0, 32 or 64).
/// </summary>
internal static class HostileFights
{
    /// <summary>The kinds of a hit in the order of their numbers in the look.</summary>
    internal static ImmutableArray<string> Kinds { get; } = ["punch", "thrust", "swing", "kick", "arrow", "spit"];

    /// <summary>The effects of a hit in the order of their numbers in the look.</summary>
    internal static ImmutableArray<string> Effects { get; } = ["none", "stagger", "down"];

    internal static bool IsColumn(string name)
    {
        return name is "Hits" or "Falls" or "WindUps";
    }

    /// <summary>Gets how many values a short row of the column has, with the index.</summary>
    internal static int Width(string name)
    {
        return name switch { "Hits" => 5, "Falls" => 4, _ => 3 };
    }

    /// <summary>Checks the values of a short row behind its index. The row has the width of its column.</summary>
    internal static bool Valid(string name, JsonElement row)
    {
        return HostileRows.Number(value: row[index: 1], minimum: 0) && name switch
        {
            "Hits" => HostileRows.Whole(value: row[index: 2], minimum: 0, maximum: 127)
                    && (row[index: 2].GetInt32() & 7) < Kinds.Length && row[index: 2].GetInt32() >> 5 < Effects.Length
                    && HostileRows.Whole(value: row[index: 3], minimum: 0, maximum: int.MaxValue)
                    && HostileRows.Whole(value: row[index: 4], minimum: 1, maximum: int.MaxValue),
            "Falls" => HostileRows.Number(value: row[index: 2], minimum: 0)
                    && row[index: 2].GetDouble() > row[index: 1].GetDouble()
                    && HostileRows.Whole(value: row[index: 3], minimum: -1, maximum: 1)
                    && row[index: 3].GetInt32() != 0,
            _ => HostileRows.Number(value: row[index: 2], minimum: row[index: 1].GetDouble()),
        };
    }

    /// <summary>Reads the short row of a zombie, which is undefined when it has none.</summary>
    internal static EquipmentProjectionHit? Hit(JsonElement row)
    {
        if (row.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        int look = row[index: 2].GetInt32();
        return new EquipmentProjectionHit
        {
            At = row[index: 1].GetDouble(),
            Kind = Kinds[index: look & 7],
            Heavy = (look & 8) != 0,
            Side = (look & 16) != 0 ? 1 : -1,
            Effect = Effects[index: look >> 5],
            Push = row[index: 3].GetInt32(),
            Number = row[index: 4].GetInt32(),
        };
    }

    /// <summary>Reads the short row of a zombie, which is undefined when it has none.</summary>
    internal static EquipmentProjectionFall? Fall(JsonElement row)
    {
        return row.ValueKind != JsonValueKind.Array ? null : new EquipmentProjectionFall
        {
            At = row[index: 1].GetDouble(),
            Until = row[index: 2].GetDouble(),
            Side = row[index: 3].GetInt32(),
        };
    }

    /// <summary>Reads the short row of a zombie, which is undefined when it has none.</summary>
    internal static EquipmentProjectionWindUp? WindUp(JsonElement row)
    {
        return row.ValueKind != JsonValueKind.Array ? null : new EquipmentProjectionWindUp
        {
            At = row[index: 1].GetDouble(),
            LandsAt = row[index: 2].GetDouble(),
        };
    }
}
