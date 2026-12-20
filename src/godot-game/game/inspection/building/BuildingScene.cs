using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Building;

/// <summary>Builds and animates the main-building scene of the building presenter.</summary>
internal sealed class BuildingScene
{
    internal BuildingScene(MainThreadGateway gateway, Node2D root, BuildingState state, BuildingPanel panel,
            JsonElement art, JsonElement assemblies, JsonElement access, string identity)
    {
        _gateway = gateway;
        _root = root;
        _state = state;
        _panel = panel;
        _art = art;
        _assemblies = assemblies;
        _access = access;
        _identity = identity;
    }

    internal void Project()
    {
        _gateway.RequireThread();
        Node2D art = _root.GetNode<Node2D>(path: "ArtScroll/Content/Art");
        foreach (Node node in art.GetChildren())
        {
            art.RemoveChild(node: node);
            node.QueueFree();
        }

        int tier = BuildingPreview.FunctionalTier(completedTier: _state.CompletedTier,
                requestedTier: _state.RequestedTier, progress: _state.Progress);
        JsonElement sample = _assemblies.GetProperty(propertyName: "samples")[_state.Sample];
        JsonElement definition = _assemblies.GetProperty(propertyName: "tierDefinitions")[tier - 1];
        string visual = _state.Defeated ? "defeated" : BuildingJson.Text(value: sample, name: "visual");
        AddSprite(parent: art, name: "Main", key: "tier-" + tier.ToString(provider: CultureInfo.InvariantCulture)
                + "-" + visual, position: Vector2.Zero);
        _root.SetMeta(name: "functional_tier", value: tier);
        _root.SetMeta(name: "health_identity", value: _identity);
        _root.SetMeta(name: "destruction_events", value: _state.DestructionEvents);
        _root.SetMeta(name: "sample_only", value: true);
        if (!_state.Defeated)
        {
            AddAccess(parent: art, tier: tier, sample: sample);
            AddGuards(parent: art, definition: definition);
            if (_state.Progress < 1 && BuildingJson.Text(value: sample, name: "work") is not "none")
            {
                AddSprite(parent: art, name: "PaidWork", key: "scaffold", position: new Vector2(x: 64, y: 50));
            }
        }

        ShowStatus(tier: tier, sample: sample, definition: definition);
        Animate();
    }

    internal void Animate()
    {
        _gateway.RequireThread();
        if (_state.Defeated)
        {
            return;
        }

        Node2D art = _root.GetNode<Node2D>(path: "ArtScroll/Content/Art");
        int tier = BuildingPreview.FunctionalTier(completedTier: _state.CompletedTier,
                requestedTier: _state.RequestedTier, progress: _state.Progress);
        JsonElement guard = _assemblies.GetProperty(propertyName: "guard");
        double interval = guard.GetProperty(propertyName: "attackProfile").GetProperty(
                propertyName: "intervalSeconds").GetDouble();
        foreach (JsonElement socket in _assemblies.GetProperty(propertyName: "tierDefinitions")[tier - 1]
                .GetProperty(propertyName: "attachments").EnumerateArray())
        {
            double time = (_state.Clock + socket.GetProperty(propertyName: "phase").GetDouble()) % interval;
            JsonElement frames = guard.GetProperty(propertyName: "frames");
            int index = time >= guard.GetProperty(propertyName: "stop").GetDouble() ? 0
                    : Math.Min(val1: 4, val2: (int)(time * 8));
            JsonElement frame = frames[index];
            Node2D attachment = art.GetNode<Node2D>(path: BuildingJson.Text(value: socket, name: "id"));
            Sprite2D body = attachment.GetNode<Sprite2D>(path: "Guard");
            SetTexture(sprite: body, key: BuildingJson.Text(value: frame, name: "part"));
            JsonElement anchor = frame.GetProperty(propertyName: "anchor");
            body.Offset = new Vector2(x: -anchor[0].GetInt32(), y: -anchor[1].GetInt32());
            Sprite2D arrow = attachment.GetNode<Sprite2D>(path: "Arrow");
            arrow.Visible = time is >= 0.25 and < 0.625;
            arrow.Position = new Vector2(x: 34 + (float)(Math.Max(val1: 0, val2: time - 0.25) * 72), y: -14);
            attachment.SetMeta(name: "sample_time", value: time);
        }

        int flame = (int)(_state.Clock * 8) % 8;
        SetTexture(sprite: art.GetNode<Sprite2D>(path: "Flame"), key: "flame-" + flame.ToString(
                provider: CultureInfo.InvariantCulture));
    }

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _root;
    private readonly BuildingState _state;
    private readonly BuildingPanel _panel;
    private readonly JsonElement _art;
    private readonly JsonElement _assemblies;
    private readonly JsonElement _access;
    private readonly string _identity;

    private void AddAccess(Node2D parent, int tier, JsonElement sample)
    {
        _gateway.RequireThread();
        JsonElement stash = _access.GetProperty(propertyName: "stash");
        bool opened = sample.GetProperty(propertyName: "stashOpen").GetBoolean();
        AddSprite(parent: parent, name: "Stash",
                key: BuildingJson.Text(value: stash, name: opened ? "openPart" : "closedPart"),
                position: new Vector2(x: 130, y: 68));
        parent.GetNode(path: "Stash").SetMeta(name: "stash_identity",
                value: BuildingJson.Text(value: stash, name: "id"));
        parent.GetNode(path: "Stash").SetMeta(name: "concurrent_viewers", value: opened ? 2 : 0);
        var marker = new Label
        {
            Name = "StashMarker",
            Text = BuildingJson.Text(value: stash, name: "marker"),
            Position = new Vector2(x: 124, y: 88),
            Modulate = sample.GetProperty(propertyName: "stashSelected")
                    .GetBoolean() ? new Color(r: 1, g: 0.8f, b: 0.3f) : Colors.White
        };
        parent.AddChild(node: marker);
        var seats = new Node2D { Name = "Seats" };
        parent.AddChild(node: seats);
        foreach (JsonElement seat in _access.GetProperty(propertyName: "layouts")[tier - 1]
                .GetProperty(propertyName: "seats").EnumerateArray())
        {
            var socket = new Marker2D
            {
                Name = BuildingJson.Text(value: seat, name: "id"),
                Position = _panel.Position(value: seat)
                        + new Vector2(x: 80, y: 0)
            };
            seats.AddChild(node: socket);
            socket.SetMeta(name: "occupied", value: false);
            AddSeatMark(parent: socket);
        }

        var overflow = new Marker2D { Name = "Overflow", Position = new Vector2(x: 80, y: 126) };
        parent.AddChild(node: overflow);
        AddSprite(parent: parent, name: "Flame", key: "flame-0", position: new Vector2(x: 73, y: 65));
    }

    private void AddGuards(Node2D parent, JsonElement definition)
    {
        _gateway.RequireThread();
        foreach (JsonElement socket in definition.GetProperty(propertyName: "attachments").EnumerateArray())
        {
            var attachment = new Node2D
            {
                Name = BuildingJson.Text(value: socket, name: "id"),
                Position = _panel.Position(value: socket)
            };
            parent.AddChild(node: attachment);
            attachment.SetMeta(name: "health_identity", value: _identity);
            attachment.SetMeta(name: "independent_repair", value: false);
            attachment.SetMeta(name: "independent_destruction", value: false);
            attachment.SetMeta(name: "loot_count", value: 0);
            attachment.SetMeta(name: "guard_count", value: 1);
            AddSprite(parent: attachment, name: "Platform", key: "tower", position: Vector2.Zero);
            AddSprite(parent: attachment, name: "Guard", key: "guard-shoot-0", position: new Vector2(x: 22, y: 0));
            AddSprite(parent: attachment, name: "Arrow", key: "arrow", position: new Vector2(x: 34, y: -14));
        }
    }

    private void AddSeatMark(Node parent)
    {
        _gateway.RequireThread();
        var mark = new Line2D
        {
            Name = "EmptyPlace",
            Width = 1,
            Points = [new Vector2(x: -2, y: 0), new Vector2(x: 2, y: 0)],
            DefaultColor = new Color(r: 0.65f, g: 0.5f, b: 0.3f)
        };
        parent.AddChild(node: mark);
    }

    private void ShowStatus(int tier, JsonElement sample, JsonElement definition)
    {
        _gateway.RequireThread();
        double ratio = _state.Defeated ? 0 : sample.GetProperty(propertyName: "hpRatio").GetDouble();
        string hp = (definition.GetProperty(propertyName: "health").GetInt32() * ratio).ToString(
                format: "0", provider: CultureInfo.InvariantCulture);
        string work = BuildingJson.Text(value: sample, name: "work");
        int price = work is "upgrade"
                ? _assemblies.GetProperty(propertyName: "tierDefinitions")[_state.CompletedTier - 1]
                        .GetProperty(propertyName: "upgradePrice").GetInt32() : definition.GetProperty(
                                propertyName: "repairPrice").GetInt32();
        _root.GetNode<Label>(path: "Status").Text = "Inspection sample · Main " + tier.ToString(
                provider: CultureInfo.InvariantCulture) + " · " + BuildingJson.Text(value: sample,
                        name: "label") + " · HP " + hp
                + "/" + definition.GetProperty(propertyName: "health").GetInt32().ToString(
                        provider: CultureInfo.InvariantCulture) + " · " + work + " price " + price.ToString(
                                provider: CultureInfo.InvariantCulture)
                + " · paid progress " + _state.Progress.ToString(
                        format: "P0", provider: CultureInfo.InvariantCulture)
                + " · seats " + (_state.Defeated ? 0 : BuildingPreview.FunctionalCapacity(
                        completedTier: _state.CompletedTier,
                        requestedTier: _state.RequestedTier, progress: _state.Progress)).ToString(
                                provider: CultureInfo.InvariantCulture)
                + " · guards " + (_state.Defeated ? 0 : BuildingPreview.FunctionalGuards(
                        completedTier: _state.CompletedTier,
                        requestedTier: _state.RequestedTier, progress: _state.Progress)).ToString(
                                provider: CultureInfo.InvariantCulture)
                + " · appearance pending04-32; full-hub adoption04-23";
    }

    private void AddSprite(Node parent, string name, string key, Vector2 position)
    {
        _gateway.RequireThread();
        var sprite = new Sprite2D
        {
            Name = name,
            Centered = false,
            Position = position,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        };
        SetTexture(sprite: sprite, key: key);
        parent.AddChild(node: sprite);
    }

    private void SetTexture(Sprite2D sprite, string key)
    {
        _gateway.RequireThread();
        foreach (JsonElement part in _art.GetProperty(propertyName: "parts").EnumerateArray())
        {
            if (!StringComparer.Ordinal.Equals(x: BuildingJson.Text(value: part, name: "key"), y: key))
            {
                continue;
            }

            JsonElement rect = part.GetProperty(propertyName: "atlasRect");
            int x = rect[0].GetInt32();
            int y = rect[1].GetInt32();
            int width = rect[2].GetInt32();
            int height = rect[3].GetInt32();
            if (x < 0 || y < 0 || width <= 0 || height <= 0 || x + width > 1024 || y + height > 512)
            {
                throw new InvalidDataException(message: "BUILDING_ATLAS_BOUNDS");
            }

            _state.Textures.Show(sprite: sprite, texture: new AtlasTexture
            {
                Atlas = _state.Atlas,
                Region = new Rect2(x: x, y: y,
                        width: width, height: height),
                FilterClip = true
            });
            sprite.SetMeta(name: "part_key", value: key);
            return;
        }

        throw new InvalidDataException(message: "BUILDING_PART_MISSING " + key);
    }
}
