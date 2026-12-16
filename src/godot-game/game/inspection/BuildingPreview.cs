using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Building;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Projects detached main-building sample state into reusable inspection resources.</summary>
internal sealed class BuildingPreview
{
    internal BuildingPreview(Node2D root, MainThreadGateway gateway, JsonElement art, JsonElement assemblies,
            JsonElement access, string identity)
    {
        _root = root;
        _gateway = gateway;
        _art = art;
        _assemblies = assemblies;
        _access = access;
        _identity = identity;
        _state = new BuildingState();
        _checks = new BuildingChecks(art: art, assemblies: assemblies, access: access, identity: identity);
        _panel = new BuildingPanel(gateway: gateway, root: root, state: _state, selectSample: SelectSample);
        _defenseScene = new BuildingDefense(gateway: gateway, root: root, state: _state, panel: _panel, art: art,
                assemblies: assemblies, access: access, identity: identity);
    }

    internal BuildingPreview(Node2D root, MainThreadGateway gateway, JsonElement art, JsonElement assemblies,
            JsonElement guards, string identity, Func<string, byte[]?> read)
            : this(root: root, gateway: gateway, art: art, assemblies: assemblies, access: guards, identity: identity)
    {
        _state.Defense = true;
        _checks.ValidateDefenseDefinitions();
        BuildingChecks.ValidateDefenseMedia(read: read, atlas: _art.GetProperty(propertyName: "atlas"),
                expected: "assets/buildings/defenses.png", width: 1024, height: 512);
        BuildingChecks.ValidateDefenseMedia(read: read, atlas: _access.GetProperty(propertyName: "atlas"),
                expected: "assets/characters/structural-guard.png", width: 256, height: 64);
    }

    internal static JsonElement ReadDefinition(string text, string expectedId)
    {
        if (text.Length is 0 or > 1048576 || text[0] == '\ufeff')
        {
            throw new InvalidDataException(message: "BUILDING_DEFINITION_SIZE");
        }

        using var document = JsonDocument.Parse(json: text, options: new JsonDocumentOptions { MaxDepth = 32 });
        JsonElement root = document.RootElement;
        BuildingJson.ValidateValue(value: root);
        if (root.GetProperty(propertyName: "schemaVersion").GetInt32() != 1
                || root.GetProperty(propertyName: "version").GetInt32() != 1
                || !StringComparer.Ordinal.Equals(x: root.GetProperty(propertyName: "id").GetString(), y: expectedId))
        {
            throw new InvalidDataException(message: "BUILDING_DEFINITION_ID");
        }

        return root.Clone();
    }

    internal static int FunctionalTier(int completedTier, int requestedTier, double progress)
    {
        if (completedTier is < 1 or > 3 || requestedTier < completedTier || requestedTier > Math.Min(
                val1: 3, val2: completedTier + 1) || !double.IsFinite(d: progress) || progress is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(progress));
        }

        return progress == 1 ? requestedTier : completedTier;
    }

    internal static int FunctionalCapacity(int completedTier, int requestedTier, double progress)
    {
        return FunctionalTier(completedTier: completedTier, requestedTier: requestedTier, progress: progress)
                switch
        { 1 => 8, 2 => 12, _ => 16 };
    }

    internal static int FunctionalGuards(int completedTier, int requestedTier, double progress)
    {
        return FunctionalTier(completedTier: completedTier, requestedTier: requestedTier, progress: progress) == 3
                ? 2 : 0;
    }

    internal void Attach()
    {
        _gateway.RequireThread();
        if (_state.Defense)
        {
            _defenseScene.AttachDefense();
            return;
        }

        _checks.ValidateDefinitions();
        if (_state.Attached)
        {
            throw new InvalidOperationException(message: "BUILDING_ALREADY_ATTACHED");
        }

        _state.Atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                path: "res://assets/buildings/main-tiers.png"))
                ?? throw new InvalidDataException(message: "BUILDING_ATLAS_MISSING");
        _root.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        var controls = new HBoxContainer { Name = "Controls" };
        _root.AddChild(node: controls);
        _panel.AddSelector(parent: controls, name: "Tier",
                labels: ["Main 1: fire/boxes", "Main 2: wood", "Main 3: metal"]);
        var labels = new List<string>();
        foreach (JsonElement sample in _assemblies.GetProperty(propertyName: "samples").EnumerateArray())
        {
            labels.Add(item: BuildingJson.Text(value: sample, name: "label"));
        }

        _panel.AddSelector(parent: controls, name: "Sample", labels: labels);
        _panel.AddSelector(parent: controls, name: "Zoom", labels: ["1x", "2x", "4x", "8x"]);
        _panel.AddSelector(parent: controls, name: "Light", labels: ["Day", "Night"]);
        _root.GetNode<OptionButton>(path: "Controls/Tier").ItemSelected += _panel.TierSelected;
        _root.GetNode<OptionButton>(path: "Controls/Sample").ItemSelected += _panel.SampleSelected;
        _root.GetNode<OptionButton>(path: "Controls/Zoom").ItemSelected += _panel.ZoomSelected;
        _root.GetNode<OptionButton>(path: "Controls/Light").ItemSelected += _panel.LightSelected;
        var status = new Label
        {
            Name = "Status",
            Position = new Vector2(x: 0, y: 52),
            Size = new Vector2(x: 740, y: 64),
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _root.AddChild(node: status);
        _panel.AddSurface();
        _state.Attached = true;
        SelectSample(index: 0);
    }

    internal void SelectSample(int index)
    {
        _gateway.RequireThread();
        RequireAttached();
        if (_state.Defense)
        {
            _defenseScene.SelectDefenseSample(index: index);
            return;
        }

        JsonElement samples = _assemblies.GetProperty(propertyName: "samples");
        ArgumentOutOfRangeException.ThrowIfNegative(value: index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value: index, other: samples.GetArrayLength());
        _state.Sample = index;
        _root.GetNode<OptionButton>(path: "Controls/Sample").Select(idx: index);
        JsonElement sample = samples[index];
        string work = BuildingJson.Text(value: sample, name: "work");
        bool defeated = BuildingJson.Text(value: sample, name: "visual") is "defeated";
        if (defeated && !_state.Defeated && !sample.GetProperty(propertyName: "quiet").GetBoolean())
        {
            _state.DestructionEvents++;
        }

        _state.Defeated = defeated;
        _state.Progress = sample.GetProperty(propertyName: "progress").GetDouble();
        _state.RequestedTier = work is "upgrade" ? Math.Min(val1: 3,
                val2: _state.CompletedTier + 1) : _state.CompletedTier;
        _state.Clock = 0;
        Project();
    }

    internal void Restore(int completedTier, int requestedTier, double progress, bool defeated)
    {
        _gateway.RequireThread();
        RequireAttached();
        _ = FunctionalTier(completedTier: completedTier, requestedTier: requestedTier, progress: progress);
        if (_state.Defense)
        {
            _defenseScene.RestoreDefense(completedTier: completedTier, requestedTier: requestedTier, progress: progress,
                    defeated: defeated);
            return;
        }

        _state.CompletedTier = completedTier;
        _state.RequestedTier = requestedTier;
        _state.Progress = progress;
        _state.Defeated = defeated;
        _state.Sample = defeated ? 8 : requestedTier > completedTier && progress < 1 ? 9 : 0;
        _root.GetNode<OptionButton>(path: "Controls/Tier").Select(idx: completedTier - 1);
        _root.GetNode<OptionButton>(path: "Controls/Sample").Select(idx: _state.Sample);
        _state.Clock = 0;
        Project();
    }

    internal void Tick(double delta)
    {
        _gateway.RequireThread();
        RequireAttached();
        if (!double.IsFinite(d: delta) || delta is < 0 or > 60)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(delta));
        }

        _state.Clock = _state.Defense ? _state.Clock + delta : (_state.Clock + delta) % 1400;
        if (_state.Defense)
        {
            _defenseScene.AnimateDefense();
            return;
        }

        Animate();
    }

    internal void Detach()
    {
        _gateway.RequireThread();
        if (!_state.Attached)
        {
            return;
        }

        _state.Attached = false;
        _root.GetNode<OptionButton>(path: "Controls/Tier").ItemSelected -= _panel.TierSelected;
        _root.GetNode<OptionButton>(path: "Controls/Sample").ItemSelected -= _panel.SampleSelected;
        _root.GetNode<OptionButton>(path: "Controls/Zoom").ItemSelected -= _panel.ZoomSelected;
        _root.GetNode<OptionButton>(path: "Controls/Light").ItemSelected -= _panel.LightSelected;
        foreach (Node node in _root.GetChildren())
        {
            _root.RemoveChild(node: node);
            node.QueueFree();
        }

        _state.Atlas = null;
        _state.GuardAtlas = null;
    }

    internal void AimGuard(int index, float targetX, float targetY, bool firing)
    {
        _gateway.RequireThread();
        RequireAttached();
        if (!_state.Defense || !_state.DefenseTower || index < 0
                || index >= _root.GetMeta(name: "guard_count").AsInt32()
                || !float.IsFinite(f: targetX)
                || !float.IsFinite(f: targetY) || Math.Abs(value: targetX) > 4096
                || Math.Abs(value: targetY) > 4096 || Math.Abs(value: targetX) + Math.Abs(value: targetY) < 0.001f)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(index));
        }

        _state.AimX[index] = targetX;
        _state.AimY[index] = targetY;
        _state.Firing[index] = firing;
        if (!firing)
        {
            _state.ReleasedAt[index] = -100;
        }

        _defenseScene.AnimateDefense();
    }

    internal void ResetDefense()
    {
        _gateway.RequireThread();
        RequireAttached();
        if (!_state.Defense)
        {
            throw new InvalidOperationException(message: "DEFENSE_OWNER_REQUIRED");
        }

        for (int index = 0; index < 3; index++)
        {
            _state.AimX[index] = index % 2 == 0 ? 1 : -1;
            _state.AimY[index] = 0;
            _state.Firing[index] = true;
            _state.GuardEvents[index] = 0;
            _state.ReleasedAt[index] = -100;
        }

        _state.DestructionEvents = 0;
        _root.GetNode<OptionButton>(path: "Controls/Tier").Select(
                idx: (_state.DefenseTower ? 3 : 0) + _state.CompletedTier - 1);
        SelectSample(index: 8);
    }

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _art;
    private readonly JsonElement _assemblies;
    private readonly JsonElement _access;
    private readonly string _identity;
    private readonly BuildingState _state;
    private readonly BuildingChecks _checks;
    private readonly BuildingPanel _panel;
    private readonly BuildingDefense _defenseScene;

    private void RequireAttached()
    {
        if (!_state.Attached)
        {
            throw new InvalidOperationException(message: "BUILDING_DETACHED");
        }
    }

    private void Project()
    {
        _gateway.RequireThread();
        Node2D art = _root.GetNode<Node2D>(path: "ArtScroll/Content/Art");
        foreach (Node node in art.GetChildren())
        {
            art.RemoveChild(node: node);
            node.QueueFree();
        }

        int tier = FunctionalTier(completedTier: _state.CompletedTier, requestedTier: _state.RequestedTier,
                progress: _state.Progress);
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

    private void Animate()
    {
        _gateway.RequireThread();
        if (_state.Defeated)
        {
            return;
        }

        Node2D art = _root.GetNode<Node2D>(path: "ArtScroll/Content/Art");
        int tier = FunctionalTier(completedTier: _state.CompletedTier, requestedTier: _state.RequestedTier,
                progress: _state.Progress);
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
                + " · seats " + (_state.Defeated ? 0 : FunctionalCapacity(completedTier: _state.CompletedTier,
                        requestedTier: _state.RequestedTier, progress: _state.Progress)).ToString(
                                provider: CultureInfo.InvariantCulture)
                + " · guards " + (_state.Defeated ? 0 : FunctionalGuards(completedTier: _state.CompletedTier,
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

            sprite.Texture = new AtlasTexture
            {
                Atlas = _state.Atlas,
                Region = new Rect2(x: x, y: y,
                        width: width, height: height),
                FilterClip = true
            };
            sprite.SetMeta(name: "part_key", value: key);
            return;
        }

        throw new InvalidDataException(message: "BUILDING_PART_MISSING " + key);
    }
}
