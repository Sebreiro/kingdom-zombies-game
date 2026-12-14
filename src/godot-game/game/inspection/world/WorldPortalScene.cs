using System;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.World;

/// <summary>Projects the ruins, interiors and animated clips of the portals of a world preview.</summary>
internal sealed class WorldPortalScene
{
    internal WorldPortalScene(MainThreadGateway gateway, WorldCanvas canvas, JsonElement definition,
            JsonElement effects)
    {
        _gateway = gateway;
        _canvas = canvas;
        _definition = definition;
        _effects = effects;
    }

    internal void ProjectRuin(JsonElement portal, float x)
    {
        _gateway.RequireThread();
        int index = 0;
        foreach (JsonElement part in portal.GetProperty(propertyName: "debris").EnumerateArray())
        {
            Sprite2D sprite = _canvas.Sprite(key: part.GetString() ?? string.Empty, world: false,
                    id: WorldJson.Text(row: portal, name: "id") + ".ruin."
                            + index.ToString(provider: CultureInfo.InvariantCulture));
            sprite.Position = new Vector2(x: x - 24 + index * 3, y: -6 - (index % 2) * 3);
            sprite.ZIndex = 3;
            sprite.SetMeta(name: "permanent", value: true);
            sprite.SetMeta(name: "active", value: false);
            sprite.SetMeta(name: "passable", value: true);
            index++;
        }
    }

    internal void ProjectInterior(string id, float x, bool active, double time)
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

    internal void ProjectPortalClip(JsonElement portal, string state, float x, double previewTime)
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
