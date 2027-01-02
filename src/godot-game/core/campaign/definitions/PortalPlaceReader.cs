using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core.Camp;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Campaign.Waves;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Campaign.Definitions.CampaignFields;
using static KingdomZombies.Core.Campaign.Definitions.CampaignRules;

namespace KingdomZombies.Core.Campaign.Definitions;

/// <summary>
/// Reads what the campaign adds to the DT-09 camp map: from how far people discover it, where the zombies of a portal
/// appear and where a portal can be hit.
/// </summary>
internal static class PortalPlaceReader
{
    /// <summary>Reads the distance in subunits at which people discover the map.</summary>
    internal static long ReadReveal(JsonElement root)
    {
        return Section(parent: root, field: "reveal", read: reveal => Whole(parent: reveal, field: "radiusUnits",
                minimum: 1, maximum: 1000)) * RunWorld.SubunitsPerUnit;
    }

    /// <summary>
    /// Refuses a portal ID that is too long for a save, and names with dots that give two retaliation waves one ID. The
    /// second one would never come. Names such as "a" and "a.a.a" are refused too, although each of their two waves
    /// needs the portal that the other one lost. The ID of such a wave names two portals, and each of its zombies keeps
    /// it.
    /// Every other rule for the IDs of the map stands in <see cref="MapIdReader"/>.
    /// </summary>
    internal static void CheckNames(ImmutableArray<JsonElement> portals)
    {
        ImmutableArray<string> ids = [.. portals.Select(selector: Text).OfType<string>()];
        foreach ((int index, string id) in ids.Index())
        {
            if (!ids.All(predicate: other => RunCamp.ValidId(id: PortalRetaliation.IdOf(destroyed: id,
                    source: other)) && RunCamp.ValidId(id: PortalRetaliation.IdOf(destroyed: other, source: id))))
            {
                throw Refuse(field: Prefix(index: index) + ".id", value: id, reason: "is too long: the ID of a wave "
                        + "names two portals, and a saved run holds IDs of at most 128 characters",
                        place: portals[index], cause: FaultCause.Unnamed);
            }
        }

        var waves = new Dictionary<string, (string destroyed, string source)>(comparer: StringComparer.Ordinal);
        foreach ((int index, string destroyed) in ids.Index())
        {
            foreach ((int other, string source) in ids.Index().Where(predicate: row => !StringComparer.Ordinal.Equals(
                    x: row.Item, y: destroyed)))
            {
                string wave = PortalRetaliation.IdOf(destroyed: destroyed, source: source);
                if (!waves.TryAdd(key: wave, value: (destroyed, source)))
                {
                    throw Refuse(field: Prefix(index: index) + ".id", value: destroyed, reason: "makes the wave ID "
                            + wave + " with the portal " + source + ", and the portals " + waves[wave].destroyed
                            + " and " + waves[wave].source + " make the same one", place: portals[index],
                            cause: FaultCause.Relation(other: portals[other]));
                }
            }
        }
    }

    /// <summary>
    /// Refuses a portal that stops people with another box than the first one. A run has one shape for all of them and
    /// does not start with a second one.
    /// </summary>
    internal static void CheckBlockers(ImmutableArray<JsonElement> rows, ImmutableArray<SubunitRect> blockers)
    {
        foreach ((int index, SubunitRect box) in blockers.Index())
        {
            _ = Within(prefix: Prefix(index: index) + ".blocker", read: () => box == blockers[0] ? box : throw Refuse(
                    parent: rows[index].GetProperty(propertyName: "blocker"), field: "rect",
                    reason: "must equal portals.0.blocker.rect, because all portals stop people alike",
                    cause: FaultCause.Relation(other: rows[0].GetProperty(propertyName: "blocker").GetProperty(
                            propertyName: "rect"))));
        }
    }

    /// <summary>Reads the spawn place and the box that shots and strikes hit, for a portal at x.</summary>
    internal static (long spawnX, SubunitRect hitBox) ReadPlace(JsonElement row, int index, long x, long edge,
            SubunitRect blocker, long reveal)
    {
        return Within(prefix: Prefix(index: index), read: () =>
        {
            Same(parent: row, field: "revealRadius", other: reveal / RunWorld.SubunitsPerUnit,
                    authority: "reveal.radiusUnits");
            return (ReadSpawn(row: row, x: x, edge: edge), ReadHitBox(row: row, blocker: blocker));
        });
    }

    private const int MostUnits = 10000;

    private static string Prefix(int index)
    {
        return "portals." + index.ToString(provider: CultureInfo.InvariantCulture);
    }

    /// <summary>Zombies appear on the ground, on the outer side of their portal and inside the map.</summary>
    private static long ReadSpawn(JsonElement row, long x, long edge)
    {
        ImmutableArray<int> offset = Numbers(row: row, field: "spawnOffset", count: 2);
        long outward = offset[0] * RunWorld.SubunitsPerUnit;
        bool ground = offset[1] == 0;
        return ground && Math.Sign(value: outward) == Math.Sign(value: edge)
                && Math.Abs(value: x + outward) < Math.Abs(value: edge) ? x + outward
                : throw Refuse(parent: row, field: "spawnOffset", reason: "must be a place on the ground, outside "
                        + "the portal and inside the map", place: row.GetProperty(propertyName: "spawnOffset")
                                [ground ? 0 : 1], cause: ground ? FaultCause.Relation(other: "edges")
                                        : FaultCause.Fixed(expected: "0"));
    }

    /// <summary>
    /// The box stands on the ground and is at least as wide as what stops people, because they strike it from there.
    /// </summary>
    private static SubunitRect ReadHitBox(JsonElement row, SubunitRect blocker)
    {
        ImmutableArray<int> sides = Numbers(row: row, field: "projectileRect", count: 4);
        var box = new SubunitRect(x: sides[0] * RunWorld.SubunitsPerUnit, y: sides[1] * RunWorld.SubunitsPerUnit,
                width: sides[2] * RunWorld.SubunitsPerUnit, height: sides[3] * RunWorld.SubunitsPerUnit);
        JsonElement rect = row.GetProperty(propertyName: "projectileRect");
        var wide = FaultCause.Relation(other: row.GetProperty(propertyName: "blocker").GetProperty(
                propertyName: "rect"));
        (int side, FaultCause? cause) = box.Height <= 0 ? (3, FaultCause.Whole(minimum: 1, maximum: MostUnits))
                : box.Y + box.Height != 0 ? (1, FaultCause.Relation(other: rect[3]))
                        : box.X > blocker.X ? (0, wide)
                                : box.X + box.Width < blocker.X + blocker.Width ? (2, wide) : (0, null);
        return cause is null ? box : throw Refuse(parent: row, field: "projectileRect",
                reason: "must stand on the ground and be as wide as the blocker", place: rect[side], cause: cause);
    }

    private static ImmutableArray<int> Numbers(JsonElement row, string field, int count)
    {
        string reason = FormattableString.Invariant(formattable: $"must be {count} whole numbers of units");
        var limits = FaultCause.Whole(minimum: -MostUnits, maximum: MostUnits);
        ImmutableArray<int> numbers = [.. Rows(parent: row, field: field).Select(selector: value =>
                value.ValueKind is JsonValueKind.Number && value.TryGetInt32(value: out int number)
                        && number is >= -MostUnits and <= MostUnits ? number : throw Refuse(parent: row, field: field,
                                reason: reason, place: value, cause: value.ValueKind is JsonValueKind.Number
                                        ? limits : FaultCause.Number))];
        return numbers.Length == count ? numbers : throw Refuse(parent: row, field: field, reason: reason,
                cause: FaultCause.Entries);
    }
}
