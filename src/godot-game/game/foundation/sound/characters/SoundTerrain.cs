using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Ground;

namespace KingdomZombies.Foundation.Sound.Characters;

/// <summary>
/// What the public world says about the places of sounds: the ground under a foot, the structures that stand, the
/// camp's borders and the time of day. A structure comes first: boards at a wooden wall, tower or shelter, plates at
/// a metal one, and the stones a known portal stands on. Everywhere else the step is that of the kind of ground the
/// map has there (<see cref="GroundMap"/>): trodden earth, grass, leaves, gravel, mud, ash or stone.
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

    /// <summary>Gets the kinds of ground of the map, or null for plain soil everywhere.</summary>
    internal GroundMap? Map { get; init; }

    /// <summary>Gets the middle of the map in the subunits of the world, from which the ground counts.</summary>
    internal double Origin { get; init; }

    /// <summary>
    /// Gets the walls, towers and the main building that stand, with the unfinished frames, and the known portals.
    /// </summary>
    internal ImmutableArray<SoundWall> Walls { get; }

    /// <summary>
    /// Reads the public world. With <paramref name="ground"/> a step outside every structure takes the surface of
    /// the map there; without it every such step is on plain soil.
    /// </summary>
    internal static SoundTerrain Read(JsonElement world, GroundMap? ground = null)
    {
        ImmutableArray<(double From, double To, string Surface)>.Builder patches =
                ImmutableArray.CreateBuilder<(double From, double To, string Surface)>();
        ImmutableArray<SoundWall>.Builder walls = ImmutableArray.CreateBuilder<SoundWall>();
        foreach (JsonElement site in Rows(world: world, name: "Sites"))
        {
            if (Site(row: site) is not { } standing)
            {
                continue;
            }

            walls.Add(item: standing.Wall);
            if (standing.Step is { } step)
            {
                patches.Add(item: (standing.Wall.X - step, standing.Wall.X + step, standing.Wall.Surface));
            }
        }

        foreach (JsonElement portal in Rows(world: world, name: "Portals"))
        {
            double x = portal.GetProperty(propertyName: "X").GetDouble();
            patches.Add(item: (x - PortalReach, x + PortalReach, Stone));
            if (Standing(row: portal, x: x) is { } wall)
            {
                walls.Add(item: wall);
            }
        }

        bool camp = world.TryGetProperty(propertyName: "CampLeft", value: out JsonElement left)
                & world.TryGetProperty(propertyName: "CampRight", value: out JsonElement right);
        bool night = world.TryGetProperty(propertyName: "Clock", value: out JsonElement clock)
                && clock.GetProperty(propertyName: nameof(Night)).GetBoolean();
        double origin = world.TryGetProperty(propertyName: "OriginX", value: out JsonElement middle)
                && middle.ValueKind is JsonValueKind.Number ? middle.GetDouble() : 0;
        return new SoundTerrain(patches: patches.ToImmutable(), walls: walls.ToImmutable(),
                camp: camp ? (left.GetDouble(), right.GetDouble()) : null, night: night)
        {
            Map = ground,
            Origin = origin,
        };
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

        return Map?.StepAt(x: x - Origin) ?? Ground;
    }

    /// <summary>Gets what the structure of an ID is made of; an unknown one is wood.</summary>
    internal string Structure(string id)
    {
        return Walls.FirstOrDefault(predicate: wall => !wall.Portal && StringComparer.Ordinal.Equals(x: wall.Id,
                y: id))?.Surface ?? Wood;
    }

    private const double PortalReach = 3_000;
    private const double MainReach = 4_000;
    private const double DefenseReach = 900;

    /// <summary>Half of the collision box of a wall and of a tower (<c>content/config/map-sites.json</c>).</summary>
    private const double WallHalfWidth = 2_000;
    private const double TowerHalfWidth = 1_000;
    private const double PortalHalfWidth = 1_000;
    private const int MetalTier = 3;

    /// <summary>The first tier of the main building that has a floor.</summary>
    private const int FloorTier = 2;

    private readonly ImmutableArray<(double From, double To, string Surface)> _patches;

    /// <summary>
    /// Gets a structure that stands, and how far from its middle a foot steps on it. An unfinished frame and the
    /// campfire with boxes of the first main building are wood to a blow and have no floor.
    /// </summary>
    private static (SoundWall Wall, double? Step)? Site(JsonElement row)
    {
        string kind = row.GetProperty(propertyName: "Kind").GetString() ?? "";
        int tier = row.GetProperty(propertyName: "Tier").GetInt32();
        bool main = kind is "Main";
        string? state = row.GetProperty(propertyName: "State").GetString();
        bool frame = state is "Frame";
        if (!(frame || state is "Completed") || !(main || kind is "Wall" or "Tower"))
        {
            return null;
        }

        return (new SoundWall
        {
            Id = row.GetProperty(propertyName: "Id").GetString() ?? "",
            X = row.GetProperty(propertyName: "X").GetDouble(),
            HalfWidth = main ? MainReach : kind is "Wall" ? WallHalfWidth : TowerHalfWidth,
            Surface = tier >= MetalTier && !main && !frame ? Metal : Wood,
            Health = row.TryGetProperty(propertyName: "Health", value: out JsonElement health)
                    && health.ValueKind is JsonValueKind.Number ? health.GetDouble() : 0,
        }, frame || (main && tier < FloorTier) ? null : main ? MainReach : DefenseReach);
    }

    /// <summary>Gets a portal as a blow meets it, or null when it is destroyed.</summary>
    private static SoundWall? Standing(JsonElement row, double x)
    {
        return row.TryGetProperty(propertyName: "DestroyedAt", value: out JsonElement destroyed)
                && destroyed.ValueKind is JsonValueKind.Null ? new SoundWall
                {
                    Id = row.GetProperty(propertyName: "Id").GetString() ?? "",
                    X = x,
                    HalfWidth = PortalHalfWidth,
                    Surface = Metal,
                    Health = row.GetProperty(propertyName: "Health").GetDouble(),
                    Portal = true,
                } : null;
    }

    private static IEnumerable<JsonElement> Rows(JsonElement world, string name)
    {
        return world.TryGetProperty(propertyName: name, value: out JsonElement rows)
                && rows.ValueKind is JsonValueKind.Array ? rows.EnumerateArray() : Enumerable.Empty<JsonElement>();
    }
}
