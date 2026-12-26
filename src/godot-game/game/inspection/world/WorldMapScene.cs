using System;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.World;

/// <summary>Projects the authored map of a world preview: nodes, collisions, clearing markers and minimap.</summary>
internal sealed class WorldMapScene
{
    internal WorldMapScene(MainThreadGateway gateway, WorldCanvas canvas, JsonElement definition, JsonElement map)
    {
        _gateway = gateway;
        _canvas = canvas;
        _definition = definition;
        _map = map;
    }

    internal void ProjectMap(JsonElement sample, double time, int viewLight)
    {
        _gateway.RequireThread();
        string stock = WorldJson.Text(row: sample, name: "stock"),
                clearing = WorldJson.Text(row: sample, name: "clearing");
        double fraction = WorldJson.Number(row: WorldJson.Find(rows: _map.GetProperty(propertyName: "stockStates"),
                key: "id", value: stock),
                name: "fraction");
        JsonElement state = WorldJson.Find(rows: _map.GetProperty(propertyName: "clearingStates"), key: "id",
                value: clearing);
        JsonElement nodes = _map.GetProperty(propertyName: "native").GetProperty(propertyName: "nodes");
        foreach (JsonElement row in nodes.EnumerateArray())
        {
            string id = WorldJson.Text(row: row, name: "id");
            if (id.Contains(value: ".portal.", comparisonType: StringComparison.Ordinal))
            {
                continue;
            }

            Sprite2D sprite = _canvas.Sprite(key: WorldJson.Text(row: row, name: "part"), world: true, id: id);
            JsonElement p = row.GetProperty(propertyName: "position");
            sprite.Position = new Vector2(x: p[0].GetSingle(), y: p[1].GetSingle());
            sprite.ZIndex = row.GetProperty(propertyName: "z").GetInt32();
            sprite.Modulate = _canvas.ReadColor(row: row.GetProperty(propertyName: "color"));
            if (viewLight < 0 && WorldJson.Same(left: WorldJson.Text(row: sample, name: "lighting"), right: "night"))
            {
                JsonElement tint = _map.GetProperty(propertyName: "lighting")[3].GetProperty(propertyName: "tint");
                sprite.Modulate *= _canvas.ReadColor(row: tint);
            }

            ProjectMapState(sprite: sprite, id: id, sample: sample, state: state, fraction: fraction, time: time);
        }
    }

    internal void ProjectGeometry(string state, string sampleId)
    {
        _gateway.RequireThread();
        AddCollision(id: "ground.geometry", x: 0, y: 24, width: 5120, height: 48, layer: 1);
        AddCollision(id: "left.edge", x: -2564, y: 0, width: 8, height: 1024, layer: 4);
        AddCollision(id: "right.edge", x: 2564, y: 0, width: 8, height: 1024, layer: 4);
        if (!WorldJson.Same(left: state, right: "ruins"))
        {
            foreach (JsonElement portal in _definition.GetProperty(propertyName: "portals").EnumerateArray())
            {
                AddCollision(id: WorldJson.Text(row: portal, name: "id") + ".blocker",
                        x: portal.GetProperty(propertyName: "x").GetSingle() * 8,
                        y: -232, width: 16, height: 560, layer: 2);
            }
        }

        var navigation = new NavigationPolygon
        {
            Vertices = [new Vector2(x: -2560, y: -8), new Vector2(x: 2560, y: -8),
                new Vector2(x: 2560, y: 0), new Vector2(x: -2560, y: 0)],
            AgentRadius = 0,
        };
        navigation.AddPolygon(polygon: [0, 1, 2, 3]);
        _canvas.Resources.Add(item: navigation);
        _canvas.Owners[0].AddChild(
                node: new NavigationRegion2D { Name = "Navigation", NavigationPolygon = navigation });
        ProjectClearingMarkers(sampleId: sampleId);
    }

    internal void ProjectMinimap(JsonElement sample)
    {
        _gateway.RequireThread();
        JsonElement reveal = WorldJson.Find(
                rows: _map.GetProperty(propertyName: "reveal").GetProperty(propertyName: "samples"),
                key: "id", value: WorldJson.Text(row: sample, name: "reveal"));
        foreach (JsonElement portal in _map.GetProperty(propertyName: "portals").EnumerateArray())
        {
            double x = WorldJson.Number(row: portal, name: "x");
            bool known = reveal.GetProperty(propertyName: "explored").EnumerateArray().Any(
                    predicate: range => range[0].GetDouble() <= x && range[1].GetDouble() >= x);
            if (known)
            {
                bool destroyed = reveal.GetProperty(propertyName: "destroyedPortals").EnumerateArray().Any(
                        predicate: id => WorldJson.Same(left: id.GetString(),
                                right: WorldJson.Text(row: portal, name: "id")));
                Sprite2D sprite = _canvas.Sprite(key: destroyed ? "portal-map-ruin" : "portal-map", world: true,
                        id: "minimap." + WorldJson.Text(row: portal, name: "id"));
                sprite.Position = new Vector2(x: (float)x, y: 160);
            }
        }

        foreach (JsonElement player in reveal.GetProperty(propertyName: "players").EnumerateArray())
        {
            Sprite2D sprite = _canvas.Sprite(key: "pointer-map", world: true,
                    id: "minimap." + WorldJson.Text(row: player, name: "id"));
            sprite.Position = new Vector2(x: player.GetProperty(propertyName: "x").GetSingle(), y: 160);
            sprite.Modulate = _canvas.ReadColor(row: player.GetProperty(propertyName: "color"));
            sprite.SetMeta(name: "player_number", value: player.GetProperty(propertyName: "number").GetInt32());
            sprite.SetMeta(name: "player_shape", value: WorldJson.Text(row: player, name: "shape"));
            sprite.SetMeta(name: "player_name", value: WorldJson.Text(row: player, name: "name"));
        }

        foreach (JsonElement id in reveal.GetProperty(propertyName: "knownDefenses").EnumerateArray())
        {
            JsonElement site = _map.GetProperty(propertyName: "walls").EnumerateArray().Concat(
                    second: _map.GetProperty(propertyName: "towers").EnumerateArray()).Single(
                            predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "id"),
                                    right: id.GetString()));
            Sprite2D sprite = _canvas.Sprite(key: "tree-mark", world: true, id: "minimap." + id.GetString());
            sprite.Position = new Vector2(x: site.GetProperty(propertyName: "x").GetSingle(), y: 160);
        }
    }

    private readonly MainThreadGateway _gateway;
    private readonly WorldCanvas _canvas;
    private readonly JsonElement _definition;
    private readonly JsonElement _map;

    private void ProjectMapState(Sprite2D sprite, string id, JsonElement sample, JsonElement state, double fraction,
            double time)
    {
        _gateway.RequireThread();
        foreach (JsonElement plant in _map.GetProperty(propertyName: "plants").EnumerateArray())
        {
            if (id.StartsWith(value: WorldJson.Text(row: plant, name: "id") + ".stock.",
                    comparisonType: StringComparison.Ordinal))
            {
                int layers = plant.GetProperty(propertyName: "stockLayers").GetArrayLength();
                sprite.Visible = id[^1] - '0' < Math.Ceiling(a: layers * fraction);
            }
        }

        foreach (JsonElement clearing in _map.GetProperty(propertyName: "clearings").EnumerateArray())
        {
            if (id.StartsWith(value: WorldJson.Text(row: clearing, name: "id") + ".",
                    comparisonType: StringComparison.Ordinal))
            {
                sprite.Visible = !state.GetProperty(propertyName: "stump").GetBoolean();
                float angle = state.GetProperty(propertyName: "rotation").GetSingle();
                double duration = WorldJson.Number(row: state, name: "duration");
                angle *= duration > 0 ? (float)Math.Min(val1: 1, val2: time / duration) : 1;
                int tree = id[^1] - '0';
                JsonElement offset = clearing.GetProperty(propertyName: "trees")[tree].GetProperty(
                        propertyName: "offset");
                float pivot = clearing.GetProperty(propertyName: "x").GetSingle() * 8 + offset[0].GetSingle() * 8;
                var origin = new Vector2(x: pivot, y: 0);
                sprite.Position = origin + (sprite.Position - origin).Rotated(angle: angle);
                sprite.Rotation = angle;
            }
        }

        for (int index = 0; index < 2; index++)
        {
            JsonElement rally = _map.GetProperty(propertyName: "rallies")[index];
            if (id.StartsWith(value: WorldJson.Text(row: rally, name: "id") + ".",
                    comparisonType: StringComparison.Ordinal))
            {
                JsonElement current = WorldJson.Find(rows: _map.GetProperty(propertyName: "rallySamples"), key: "id",
                        value: WorldJson.Text(row: sample, name: "rally"));
                sprite.Position = new Vector2(x: current.GetProperty(propertyName: "rallies")[index].GetSingle() * 8,
                        y: sprite.Position.Y);
            }
        }
    }

    private void AddCollision(string id, float x, float y, float width, float height, uint layer)
    {
        _gateway.RequireThread();
        var body = new StaticBody2D { Position = new Vector2(x: x, y: y), CollisionLayer = layer, CollisionMask = 1 };
        body.SetMeta(name: "resource_id", value: id);
        var shape = new RectangleShape2D { Size = new Vector2(x: width, y: height) };
        _canvas.Resources.Add(item: shape);
        body.AddChild(node: new CollisionShape2D { Shape = shape });
        _canvas.Owners[0].AddChild(node: body);
    }

    private void ProjectClearingMarkers(string sampleId)
    {
        _gateway.RequireThread();
        JsonElement sample = WorldJson.Find(rows: _definition.GetProperty(propertyName: "samples"), key: "id",
                value: sampleId);
        JsonElement state = WorldJson.Find(rows: _map.GetProperty(propertyName: "clearingStates"), key: "id",
                value: WorldJson.Text(row: sample, name: "clearing"));
        bool stump = state.GetProperty(propertyName: "stump").GetBoolean();
        if (!stump && !state.GetProperty(propertyName: "mark").GetBoolean())
        {
            return;
        }

        foreach (JsonElement clearing in _map.GetProperty(propertyName: "clearings").EnumerateArray())
        {
            for (int index = 0; index < 2; index++)
            {
                Sprite2D sprite = _canvas.Sprite(key: stump ? "stump" : "tree-mark", world: true,
                        id: WorldJson.Text(row: clearing, name: "id") + ".state."
                                + index.ToString(provider: CultureInfo.InvariantCulture));
                JsonElement offset = clearing.GetProperty(propertyName: "trees")[index].GetProperty(
                        propertyName: "offset");
                sprite.Position = new Vector2(x: ((clearing.GetProperty(propertyName: "x").GetSingle()
                        + offset[0].GetSingle()) * 8) - (sprite.Texture.GetWidth() / 2),
                        y: stump ? -20 : -60);
            }
        }
    }
}
