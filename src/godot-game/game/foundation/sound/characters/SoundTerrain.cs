using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// What the public world says about the places of sounds: the ground under a foot, the structures that stand, the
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
            ImmutableArray<SoundWall> walls, (double left, double right)? camp, bool night)
    {
        _patches = patches;
        Walls = walls;
        Camp = camp;
        Night = night;
    }

    /// <summary>Gets an open field by day, for a world without a camp.</summary>
    internal static SoundTerrain Soil { get; } = new(patches: [], walls: [], camp: null, night: false);

    /// <summary>Gets the camp's borders in subunits.</summary>
    internal (double left, double right)? Camp { get; }

    internal bool Night { get; }

    /// <summary>Gets the walls, towers and the main building that stand.</summary>
    internal ImmutableArray<SoundWall> Walls { get; }

    internal static SoundTerrain Read(JsonElement world)
    {
        ImmutableArray<(double From, double To, string Surface)>.Builder patches =
                ImmutableArray.CreateBuilder<(double From, double To, string Surface)>();
        ImmutableArray<SoundWall>.Builder walls = ImmutableArray.CreateBuilder<SoundWall>();
        foreach (JsonElement site in Rows(world: world, name: "Sites"))
        {
            if (Site(row: site) is ({ } wall, double step))
            {
                walls.Add(item: wall);
                patches.Add(item: (wall.X - step, wall.X + step, wall.Surface));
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
        return new SoundTerrain(patches: patches.ToImmutable(), walls: walls.ToImmutable(),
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
        return Walls.FirstOrDefault(predicate: wall => StringComparer.Ordinal.Equals(x: wall.Id, y: id))?.Surface
                ?? Wood;
    }

    private const double PortalReach = 3_000;
    private const double MainReach = 4_000;
    private const double DefenseReach = 900;

    /// <summary>Half of the collision box of a wall and of a tower (<c>content/config/map-sites.json</c>).</summary>
    private const double WallHalfWidth = 2_000;
    private const double TowerHalfWidth = 1_000;
    private const int MetalTier = 3;

    private readonly ImmutableArray<(double From, double To, string Surface)> _patches;

    /// <summary>Gets a structure that stands, and how far from its middle a foot steps on it.</summary>
    private static (SoundWall Wall, double Step)? Site(JsonElement row)
    {
        string kind = row.GetProperty(propertyName: "Kind").GetString() ?? "";
        int tier = row.GetProperty(propertyName: "Tier").GetInt32();
        bool main = kind is "Main";
        if (row.GetProperty(propertyName: "State").GetString() is not "Completed" || tier < (main ? 2 : 1)
                || !(main || kind is "Wall" or "Tower"))
        {
            return null;
        }

        return (new SoundWall
        {
            Id = row.GetProperty(propertyName: "Id").GetString() ?? "",
            X = row.GetProperty(propertyName: "X").GetDouble(),
            HalfWidth = main ? MainReach : kind is "Wall" ? WallHalfWidth : TowerHalfWidth,
            Surface = tier >= MetalTier && !main ? Metal : Wood,
            Health = row.TryGetProperty(propertyName: "Health", value: out JsonElement health)
                    && health.ValueKind is JsonValueKind.Number ? health.GetDouble() : 0,
        }, main ? MainReach : DefenseReach);
    }

    private static IEnumerable<JsonElement> Rows(JsonElement world, string name)
    {
        return world.TryGetProperty(propertyName: name, value: out JsonElement rows)
                && rows.ValueKind is JsonValueKind.Array ? rows.EnumerateArray() : Enumerable.Empty<JsonElement>();
    }
}
