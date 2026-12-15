using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.World;

/// <summary>Projects effects and warnings of a world preview and holds its transient effects and counters.</summary>
internal sealed class WorldEffectScene
{
    internal WorldEffectScene(MainThreadGateway gateway, WorldCanvas canvas, JsonElement definition)
    {
        _gateway = gateway;
        _canvas = canvas;
        _definition = definition;
    }

    internal List<WorldEffectState> Transients { get; } = [];

    internal long Epoch { get; set; }

    internal int Events { get; set; }

    internal double Time { get; set; }

    internal bool ValidSource(string source)
    {
        return source is "friendly" or "enemy" or "tower" or "survivor" or "bloater" or "spitter"
                || _definition.GetProperty(propertyName: "portals").EnumerateArray().Any(
                        predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "id"), right: source));
    }

    internal void ProjectEffect(WorldEffectState effect, double time)
    {
        _gateway.RequireThread();
        JsonElement row = _canvas.Effect(id: effect.Id);
        double age = time - effect.Started;
        string kind = WorldJson.Text(row: row, name: "kind");
        if (effect.Contacted && WorldJson.Same(left: kind, right: "projectile"))
        {
            return;
        }

        if (WorldJson.Same(left: kind, right: "particles"))
        {
            ProjectParticles(effect: effect, row: row, age: age);
        }
        else if (WorldJson.Same(left: kind, right: "warning") || WorldJson.Same(left: kind, right: "marker"))
        {
            ProjectWarning(effect: effect, row: row);
        }
        else
        {
            Sprite2D sprite = _canvas.Sprite(key: WorldJson.Text(row: row, name: "part"), world: false,
                    id: "effect." + effect.Id + "." + Events.ToString(provider: CultureInfo.InvariantCulture));
            sprite.Modulate = _canvas.ReadColor(row: row.GetProperty(propertyName: "color"));
            sprite.Position = new Vector2(x: effect.OriginX, y: effect.OriginY);
            if (WorldJson.Same(left: kind, right: "projectile"))
            {
                var delta = new Vector2(x: effect.TargetX - effect.OriginX, y: effect.TargetY - effect.OriginY);
                sprite.Position += delta.Normalized() * Math.Min(val1: delta.Length(), val2: (float)age
                        * row.GetProperty(propertyName: "speedPixelsPerSecond").GetSingle());
                sprite.Rotation = delta.Angle();
            }
            else if (WorldJson.Same(left: kind, right: "stain"))
            {
                float fade = row.GetProperty(propertyName: "fadeSeconds").GetSingle();
                float alpha = (float)Math.Min(val1: 1,
                        val2: (WorldJson.Number(row: row, name: "duration") - age) / fade);
                sprite.Modulate = new Color(r: sprite.Modulate.R, g: sprite.Modulate.G, b: sprite.Modulate.B,
                        a: sprite.Modulate.A * alpha);
                sprite.SetMeta(name: "cosmetic_only", value: true);
            }

            sprite.ZIndex = 20;
        }
    }

    internal void ProjectWarning(WorldEffectState effect, JsonElement row)
    {
        _gateway.RequireThread();
        string label = row.TryGetProperty(propertyName: "label", value: out JsonElement text)
                ? text.GetString() ?? string.Empty : effect.Id;
        var canvas = new CanvasLayer
        {
            Layer = WorldJson.Same(left: WorldJson.Text(row: row, name: "kind"), right: "warning") ? 100 : 50
        };
        int index = _definition.GetProperty(propertyName: "portals").EnumerateArray().TakeWhile(
                predicate: portal => !WorldJson.Same(left: WorldJson.Text(row: portal, name: "id"),
                        right: effect.Source)).Count();
        var warning = new Label
        {
            Text = label + " / " + effect.Source,
            Position = new Vector2(x: 24, y: 64 + Math.Min(val1: index, val2: 5) * 28),
            Modulate = new Color(r: 0.96f, g: 0.95f, b: 0.87f)
        };
        warning.SetMeta(name: "resource_id", value: "effect." + effect.Id);
        warning.SetMeta(name: "source_id", value: effect.Source);
        canvas.AddChild(node: warning);
        _canvas.Owners[0].AddChild(node: canvas);
        if (WorldJson.Same(left: WorldJson.Text(row: row, name: "kind"), right: "marker"))
        {
            Sprite2D marker = _canvas.Sprite(key: WorldJson.Text(row: row, name: "part"), world: false,
                    id: "effect." + effect.Id + ".marker");
            marker.Position = new Vector2(x: effect.OriginX, y: effect.OriginY - 12);
            marker.Modulate = _canvas.ReadColor(row: row.GetProperty(propertyName: "color"));
            var outline = new Line2D
            {
                Width = 1,
                Closed = true,
                Points = [new Vector2(x: -6, y: -12), new Vector2(x: 6, y: -12),
                    new Vector2(x: 6, y: 0), new Vector2(x: -6, y: 0)],
                DefaultColor = new Color(r: 0.95f, g: 0.94f, b: 0.85f),
                Position = new Vector2(x: effect.OriginX, y: effect.OriginY)
            };
            outline.SetMeta(name: "resource_id", value: "effect." + effect.Id + ".outline");
            _canvas.Owners[0].AddChild(node: outline);
        }
    }

    internal void Cancel()
    {
        Epoch = Interlocked.Increment(location: ref _nextEpoch);
        Time = 0;
        Events = 0;
        Transients.Clear();
    }

    private readonly MainThreadGateway _gateway;
    private readonly WorldCanvas _canvas;
    private readonly JsonElement _definition;
    private static long _nextEpoch;

    private void ProjectParticles(WorldEffectState effect, JsonElement row, double age)
    {
        _gateway.RequireThread();
        bool loop = row.GetProperty(propertyName: "loop").GetBoolean();
        float lifetime = row.GetProperty(propertyName: "duration").GetSingle();
        var particles = new CpuParticles2D
        {
            Amount = row.GetProperty(propertyName: "amount").GetInt32(),
            Lifetime = lifetime,
            OneShot = !loop,
            Emitting = true,
            SpeedScale = 0,
            LocalCoords = true,
            UseFixedSeed = true,
            Seed = 13,
            Texture = _canvas.Texture(key: WorldJson.Text(row: row, name: "part"), world: false),
            Position = new Vector2(x: effect.OriginX, y: effect.OriginY),
            Direction = new Vector2(x: 0, y: -1),
            Spread = 45,
            InitialVelocityMin = 6,
            InitialVelocityMax = row.GetProperty(propertyName: "speedPixelsPerSecond").GetSingle(),
            Gravity = new Vector2(x: 0, y: row.GetProperty(propertyName: "gravityPixelsPerSecondSquared").GetSingle()),
            Color = _canvas.ReadColor(row: row.GetProperty(propertyName: "color")),
            ZIndex = 20,
            AnimSpeedMin = 1,
            AnimSpeedMax = 1,
        };
        var material = new CanvasItemMaterial
        {
            ParticlesAnimation = true,
            ParticlesAnimHFrames = row.GetProperty(propertyName: "textureFrames")[0].GetInt32(),
            ParticlesAnimVFrames = row.GetProperty(propertyName: "textureFrames")[1].GetInt32(),
            ParticlesAnimLoop = loop
        };
        particles.Material = material;
        _canvas.Resources.Add(item: material);
        particles.SetMeta(name: "resource_id", value: "effect." + effect.Id);
        particles.SetMeta(name: "source_id", value: effect.Source);
        particles.SetMeta(name: "preview_time", value: age);
        string sound = row.GetProperty(propertyName: "sound").GetString() ?? string.Empty;
        if (row.TryGetProperty(propertyName: "soundByBody", value: out JsonElement bodies)
                && bodies.TryGetProperty(propertyName: effect.Source, value: out JsonElement actor))
        {
            sound = WorldJson.Text(row: actor, name: "sound");
        }
        particles.SetMeta(name: "sound_reference", value: sound);
        _canvas.Owners[0].AddChild(node: particles);
        particles.RequestParticlesProcess(processTime: (float)(loop ? age % lifetime
                : Math.Min(val1: age, val2: lifetime)));
    }
}
