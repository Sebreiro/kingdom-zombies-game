using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// What the public world says about the places of sounds: the ground under a foot, what a structure is made of, the
/// camp's borders and the time of day. The map is one stretch of soil, so only the structures change a step: boards
/// at a wooden wall, tower or shelter, plates at a metal one, and the stones a portal stands on.
/// </summary>
internal sealed class SoundTerrain
{
    internal const string Ground = "ground";
    internal const string Wood = "wood";
    internal const string Stone = "stone";
    internal const string Metal = "metal";

    internal SoundTerrain(ImmutableArray<(double From, double To, string Surface)> patches,
            IReadOnlyDictionary<string, string> structures, (double left, double right)? camp, bool night)
    {
        _patches = patches;
        _structures = structures;
        Camp = camp;
        Night = night;
    }

    /// <summary>Gets an open field by day, for a world without a camp.</summary>
    internal static SoundTerrain Soil { get; } = new(patches: [],
            structures: new Dictionary<string, string>(comparer: StringComparer.Ordinal), camp: null, night: false);

    /// <summary>Gets the camp's borders in subunits.</summary>
    internal (double left, double right)? Camp { get; }

    internal bool Night { get; }

    internal static SoundTerrain Read(JsonElement world)
    {
        ImmutableArray<(double From, double To, string Surface)>.Builder patches =
                ImmutableArray.CreateBuilder<(double From, double To, string Surface)>();
        var structures = new Dictionary<string, string>(comparer: StringComparer.Ordinal);
        foreach (JsonElement site in Rows(world: world, name: "Sites"))
        {
            if (Site(row: site) is { } found)
            {
                structures[found.Id] = found.Surface;
                patches.Add(item: (found.X - found.Reach, found.X + found.Reach, found.Surface));
            }
        }

        foreach (JsonElement portal in Rows(world: world, name: "Portals"))
        {
            double x = portal.GetProperty(propertyName: "X").GetDouble();
            patches.Add(item: (x - PortalReach, x + PortalReach, Stone));
        }

        bool camp = world.TryGetProperty(propertyName: "CampLeft", value: out JsonElement left)
                & world.TryGetProperty(propertyName: "CampRight", value: out JsonElement right);
        bool night = world.TryGetProperty(propertyName: "Clock", value: out JsonElement clock)
                && clock.GetProperty(propertyName: nameof(Night)).GetBoolean();
        return new SoundTerrain(patches: patches.ToImmutable(), structures: structures,
                camp: camp ? (left.GetDouble(), right.GetDouble()) : null, night: night);
    }

    /// <summary>Gets the surface under a foot at a place on the map.</summary>
    internal string Under(double x)
    {
        foreach ((double from, double to, string surface) in _patches)
        {
            if (x >= from && x <= to)
            {
                return surface;
            }
        }

        return Ground;
    }

    /// <summary>Gets what the structure of an ID is made of; an unknown one is wood.</summary>
    internal string Structure(string id)
    {
        return _structures.GetValueOrDefault(key: id, defaultValue: Wood);
    }

    private const double PortalReach = 3_000;
    private const double MainReach = 4_000;
    private const double DefenseReach = 900;
    private const int MetalTier = 3;

    private readonly ImmutableArray<(double From, double To, string Surface)> _patches;
    private readonly IReadOnlyDictionary<string, string> _structures;

    private static (string Id, double X, double Reach, string Surface)? Site(JsonElement row)
    {
        string kind = row.GetProperty(propertyName: "Kind").GetString() ?? "";
        int tier = row.GetProperty(propertyName: "Tier").GetInt32();
        bool main = kind is "Main";
        if (row.GetProperty(propertyName: "State").GetString() is not "Completed" || tier < (main ? 2 : 1)
                || !(main || kind is "Wall" or "Tower"))
        {
            return null;
        }

        return (row.GetProperty(propertyName: "Id").GetString() ?? "", row.GetProperty(propertyName: "X").GetDouble(),
                main ? MainReach : DefenseReach, tier >= MetalTier && !main ? Metal : Wood);
    }

    private static IEnumerable<JsonElement> Rows(JsonElement world, string name)
    {
        return world.TryGetProperty(propertyName: name, value: out JsonElement rows)
                && rows.ValueKind is JsonValueKind.Array ? rows.EnumerateArray() : Enumerable.Empty<JsonElement>();
    }
}
