using System;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.World;

/// <summary>Projects the portals and the loop effects of a world preview: ruins, interiors and clips.</summary>
internal sealed class WorldPortalScene
{
    internal WorldPortalScene(MainThreadGateway gateway, WorldCanvas canvas, JsonElement definition,
            JsonElement effects, WorldEffectScene effectScene)
    {
        _gateway = gateway;
        _canvas = canvas;
        _definition = definition;
        _effects = effects;
        _effectScene = effectScene;
    }

    internal void ProjectPortals(string state, double time)
    {
        _gateway.RequireThread();
        foreach (JsonElement portal in _definition.GetProperty(propertyName: "portals").EnumerateArray())
        {
            string id = WorldJson.Text(row: portal, name: "id");
            float x = portal.GetProperty(propertyName: "x").GetSingle() * 8;
            if (WorldJson.Same(left: state, right: "ruins"))
            {
                ProjectRuin(portal: portal, x: x);
                continue;
            }

            Sprite2D back = _canvas.Sprite(key: WorldJson.Text(row: portal, name: "back"), world: false,
                    id: id + ".back");
            back.Position = new Vector2(x: x - 22, y: -70);
            back.ZIndex = 1;
            ProjectInterior(id: id, x: x, active: state is not "closed", time: time);
            Sprite2D front = _canvas.Sprite(key: WorldJson.Text(row: portal, name: "front"), world: false,
                    id: id + ".front");
            front.Position = new Vector2(x: x - 24, y: -70);
            front.ZIndex = 5;
            ProjectPortalClip(portal: portal, state: state, x: x, previewTime: time);
            if (WorldJson.Same(left: state, right: "warning"))
            {
                _effectScene.ProjectWarning(effect: new WorldEffectState(id: "portal.warning", source: id, started: 0,
                        originX: x, originY: -70, targetX: x, targetY: -70, contacted: false),
                        row: _canvas.Effect(id: "portal.warning"));
            }
        }
    }

    internal void ProjectLoops(JsonElement sample, double time)
    {
        _gateway.RequireThread();
        foreach (JsonElement loop in sample.GetProperty(propertyName: "loops").EnumerateArray())
        {
            string id = loop.GetString() ?? string.Empty;
            _effectScene.ProjectEffect(effect: new WorldEffectState(id: id, source: "survivor", started: 0, originX: 0,
                    originY: -8, targetX: 0, targetY: -8, contacted: false), time: time);
        }

        if (sample.GetProperty(propertyName: "loops").EnumerateArray().Any(
                predicate: row => WorldJson.Same(left: row.GetString(), right: "fire.loop")))
        {
            var gradient = new Gradient();
            gradient.SetColor(point: 0, color: new Color(r: 1, g: 1, b: 1, a: 1));
            gradient.SetColor(point: 1, color: new Color(r: 0, g: 0, b: 0, a: 0));
            var texture = new GradientTexture2D
            {
                Gradient = gradient,
                Width = 64,
                Height = 64,
                Fill = GradientTexture2D.FillEnum.Radial
            };
            _canvas.Resources.Add(item: texture);
            _canvas.Resources.Add(item: gradient);
            var light = new PointLight2D
            {
                Texture = texture,
                Energy = 0.7f,
                Color = new Color(r: 1, g: 0.65f, b: 0.28f),
                Position = new Vector2(x: 0, y: -12)
            };
            light.SetMeta(name: "resource_id", value: "current.firelight");
            _canvas.Owners[0].AddChild(node: light);
        }
    }

    internal string PortalState(JsonElement sample, double time)
    {
        string state = WorldJson.Text(row: sample, name: "portalState");
        return WorldJson.Same(left: state, right: "destroying")
                && time >= WorldJson.Number(row: _canvas.Effect(id: "portal.destroy"),
                        name: "duration") ? "ruins" : state;
    }

    private readonly MainThreadGateway _gateway;
    private readonly WorldCanvas _canvas;
    private readonly JsonElement _definition;
    private readonly JsonElement _effects;
    private readonly WorldEffectScene _effectScene;

    /// <summary>Lays the stones of a ruin where the game lays them, so they lie on the ground here too.</summary>
    private void ProjectRuin(JsonElement portal, float x)
    {
        _gateway.RequireThread();
        int index = 0;
        foreach (JsonElement part in portal.GetProperty(propertyName: "debris").EnumerateArray())
        {
            Sprite2D sprite = _canvas.Sprite(key: part.GetString() ?? string.Empty, world: false,
                    id: WorldJson.Text(row: portal, name: "id") + ".ruin."
                            + index.ToString(provider: CultureInfo.InvariantCulture));
            (double left, double top) = PortalStage.Stone(index: index, size: (sprite.Texture.GetWidth(),
                    sprite.Texture.GetHeight()));
            sprite.Position = new Vector2(x: x + (float)left, y: (float)top);
            sprite.ZIndex = 3;
            sprite.SetMeta(name: "permanent", value: true);
            sprite.SetMeta(name: "active", value: false);
            sprite.SetMeta(name: "passable", value: true);
            index++;
        }
    }

    private void ProjectInterior(string id, float x, bool active, double time)
    {
        _gateway.RequireThread();
        var shader = new Shader { Code = WorldChecks.PortalShader };
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter(param: "preview_time", value: (float)time);
        material.SetShaderParameter(param: "tint",
                value: _canvas.ReadColor(row: _effects.GetProperty(propertyName: "portalColor")));
        _canvas.Resources.Add(item: material);
        _canvas.Resources.Add(item: shader);
        var interior = new Polygon2D
        {
            Polygon = [new Vector2(x: -18, y: -62), new Vector2(x: 18, y: -62), new Vector2(x: 18, y: 0),
                new Vector2(x: -18, y: 0)],
            UV = [new Vector2(x: 0, y: 0), new Vector2(x: 1, y: 0), new Vector2(x: 1, y: 1), new Vector2(x: 0, y: 1)],
            Position = new Vector2(x: x, y: 0),
            Material = material,
            Visible = active,
            ZIndex = 2,
        };
        interior.SetMeta(name: "resource_id", value: id + ".interior");
        _canvas.Owners[0].AddChild(node: interior);
    }

    private void ProjectPortalClip(JsonElement portal, string state, float x, double previewTime)
    {
        _gateway.RequireThread();
        string clipId = WorldJson.Text(row: _definition.GetProperty(propertyName: "clips"), name: state);
        JsonElement clip = WorldJson.Find(rows: _effects.GetProperty(propertyName: "portalClips"), key: "id",
                value: clipId);
        double length = WorldJson.Number(row: clip, name: "stop");
        double time = clip.GetProperty(propertyName: "loop").GetBoolean() ? previewTime % length
                : Math.Min(val1: previewTime, val2: length);
        int index = 0;
        foreach (JsonElement layer in clip.GetProperty(propertyName: "layers").EnumerateArray())
        {
            JsonElement[] keys = [.. layer.GetProperty(propertyName: "keys").EnumerateArray().Where(
                    predicate: key => key.TryGetProperty(propertyName: "sprite", value: out JsonElement sprite)
                            && sprite.ValueKind == JsonValueKind.String)];
            if (keys.Length == 0)
            {
                continue;
            }

            JsonElement key = keys.Last(predicate: row => WorldJson.Number(row: row, name: "time") <= time + 0.000001);
            string partKey = WorldJson.Text(row: key, name: "sprite");
            JsonElement part = WorldJson.Part(pack: _effects, key: partKey);
            Sprite2D sprite = _canvas.Sprite(key: partKey, world: false,
                    id: WorldJson.Text(row: portal, name: "id") + ".clip."
                            + index.ToString(provider: CultureInfo.InvariantCulture));
            JsonElement registration = part.GetProperty(propertyName: "registration").GetProperty(
                    propertyName: "offsetTopLeftExact");
            sprite.Position = new Vector2(x: x + registration[0].GetSingle(), y: registration[1].GetSingle()
                    - part.GetProperty(propertyName: "registration").GetProperty(propertyName: "logicalRect")
                            .GetProperty(propertyName: "height").GetSingle());
            sprite.ZIndex = 3;
            sprite.SetMeta(name: "clip_id", value: clipId);
            sprite.SetMeta(name: "sample_time", value: time);
            ProjectAnimation(layer: layer, sprite: sprite, length: length, id: clipId + "." + index.ToString(
                    provider: CultureInfo.InvariantCulture));
            index++;
        }
    }

    private void ProjectAnimation(JsonElement layer, Sprite2D sprite, double length, string id)
    {
        _gateway.RequireThread();
        var animation = new Animation { Length = (float)length };
        int track = animation.AddTrack(type: Animation.TrackType.Value);
        animation.TrackSetPath(trackIdx: track, path: ".:texture");
        animation.ValueTrackSetUpdateMode(trackIdx: track, mode: Animation.UpdateMode.Discrete);
        foreach (JsonElement key in layer.GetProperty(propertyName: "keys").EnumerateArray())
        {
            if (key.TryGetProperty(propertyName: "sprite", value: out JsonElement value)
                    && value.ValueKind == JsonValueKind.String)
            {
                animation.TrackInsertKey(trackIdx: track, time: WorldJson.Number(row: key, name: "time"),
                        key: _canvas.Texture(key: value.GetString() ?? string.Empty, world: false));
            }
        }

        _canvas.Resources.Add(item: animation);
        sprite.SetMeta(name: "native_animation", value: animation);
        sprite.SetMeta(name: "animation_id", value: id);
    }
}
