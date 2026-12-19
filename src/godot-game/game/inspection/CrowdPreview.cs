using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using KingdomZombies.Inspection.Crowd;
using KingdomZombies.Inspection.Rig;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Owns real equipped crowds, four redundant player identities and retained wildlife cycles.</summary>
internal sealed class CrowdPreview
{
    internal CrowdPreview(Node2D root, MainThreadGateway gateway, Func<string, byte[]?> read)
    {
        gateway.RequireThread();
        _root = root;
        _gateway = gateway;
        _definitions = new CrowdDefinitions(read: read);
        _rigs = new RigScenes(gateway: gateway, read: _definitions.Read);
    }

    internal JsonElement Snapshot => JsonSerializer.SerializeToElement(value: new
    {
        actors = _subjects.Count,
        survivors = _current.Values.Count(predicate: value => CrowdDefinitions.Text(row: value, name: "kind") is "alive"
                && CrowdDefinitions.Text(row: value, name: "body") is "CH-01"),
        zombies = _current.Values.Count(predicate: value => CrowdDefinitions.Text(row: value, name: "kind") is "alive"
                && CrowdDefinitions.Text(row: value, name: "body") is not "CH-01"),
        persistent = _current.Values.Count(
                predicate: value => CrowdDefinitions.Text(row: value, name: "kind") is "corpse" or "pile"),
        selected = _selected,
        controlled = _controlled,
        night = _night,
        gameplayEvents = 0,
        performanceCertified = false,
    });

    internal void Attach()
    {
        _gateway.RequireThread();
        if (_attached || _closed || _root.HasNode(path: "Crowd"))
        {
            throw new InvalidOperationException(message: "CROWD_ALREADY_ATTACHED_OR_CLOSED");
        }

        var surface = new Node2D { Name = "Crowd", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        _root.AddChild(node: surface);
        surface.AddChild(node: new Polygon2D
        {
            Name = "Background",
            Polygon = [Vector2.Zero, new Vector2(x: 1280, y: 0),
                new Vector2(x: 1280, y: 1280), new Vector2(x: 0, y: 1280)],
            ZIndex = -10
        });
        var validator = new Node2D { Name = "Validator" };
        surface.AddChild(node: validator);
        var validation = CorpsePreview.Open(root: validator, gateway: _gateway, read: _definitions.Read);
        validation.Close();
        surface.RemoveChild(node: validator);
        validator.QueueFree();
        _attached = true;
        foreach (JsonElement row in _definitions.Fixture.GetProperty(propertyName: "actors").EnumerateArray())
        {
            string id = CrowdDefinitions.Text(row: row, name: "id");
            JsonElement at = row.GetProperty(propertyName: "position");
            var actor = new Node2D { Name = id, Position = new Vector2(x: at[0].GetSingle(), y: at[1].GetSingle()) };
            actor.SetMeta(name: "actor_id", value: id);
            surface.AddChild(node: actor);
            _subjects.Add(key: id, value: new CorpsePreview(root: actor, gateway: _gateway, read: _definitions.Read,
                    definition: _definitions.CorpseDefinition, common: _definitions.Common,
                    weapons: _definitions.Weapons, clothing: _definitions.Clothing, rigs: _rigs));
            _current.Add(key: id, value: row.Clone());
            ProjectActor(id: id, selected: false);
        }

        surface.AddChild(node: new Node2D { Name = "Wildlife_rabbit", Position = new Vector2(x: 850, y: 80) });
        surface.AddChild(node: new Node2D { Name = "Wildlife_deer", Position = new Vector2(x: 900, y: 80) });
        Wildlife(body: "rabbit", action: "idle", elapsedSeconds: 0, facing: 1, selected: false);
        Wildlife(body: "deer", action: "idle", elapsedSeconds: 0, facing: -1, selected: false);
        Select(id: CrowdDefinitions.Text(row: _definitions.Fixture, name: "selected"));
        SetNight(night: false);
    }

    internal void Select(string id)
    {
        _gateway.RequireThread();
        RequireActive();
        if (!_subjects.ContainsKey(key: id))
        {
            throw new InvalidDataException(message: "CROWD_SELECTION");
        }

        if (_selected.Length > 0 && !StringComparer.Ordinal.Equals(x: _selected, y: id))
        {
            ProjectActor(id: _selected, selected: false);
        }

        _selected = id;
        ProjectActor(id: id, selected: true);
        Publish();
    }

    internal void RestoreRemaining(string id, JsonElement equipment)
    {
        _gateway.RequireThread();
        RequireActive();
        if (!_subjects.TryGetValue(key: id, value: out CorpsePreview? subject))
        {
            throw new InvalidDataException(message: "CROWD_REMAINING_ID");
        }

        JsonElement row = _current[id];
        subject.Restore(body: CrowdDefinitions.Text(row: row, name: "body"),
                kind: CrowdDefinitions.Text(row: row, name: "kind"),
                equipment: equipment, selected: StringComparer.Ordinal.Equals(x: id, y: _selected),
                facing: row.GetProperty(propertyName: "facing").GetInt32());
        JsonObject candidate = JsonNode.Parse(json: row.GetRawText())?.AsObject()
                ?? throw new InvalidDataException(message: "CROWD_ROW");
        candidate["equipment"] = JsonNode.Parse(json: subject.Snapshot.GetProperty(propertyName: "equipment")
                .GetRawText());
        _current[id] = JsonSerializer.SerializeToElement(value: candidate);
        Identity(id: id);
        Publish();
    }

    internal void TransferControl(string from, string to)
    {
        _gateway.RequireThread();
        RequireActive();
        if (!StringComparer.Ordinal.Equals(x: from, y: _controlled) || StringComparer.Ordinal.Equals(x: from, y: to)
                || !_current.TryGetValue(key: to, value: out JsonElement destination)
                || destination.GetProperty(propertyName: "player").ValueKind
                        is not JsonValueKind.String)
        {
            throw new InvalidDataException(message: "CROWD_CONTROL_TRANSFER");
        }

        JsonObject previous = JsonNode.Parse(json: _current[from].GetProperty(propertyName: "equipment")
                .GetRawText())?.AsObject() ?? throw new InvalidDataException(message: "CROWD_CONTROL_GEAR");
        JsonObject next = JsonNode.Parse(json: destination.GetProperty(propertyName: "equipment").GetRawText())
                ?.AsObject() ?? throw new InvalidDataException(message: "CROWD_CONTROL_GEAR");
        _ = previous.Remove(propertyName: "crown");
        next["crown"] = "K21";
        RestoreRemaining(id: from, equipment: JsonSerializer.SerializeToElement(value: previous));
        RestoreRemaining(id: to, equipment: JsonSerializer.SerializeToElement(value: next));
        _controlled = to;
        Publish();
    }

    internal void SetNight(bool night)
    {
        _gateway.RequireThread();
        RequireActive();
        _night = night;
        JsonElement setting = _definitions.Fixture.GetProperty(propertyName: night ? "night" : "day");
        _root.GetNode<Node2D>(path: "Crowd").Modulate = new Color(
                code: CrowdDefinitions.Text(row: setting, name: "modulate"));
        _root.GetNode<Polygon2D>(path: "Crowd/Background").Color = new Color(code: CrowdDefinitions.Text(row: setting,
                name: "background"));
        Publish();
    }

    internal void Wildlife(string body, string action, double elapsedSeconds, int facing, bool selected)
    {
        _gateway.RequireThread();
        RequireActive();
        if (body is not ("rabbit" or "deer") || !double.IsFinite(d: elapsedSeconds)
                || elapsedSeconds is < 0 or > 60 || facing is not (-1 or 1)
                || !_definitions.Identities.GetProperty(propertyName: "wildlife").GetProperty(propertyName: body)
                        .TryGetProperty(propertyName: action, value: out JsonElement selection))
        {
            throw new InvalidDataException(message: "CROWD_WILDLIFE_SELECTION");
        }

        string part = selection.GetString() ?? throw new InvalidDataException(message: "CROWD_WILDLIFE_PART");
        if (action is not "corpse")
        {
            JsonElement clip = _definitions.Identities.GetProperty(propertyName: "clips").EnumerateArray().Single(
                    predicate: value => StringComparer.Ordinal.Equals(
                            x: CrowdDefinitions.Text(row: value, name: "name"), y: part));
            double stop = clip.GetProperty(propertyName: "stop").GetDouble();
            double time = action is "death" ? Math.Min(val1: elapsedSeconds, val2: stop)
                    : elapsedSeconds % stop;
            part = CrowdDefinitions.Text(row: clip.GetProperty(propertyName: "frames").EnumerateArray().Last(
                    predicate: frame => frame.GetProperty(propertyName: "time").GetDouble() <= time), name: "part");
            if (action is "death" && elapsedSeconds >= stop)
            {
                part = CrowdDefinitions.Text(row: _definitions.Identities.GetProperty(propertyName: "wildlife")
                        .GetProperty(propertyName: body), name: "corpse");
            }
        }

        Node2D owner = _root.GetNode<Node2D>(path: "Crowd/Wildlife_" + body);
        RetireWildlife(owner: owner);
        JsonElement definition = Part(id: part);
        JsonElement offset = definition.GetProperty(propertyName: "registration").GetProperty(
                propertyName: "offsetTopLeftExact");
        var at = new Vector2(x: offset[0].GetSingle() * facing, y: offset[1].GetSingle());
        if (action is "hit") { at.X -= facing; }

        var sprite = new Sprite2D
        {
            Name = "Animal",
            Centered = false,
            Texture = Texture(id: part),
            Position = at,
            Scale = new Vector2(x: facing, y: 1),
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        };
        sprite.SetMeta(name: "source", value: part);
        owner.AddChild(node: sprite);
        owner.SetMeta(name: "wildlife", value: JsonSerializer.Serialize(value: new
        {
            body,
            action,
            elapsedSeconds,
            facing,
            part,
            selected,
            gameplayEvents = 0,
            stunSeconds = 0,
        }));
        if (selected) { WildlifeOutline(owner: owner, sprite: sprite); }
    }

    internal void Close()
    {
        _gateway.RequireThread();
        if (!_closed)
        {
            _closed = true;
            _attached = false;
            foreach (CorpsePreview subject in _subjects.Values)
            {
                subject.Close();
            }

            _subjects.Clear();
            _current.Clear();
            if (_root.HasNode(path: "Crowd"))
            {
                Node surface = _root.GetNode(path: "Crowd");
                foreach (string body in new[] { "rabbit", "deer" })
                {
                    if (surface.HasNode(path: "Wildlife_" + body))
                    {
                        RetireWildlife(owner: surface.GetNode<Node2D>(path: "Wildlife_" + body));
                    }
                }

                _root.RemoveChild(node: surface);
                surface.QueueFree();
            }

            foreach (Texture2D texture in _textures.Values)
            {
                texture.Dispose();
            }

            _textures.Clear();
            _root.RemoveMeta(name: "crowd");
        }
    }

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly CrowdDefinitions _definitions;
    private readonly RigScenes _rigs;
    private readonly Dictionary<string, CorpsePreview> _subjects = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, JsonElement> _current = new(comparer: StringComparer.Ordinal);
    private readonly Dictionary<string, AtlasTexture> _textures = new(comparer: StringComparer.Ordinal);
    private bool _attached;
    private bool _closed;
    private bool _night;
    private string _selected = "";
    private string _controlled = "survivor-000";

    private void RequireActive()
    {
        if (!_attached || _closed)
        {
            throw new InvalidOperationException(message: "CROWD_CLOSED_OR_DETACHED");
        }
    }

    private void Publish()
    {
        _gateway.RequireThread();
        _root.SetMeta(name: "crowd", value: Snapshot.GetRawText());
    }

    private void ProjectActor(string id, bool selected)
    {
        _gateway.RequireThread();
        JsonElement row = _current[id];
        _subjects[id].Restore(body: CrowdDefinitions.Text(row: row, name: "body"),
                kind: CrowdDefinitions.Text(row: row, name: "kind"),
                equipment: row.GetProperty(propertyName: "equipment"), selected: selected,
                facing: row.GetProperty(propertyName: "facing").GetInt32());
        Identity(id: id);
    }

    private void Identity(string id)
    {
        _gateway.RequireThread();
        JsonElement player = _current[id].GetProperty(propertyName: "player");
        if (player.ValueKind is not JsonValueKind.String)
        {
            return;
        }

        JsonElement identity = _definitions.Identities.GetProperty(propertyName: "players").EnumerateArray().Single(
                predicate: value => StringComparer.Ordinal.Equals(x: CrowdDefinitions.Text(row: value, name: "number"),
                        y: player.GetString()));
        Node2D visual = _root.GetNode<Node2D>(path: "Crowd/" + id + "/Visual");
        if (visual.HasNode(path: "Identity"))
        {
            Node previous = visual.GetNode(path: "Identity");
            visual.RemoveChild(node: previous);
            previous.QueueFree();
        }

        var owner = new Node2D { Name = "Identity", Position = new Vector2(x: 24, y: -12) };
        visual.AddChild(node: owner);
        var color = new Color(code: CrowdDefinitions.Text(row: identity, name: "color"));
        JsonElement polygon = _definitions.Identities.GetProperty(propertyName: "shapePolygons").GetProperty(
                propertyName: CrowdDefinitions.Text(row: identity, name: "shape"));
        var points = new Vector2[polygon.GetArrayLength()];
        for (int index = 0; index < points.Length; index++)
        {
            points[index] = new Vector2(x: polygon[index][0].GetSingle(), y: polygon[index][1].GetSingle());
        }
        foreach (string form in new[] { "World", "Teammate", "Minimap" })
        {
            var marker = new Node2D
            {
                Name = form,
                Position = new Vector2(x: 0, y: form is "World" ? 0
                        : form is "Teammate" ? -18 : -36)
            };
            owner.AddChild(node: marker);
            marker.AddChild(node: new Polygon2D { Name = "Shape", Polygon = points, Color = color });
            var label = new Label
            {
                Name = "Name",
                Position = new Vector2(x: 6, y: -9),
                Text = CrowdDefinitions.Text(row: identity, name: "number") + " · "
                        + CrowdDefinitions.Text(row: identity, name: "name")
            };
            label.AddThemeFontSizeOverride(name: "font_size", fontSize: 12);
            marker.AddChild(node: label);
        }

        owner.SetMeta(name: "identity", value: identity.GetRawText());
    }

    private JsonElement Part(string id)
    {
        return _definitions.Identities.GetProperty(propertyName: "parts").EnumerateArray().Single(predicate: value =>
                StringComparer.Ordinal.Equals(x: CrowdDefinitions.Text(row: value, name: "id"), y: id));
    }

    private AtlasTexture Texture(string id)
    {
        _gateway.RequireThread();
        if (!_textures.TryGetValue(key: id, value: out AtlasTexture? texture))
        {
            string path = CrowdDefinitions.Text(row: _definitions.Identities.GetProperty(propertyName: "atlas"),
                    name: "path");
            Texture2D atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(path: "res://" + path))
                    ?? throw new InvalidDataException(message: "CROWD_ATLAS_NATIVE");
            JsonElement rect = Part(id: id).GetProperty(propertyName: "atlasRect");
            texture = new AtlasTexture
            {
                Atlas = atlas,
                Region = new Rect2(x: rect[0].GetSingle(),
                        y: rect[1].GetSingle(), width: rect[2].GetSingle(), height: rect[3].GetSingle()),
                FilterClip = true
            };
            _textures.Add(key: id, value: texture);
        }

        return texture;
    }

    private void RetireWildlife(Node2D owner)
    {
        _gateway.RequireThread();
        foreach (Node child in owner.GetChildren())
        {
            owner.RemoveChild(node: child);
            if (child is Sprite2D sprite && StringComparer.Ordinal.Equals(x: child.Name.ToString(),
                    y: "SelectedOutline"))
            {
                sprite.Texture.Dispose();
            }

            child.QueueFree();
        }
    }

    private void WildlifeOutline(Node2D owner, Sprite2D sprite)
    {
        _gateway.RequireThread();
        using Image source = sprite.Texture.GetImage();
        using var output = Image.CreateEmpty(width: source.GetWidth() + 2, height: source.GetHeight() + 2,
                useMipmaps: false, format: Image.Format.Rgba8);
        for (int y = 0; y < source.GetHeight(); y++)
        {
            for (int x = 0; x < source.GetWidth(); x++)
            {
                if (source.GetPixel(x: x, y: y).A > 0)
                {
                    foreach (Vector2I offset in new[] { Vector2I.Left, Vector2I.Right, Vector2I.Up, Vector2I.Down })
                    {
                        output.SetPixel(x: x + 1 + offset.X, y: y + 1 + offset.Y, color: new Color(code: "f2e4c9"));
                    }
                }
            }
        }

        for (int y = 0; y < source.GetHeight(); y++)
        {
            for (int x = 0; x < source.GetWidth(); x++)
            {
                if (source.GetPixel(x: x, y: y).A > 0)
                {
                    output.SetPixel(x: x + 1, y: y + 1, color: Colors.Transparent);
                }
            }
        }

        owner.AddChild(node: new Sprite2D
        {
            Name = "SelectedOutline",
            Centered = false,
            Texture = ImageTexture.CreateFromImage(image: output),
            Position = sprite.Position - new Vector2(x: sprite.Scale.X, y: 1),
            Scale = sprite.Scale,
            ZIndex = 1
        });
        owner.AddChild(node: new Polygon2D
        {
            Name = "SelectedMarker",
            Polygon = [new Vector2(x: -2, y: -4),
                new Vector2(x: 2, y: -4), new Vector2(x: 0, y: -1)],
            Color = new Color(code: "f2e4c9")
        });
    }
}
