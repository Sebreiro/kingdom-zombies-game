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
        _checks = new BuildingChecks(art: art, assemblies: assemblies, access: access, identity: identity);
    }

    internal BuildingPreview(Node2D root, MainThreadGateway gateway, JsonElement art, JsonElement assemblies,
            JsonElement guards, string identity, Func<string, byte[]?> read)
            : this(root: root, gateway: gateway, art: art, assemblies: assemblies, access: guards, identity: identity)
    {
        _defense = true;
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
        if (_defense)
        {
            AttachDefense();
            return;
        }

        _checks.ValidateDefinitions();
        if (_attached)
        {
            throw new InvalidOperationException(message: "BUILDING_ALREADY_ATTACHED");
        }

        _atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                path: "res://assets/buildings/main-tiers.png"))
                ?? throw new InvalidDataException(message: "BUILDING_ATLAS_MISSING");
        _root.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        var controls = new HBoxContainer { Name = "Controls" };
        _root.AddChild(node: controls);
        AddSelector(parent: controls, name: "Tier", labels: ["Main 1: fire/boxes", "Main 2: wood", "Main 3: metal"]);
        var labels = new List<string>();
        foreach (JsonElement sample in _assemblies.GetProperty(propertyName: "samples").EnumerateArray())
        {
            labels.Add(item: BuildingJson.Text(value: sample, name: "label"));
        }

        AddSelector(parent: controls, name: "Sample", labels: labels);
        AddSelector(parent: controls, name: "Zoom", labels: ["1x", "2x", "4x", "8x"]);
        AddSelector(parent: controls, name: "Light", labels: ["Day", "Night"]);
        _root.GetNode<OptionButton>(path: "Controls/Tier").ItemSelected += TierSelected;
        _root.GetNode<OptionButton>(path: "Controls/Sample").ItemSelected += SampleSelected;
        _root.GetNode<OptionButton>(path: "Controls/Zoom").ItemSelected += ZoomSelected;
        _root.GetNode<OptionButton>(path: "Controls/Light").ItemSelected += LightSelected;
        var status = new Label
        {
            Name = "Status",
            Position = new Vector2(x: 0, y: 52),
            Size = new Vector2(x: 740, y: 64),
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        _root.AddChild(node: status);
        AddSurface();
        _attached = true;
        SelectSample(index: 0);
    }

    internal void SelectSample(int index)
    {
        _gateway.RequireThread();
        RequireAttached();
        if (_defense)
        {
            SelectDefenseSample(index: index);
            return;
        }

        JsonElement samples = _assemblies.GetProperty(propertyName: "samples");
        ArgumentOutOfRangeException.ThrowIfNegative(value: index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value: index, other: samples.GetArrayLength());
        _sample = index;
        _root.GetNode<OptionButton>(path: "Controls/Sample").Select(idx: index);
        JsonElement sample = samples[index];
        string work = BuildingJson.Text(value: sample, name: "work");
        bool defeated = BuildingJson.Text(value: sample, name: "visual") is "defeated";
        if (defeated && !_defeated && !sample.GetProperty(propertyName: "quiet").GetBoolean())
        {
            _destructionEvents++;
        }

        _defeated = defeated;
        _progress = sample.GetProperty(propertyName: "progress").GetDouble();
        _requestedTier = work is "upgrade" ? Math.Min(val1: 3, val2: _completedTier + 1) : _completedTier;
        _clock = 0;
        Project();
    }

    internal void Restore(int completedTier, int requestedTier, double progress, bool defeated)
    {
        _gateway.RequireThread();
        RequireAttached();
        _ = FunctionalTier(completedTier: completedTier, requestedTier: requestedTier, progress: progress);
        if (_defense)
        {
            RestoreDefense(completedTier: completedTier, requestedTier: requestedTier, progress: progress,
                    defeated: defeated);
            return;
        }

        _completedTier = completedTier;
        _requestedTier = requestedTier;
        _progress = progress;
        _defeated = defeated;
        _sample = defeated ? 8 : requestedTier > completedTier && progress < 1 ? 9 : 0;
        _root.GetNode<OptionButton>(path: "Controls/Tier").Select(idx: completedTier - 1);
        _root.GetNode<OptionButton>(path: "Controls/Sample").Select(idx: _sample);
        _clock = 0;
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

        _clock = _defense ? _clock + delta : (_clock + delta) % 1400;
        Animate();
    }

    internal void Detach()
    {
        _gateway.RequireThread();
        if (!_attached)
        {
            return;
        }

        _attached = false;
        _root.GetNode<OptionButton>(path: "Controls/Tier").ItemSelected -= TierSelected;
        _root.GetNode<OptionButton>(path: "Controls/Sample").ItemSelected -= SampleSelected;
        _root.GetNode<OptionButton>(path: "Controls/Zoom").ItemSelected -= ZoomSelected;
        _root.GetNode<OptionButton>(path: "Controls/Light").ItemSelected -= LightSelected;
        foreach (Node node in _root.GetChildren())
        {
            _root.RemoveChild(node: node);
            node.QueueFree();
        }

        _atlas = null;
        _guardAtlas = null;
    }

    internal void AimGuard(int index, float targetX, float targetY, bool firing)
    {
        _gateway.RequireThread();
        RequireAttached();
        if (!_defense || !_defenseTower || index < 0 || index >= _root.GetMeta(name: "guard_count").AsInt32()
                || !float.IsFinite(f: targetX)
                || !float.IsFinite(f: targetY) || Math.Abs(value: targetX) > 4096
                || Math.Abs(value: targetY) > 4096 || Math.Abs(value: targetX) + Math.Abs(value: targetY) < 0.001f)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(index));
        }

        _aimX[index] = targetX;
        _aimY[index] = targetY;
        _firing[index] = firing;
        if (!firing)
        {
            _releasedAt[index] = -100;
        }

        Animate();
    }

    internal void ResetDefense()
    {
        _gateway.RequireThread();
        RequireAttached();
        if (!_defense)
        {
            throw new InvalidOperationException(message: "DEFENSE_OWNER_REQUIRED");
        }

        for (int index = 0; index < 3; index++)
        {
            _aimX[index] = index % 2 == 0 ? 1 : -1;
            _aimY[index] = 0;
            _firing[index] = true;
            _guardEvents[index] = 0;
            _releasedAt[index] = -100;
        }

        _destructionEvents = 0;
        _root.GetNode<OptionButton>(path: "Controls/Tier").Select(idx: (_defenseTower ? 3 : 0) + _completedTier - 1);
        SelectSample(index: 8);
    }

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _art;
    private readonly JsonElement _assemblies;
    private readonly JsonElement _access;
    private readonly string _identity;
    private readonly BuildingChecks _checks;
    private Texture2D? _atlas;
    private bool _attached;
    private int _completedTier = 1;
    private int _requestedTier = 1;
    private int _sample;
    private int _destructionEvents;
    private double _progress;
    private double _clock;
    private bool _defeated;
    private readonly bool _defense;
    private Texture2D? _guardAtlas;
    private bool _defenseTower;
    private readonly float[] _aimX = [1, -1, 1];
    private readonly float[] _aimY = [0, 0, 0];
    private readonly bool[] _firing = [true, true, true];
    private readonly long[] _lastCycle = [0, 0, 0];
    private readonly long[] _guardEvents = [0, 0, 0];
    private readonly double[] _releasedAt = [-100, -100, -100];
    private readonly float[] _flightX = [0, 0, 0];
    private readonly float[] _flightY = [0, 0, 0];
    private readonly float[] _originX = [0, 0, 0];
    private readonly float[] _originY = [0, 0, 0];

    private void RequireAttached()
    {
        if (!_attached)
        {
            throw new InvalidOperationException(message: "BUILDING_DETACHED");
        }
    }

    private void AddSelector(Node parent, string name, IEnumerable<string> labels)
    {
        _gateway.RequireThread();
        var selector = new OptionButton { Name = name, CustomMinimumSize = new Vector2(x: 0, y: 48) };
        foreach (string label in labels)
        {
            selector.AddItem(label: label);
        }

        parent.AddChild(node: selector);
    }

    private void AddSurface()
    {
        _gateway.RequireThread();
        var scroll = new ScrollContainer
        {
            Name = "ArtScroll",
            Position = new Vector2(x: 0, y: 124),
            Size = new Vector2(x: 740, y: 300),
            ClipContents = true,
            FollowFocus = true
        };
        _root.AddChild(node: scroll);
        var content = new Control { Name = "Content", CustomMinimumSize = new Vector2(x: 280, y: 160) };
        scroll.AddChild(node: content);
        var art = new Node2D { Name = "Art", Position = new Vector2(x: 50, y: 20) };
        content.AddChild(node: art);
    }

    private void TierSelected(long index)
    {
        _gateway.RequireThread();
        if (_defense)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value: index, other: 0);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value: index, other: 5);
            _defenseTower = index >= 3;
            _completedTier = (int)index % 3 + 1;
            SelectSample(index: _sample);
            return;
        }

        if (index is < 0 or > 2)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(index));
        }

        _completedTier = (int)index + 1;
        SelectSample(index: _sample);
    }

    private void SampleSelected(long index)
    {
        _gateway.RequireThread();
        SelectSample(index: checked((int)index));
    }

    private void ZoomSelected(long index)
    {
        _gateway.RequireThread();
        if (index is < 0 or > 3)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(index));
        }

        int zoom = 1 << (int)index;
        _root.GetNode<Node2D>(path: "ArtScroll/Content/Art").Scale = new Vector2(x: zoom, y: zoom);
        _root.GetNode<Node2D>(path: "ArtScroll/Content/Art").Position = new Vector2(x: 50 * zoom, y: 20 * zoom);
        _root.GetNode<Control>(path: "ArtScroll/Content").CustomMinimumSize = new Vector2(x: 280 * zoom, y: 160 * zoom);
    }

    private void LightSelected(long index)
    {
        _gateway.RequireThread();
        if (index is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(index));
        }

        _root.GetNode<Node2D>(path: "ArtScroll/Content/Art").Modulate = index == 0 ? Colors.White
                : new Color(r: 0.55f, g: 0.65f, b: 0.82f);
    }

    private void Project()
    {
        _gateway.RequireThread();
        if (_defense)
        {
            ProjectDefense();
            return;
        }

        Node2D art = _root.GetNode<Node2D>(path: "ArtScroll/Content/Art");
        foreach (Node node in art.GetChildren())
        {
            art.RemoveChild(node: node);
            node.QueueFree();
        }

        int tier = FunctionalTier(completedTier: _completedTier, requestedTier: _requestedTier, progress: _progress);
        JsonElement sample = _assemblies.GetProperty(propertyName: "samples")[_sample];
        JsonElement definition = _assemblies.GetProperty(propertyName: "tierDefinitions")[tier - 1];
        string visual = _defeated ? "defeated" : BuildingJson.Text(value: sample, name: "visual");
        AddSprite(parent: art, name: "Main", key: "tier-" + tier.ToString(provider: CultureInfo.InvariantCulture)
                + "-" + visual, position: Vector2.Zero);
        _root.SetMeta(name: "functional_tier", value: tier);
        _root.SetMeta(name: "health_identity", value: _identity);
        _root.SetMeta(name: "destruction_events", value: _destructionEvents);
        _root.SetMeta(name: "sample_only", value: true);
        if (!_defeated)
        {
            AddAccess(parent: art, tier: tier, sample: sample);
            AddGuards(parent: art, definition: definition);
            if (_progress < 1 && BuildingJson.Text(value: sample, name: "work") is not "none")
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
                Position = Position(value: seat)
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
                Position = Position(value: socket)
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
        if (_defense)
        {
            AnimateDefense();
            return;
        }

        if (_defeated)
        {
            return;
        }

        Node2D art = _root.GetNode<Node2D>(path: "ArtScroll/Content/Art");
        int tier = FunctionalTier(completedTier: _completedTier, requestedTier: _requestedTier, progress: _progress);
        JsonElement guard = _assemblies.GetProperty(propertyName: "guard");
        double interval = guard.GetProperty(propertyName: "attackProfile").GetProperty(
                propertyName: "intervalSeconds").GetDouble();
        foreach (JsonElement socket in _assemblies.GetProperty(propertyName: "tierDefinitions")[tier - 1]
                .GetProperty(propertyName: "attachments").EnumerateArray())
        {
            double time = (_clock + socket.GetProperty(propertyName: "phase").GetDouble()) % interval;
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

        int flame = (int)(_clock * 8) % 8;
        SetTexture(sprite: art.GetNode<Sprite2D>(path: "Flame"), key: "flame-" + flame.ToString(
                provider: CultureInfo.InvariantCulture));
    }

    private void ShowStatus(int tier, JsonElement sample, JsonElement definition)
    {
        _gateway.RequireThread();
        double ratio = _defeated ? 0 : sample.GetProperty(propertyName: "hpRatio").GetDouble();
        string hp = (definition.GetProperty(propertyName: "health").GetInt32() * ratio).ToString(
                format: "0", provider: CultureInfo.InvariantCulture);
        string work = BuildingJson.Text(value: sample, name: "work");
        int price = work is "upgrade" ? _assemblies.GetProperty(propertyName: "tierDefinitions")[_completedTier - 1]
                .GetProperty(propertyName: "upgradePrice").GetInt32() : definition.GetProperty(
                        propertyName: "repairPrice").GetInt32();
        _root.GetNode<Label>(path: "Status").Text = "Inspection sample · Main " + tier.ToString(
                provider: CultureInfo.InvariantCulture) + " · " + BuildingJson.Text(value: sample,
                        name: "label") + " · HP " + hp
                + "/" + definition.GetProperty(propertyName: "health").GetInt32().ToString(
                        provider: CultureInfo.InvariantCulture) + " · " + work + " price " + price.ToString(
                                provider: CultureInfo.InvariantCulture) + " · paid progress " + _progress.ToString(
                                        format: "P0", provider: CultureInfo.InvariantCulture)
                + " · seats " + (_defeated ? 0 : FunctionalCapacity(completedTier: _completedTier,
                        requestedTier: _requestedTier, progress: _progress)).ToString(
                                provider: CultureInfo.InvariantCulture)
                + " · guards " + (_defeated ? 0 : FunctionalGuards(completedTier: _completedTier,
                        requestedTier: _requestedTier, progress: _progress)).ToString(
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
                Atlas = _atlas,
                Region = new Rect2(x: x, y: y,
                        width: width, height: height),
                FilterClip = true
            };
            sprite.SetMeta(name: "part_key", value: key);
            return;
        }

        throw new InvalidDataException(message: "BUILDING_PART_MISSING " + key);
    }

    private void AttachDefense()
    {
        _gateway.RequireThread();
        if (_attached)
        {
            throw new InvalidOperationException(message: "BUILDING_ALREADY_ATTACHED");
        }

        _atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                path: "res://assets/buildings/defenses.png"))
                ?? throw new InvalidDataException(message: "DEFENSE_ATLAS_MISSING");
        _guardAtlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                path: "res://assets/characters/structural-guard.png"))
                ?? throw new InvalidDataException(message: "DEFENSE_GUARD_ATLAS_MISSING");
        BuildingJson.RequireDefense(valid: _atlas.GetWidth() == 1024 && _atlas.GetHeight() == 512
                && _guardAtlas.GetWidth() == 256 && _guardAtlas.GetHeight() == 64, diagnostic: "IMPORTED_MEDIA_SIZE");
        _root.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        var controls = new HBoxContainer { Name = "Controls" };
        _root.AddChild(node: controls);
        AddSelector(parent: controls, name: "Tier", labels: ["Wall 1: wood", "Wall 2: reinforced wood",
            "Wall 3: metal", "Tower 1: one guard", "Tower 2: two guards", "Tower 3: three guards"]);
        var labels = new List<string>();
        foreach (JsonElement sample in _assemblies.GetProperty(propertyName: "samples").EnumerateArray())
        {
            labels.Add(item: BuildingJson.Text(value: sample, name: "label"));
        }

        AddSelector(parent: controls, name: "Sample", labels: labels);
        AddSelector(parent: controls, name: "Zoom", labels: ["1x", "2x", "4x", "8x"]);
        AddSelector(parent: controls, name: "Light", labels: ["Day", "Night"]);
        _root.GetNode<OptionButton>(path: "Controls/Tier").ItemSelected += TierSelected;
        _root.GetNode<OptionButton>(path: "Controls/Sample").ItemSelected += SampleSelected;
        _root.GetNode<OptionButton>(path: "Controls/Zoom").ItemSelected += ZoomSelected;
        _root.GetNode<OptionButton>(path: "Controls/Light").ItemSelected += LightSelected;
        _root.AddChild(node: new Label
        {
            Name = "Status",
            Position = new Vector2(x: 0, y: 52),
            Size = new Vector2(x: 740, y: 64),
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        });
        AddSurface();
        _attached = true;
        SelectSample(index: 8);
    }

    private void SelectDefenseSample(int index)
    {
        _gateway.RequireThread();
        JsonElement samples = _assemblies.GetProperty(propertyName: "samples");
        ArgumentOutOfRangeException.ThrowIfNegative(value: index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value: index, other: samples.GetArrayLength());
        JsonElement sample = samples[index];
        bool defeated = sample.GetProperty(propertyName: "defeated").GetBoolean();
        if (defeated && !_defeated && !sample.GetProperty(propertyName: "quiet").GetBoolean())
        {
            _destructionEvents++;
        }

        _sample = index;
        _defeated = defeated;
        _progress = sample.GetProperty(propertyName: "progress").GetDouble();
        _requestedTier = BuildingJson.Text(value: sample, name: "work") is "upgrade" ? Math.Min(val1: 3,
                val2: _completedTier + 1) : _completedTier;
        _root.GetNode<OptionButton>(path: "Controls/Sample").Select(idx: index);
        _clock = 0;
        Project();
    }

    private void RestoreDefense(int completedTier, int requestedTier, double progress, bool defeated)
    {
        _gateway.RequireThread();
        _completedTier = completedTier;
        _requestedTier = requestedTier;
        _progress = progress;
        _defeated = defeated;
        _sample = defeated ? 20 : requestedTier > completedTier && progress < 1 ? 21 : 8;
        _root.GetNode<OptionButton>(path: "Controls/Tier").Select(idx: (_defenseTower ? 3 : 0) + completedTier - 1);
        _root.GetNode<OptionButton>(path: "Controls/Sample").Select(idx: _sample);
        _clock = 0;
        Project();
    }

    private void ProjectDefense()
    {
        _gateway.RequireThread();
        Node2D art = _root.GetNode<Node2D>(path: "ArtScroll/Content/Art");
        foreach (Node node in art.GetChildren())
        {
            art.RemoveChild(node: node);
            node.QueueFree();
        }

        JsonElement sample = _assemblies.GetProperty(propertyName: "samples")[_sample];
        int tier = _defeated ? _completedTier : FunctionalTier(completedTier: _completedTier,
                requestedTier: _requestedTier, progress: _progress);
        JsonElement definition = _assemblies.GetProperty(propertyName: "tierDefinitions")[(_defenseTower ? 3 : 0)
                + tier - 1];
        string key = BuildingJson.Text(value: definition, name: "id");
        bool site = sample.GetProperty(propertyName: "site").GetBoolean();
        bool frame = sample.GetProperty(propertyName: "newConstruction").GetBoolean() && _progress < 1;
        bool functional = !site && !frame && !_defeated;
        string visual = _defeated ? "ruin" : BuildingJson.Text(value: sample, name: "visual");
        string part = site ? BuildingJson.Text(value: definition, name: "sitePart") : frame
                ? key + (_sample == 7 ? "-frame-damaged" : "-frame") : key + (visual is "intact" ? "" : "-" + visual);
        AddDefenseSprite(parent: art, name: "Structure", key: part, guard: false);
        ProjectDefenseMetadata(tier: tier, functional: functional, frame: frame, site: site);
        AddDefenseGeometry(parent: art, definition: definition, functional: functional);
        if (functional)
        {
            AddDefenseGuards(parent: art, definition: definition);
            if (_progress < 1 && BuildingJson.Text(value: sample, name: "work") is not "none")
            {
                AddDefenseSprite(parent: art, name: "PaidWork", key: key + "-frame", guard: false);
            }
        }

        ShowDefenseStatus(tier: tier, definition: definition, sample: sample);
        Animate();
    }

    private void ProjectDefenseMetadata(int tier, bool functional, bool frame, bool site)
    {
        _gateway.RequireThread();
        _root.SetMeta(name: "functional_tier", value: functional ? tier : 0);
        _root.SetMeta(name: "previous_completed_tier", value: site || frame && _sample != 18 ? 0
                : functional && _progress == 1 ? tier : _completedTier);
        _root.SetMeta(name: "guard_count", value: functional && _defenseTower ? tier : 0);
        _root.SetMeta(name: "faction_blocker_active", value: functional && !_defenseTower);
        _root.SetMeta(name: "destruction_events", value: _destructionEvents);
        _root.SetMeta(name: "health_identity", value: _identity);
        _root.SetMeta(name: "corpse_count", value: 0);
        _root.SetMeta(name: "loot_count", value: 0);
        _root.SetMeta(name: "inventory_count", value: 0);
        _root.SetMeta(name: "population_use", value: 0);
        _root.SetMeta(name: "sample_only", value: true);
        for (int index = 0; index < 3; index++)
        {
            _lastCycle[index] = (long)Math.Floor(d: (index * 0.45 - 0.25) / 1.4);
            _releasedAt[index] = -100;
        }
    }

    private void AddDefenseGeometry(Node2D parent, JsonElement definition, bool functional)
    {
        _gateway.RequireThread();
        JsonElement rect = definition.GetProperty(propertyName: "collision").GetProperty(propertyName: "rect");
        float width = rect[2].GetSingle();
        float height = rect[3].GetSingle();
        var body = new StaticBody2D
        {
            Name = "FactionBlocker",
            CollisionLayer = functional && !_defenseTower
                    ? 2u : 0u,
            CollisionMask = 0
        };
        parent.AddChild(node: body);
        var collision = new CollisionShape2D
        {
            Name = "Collision",
            Shape = new RectangleShape2D
            { Size = new Vector2(x: width, y: height) },
            Position = new Vector2(x: rect[0].GetSingle()
                    + width / 2, y: rect[1].GetSingle() + height / 2)
        };
        body.AddChild(node: collision);
        JsonElement work = definition.GetProperty(propertyName: "workAnchor");
        parent.AddChild(node: new Marker2D
        {
            Name = "WorkAnchor",
            Position = new Vector2(x: work[0].GetSingle(),
                    y: work[1].GetSingle())
        });
    }

    private void AddDefenseGuards(Node2D parent, JsonElement definition)
    {
        _gateway.RequireThread();
        int index = 0;
        foreach (JsonElement socket in definition.GetProperty(propertyName: "sockets").EnumerateArray())
        {
            var guard = new Node2D
            {
                Name = BuildingJson.Text(value: socket, name: "id"),
                Position = Position(value: socket)
            };
            parent.AddChild(node: guard);
            guard.SetMeta(name: "inventory", value: false);
            guard.SetMeta(name: "ammo", value: "unlimited-intrinsic");
            guard.SetMeta(name: "loot_count", value: 0);
            var facing = new Node2D { Name = "Facing" };
            guard.AddChild(node: facing);
            AddDefenseSprite(parent: facing, name: "Torso", key: "torso-0", guard: true);
            var aim = new Node2D { Name = "Aim", Position = new Vector2(x: 0, y: -11) };
            facing.AddChild(node: aim);
            AddDefenseSprite(parent: aim, name: "ArmBow", key: "arms-0", guard: true);
            aim.AddChild(node: new Marker2D { Name = "ReleaseOrigin", Position = new Vector2(x: 12, y: 0) });
            AddDefenseSprite(parent: guard, name: "Arrow", key: "arrow", guard: true);
            _releasedAt[index] = -100;
            index++;
        }
    }

    private void AnimateDefense()
    {
        _gateway.RequireThread();
        Node2D art = _root.GetNode<Node2D>(path: "ArtScroll/Content/Art");
        int count = _root.GetMeta(name: "guard_count").AsInt32();
        for (int index = 0; index < count; index++)
        {
            Node2D guard = art.GetNode<Node2D>(path: "guard-" + index.ToString(provider: CultureInfo.InvariantCulture));
            double local = _clock + index * 0.45;
            double time = local % 1.4;
            long cycle = (long)Math.Floor(d: (local - 0.25) / 1.4);
            float angle = (float)Math.Clamp(value: Math.Atan2(y: _aimY[index], x: Math.Abs(value: _aimX[index])),
                    min: -1.3, max: 1.3);
            int facing = _aimX[index] < 0 ? -1 : 1;
            int frame = !_firing[index] ? 1 : time >= 0.625 ? 0 : Math.Min(val1: 4, val2: (int)(time * 8));
            ProjectGuardPose(guard: guard, frame: frame, angle: angle, facing: facing);
            if (_firing[index] && cycle > _lastCycle[index])
            {
                _guardEvents[index] += cycle - _lastCycle[index];
                _releasedAt[index] = cycle * 1.4 + 0.25 - index * 0.45;
                _flightX[index] = facing * (float)Math.Cos(d: angle);
                _flightY[index] = (float)Math.Sin(a: angle);
                _originX[index] = _flightX[index] * 12;
                _originY[index] = -11 + _flightY[index] * 12;
            }

            _lastCycle[index] = cycle;
            double age = _clock - _releasedAt[index];
            Sprite2D arrow = guard.GetNode<Sprite2D>(path: "Arrow");
            arrow.Visible = _firing[index] && age is >= 0 and < 0.375;
            arrow.Position = new Vector2(x: _originX[index] + (float)(age * 72) * _flightX[index],
                    y: _originY[index] + (float)(age * 72) * _flightY[index]);
            arrow.Rotation = (float)Math.Atan2(y: _flightY[index], x: _flightX[index]);
            guard.SetMeta(name: "sample_time", value: time);
            guard.SetMeta(name: "release_count", value: _guardEvents[index]);
        }
    }

    private void ProjectGuardPose(Node2D guard, int frame, float angle, int facing)
    {
        _gateway.RequireThread();
        JsonElement selected = _access.GetProperty(propertyName: "frames")[frame];
        Node2D facingNode = guard.GetNode<Node2D>(path: "Facing");
        facingNode.Scale = new Vector2(x: facing, y: 1);
        Sprite2D torso = facingNode.GetNode<Sprite2D>(path: "Torso");
        Sprite2D arms = facingNode.GetNode<Sprite2D>(path: "Aim/ArmBow");
        SetDefenseTexture(sprite: torso, key: BuildingJson.Text(value: selected, name: "body"), guard: true);
        SetDefenseTexture(sprite: arms, key: BuildingJson.Text(value: selected, name: "arms"), guard: true);
        JsonElement anchor = selected.GetProperty(propertyName: "anchor");
        torso.Offset = new Vector2(x: -anchor[0].GetSingle(), y: -anchor[1].GetSingle());
        arms.Offset = new Vector2(x: -anchor[0].GetSingle(), y: -10);
        facingNode.GetNode<Node2D>(path: "Aim").Rotation = angle;
        guard.SetMeta(name: "facing", value: facing);
        guard.SetMeta(name: "aim_angle", value: angle);
    }

    private void ShowDefenseStatus(int tier, JsonElement definition, JsonElement sample)
    {
        _gateway.RequireThread();
        string work = BuildingJson.Text(value: sample, name: "work");
        int price = DefenseWorkPrice(definition: definition, sample: sample);
        _root.GetNode<Label>(path: "Status").Text = "Inspection sample · " + BuildingJson.Text(value: definition,
                name: "id")
                + " · " + BuildingJson.Text(value: sample, name: "label") + " · " + work + " price " + price.ToString(
                        provider: CultureInfo.InvariantCulture) + " · paid " + _progress.ToString(format: "P0",
                                provider: CultureInfo.InvariantCulture) + " · HP " + (_defeated ? 0
                                        : definition.GetProperty(propertyName: "health").GetInt32()
                                                * sample.GetProperty(propertyName: "hpRatio").GetDouble()).ToString(
                                                        format: "0", provider: CultureInfo.InvariantCulture)
                + " · completed " + _completedTier.ToString(provider: CultureInfo.InvariantCulture)
                + " · displayed " + tier.ToString(provider: CultureInfo.InvariantCulture)
                + " · guards " + _root.GetMeta(name: "guard_count").AsInt32().ToString(
                        provider: CultureInfo.InvariantCulture) + " · appearance/input pending04-32";
    }

    private int DefenseWorkPrice(JsonElement definition, JsonElement sample)
    {
        string work = BuildingJson.Text(value: sample, name: "work");
        JsonElement tiers = _assemblies.GetProperty(propertyName: "tierDefinitions");
        int start = _defenseTower ? 3 : 0;
        if (work is "upgrade")
        {
            return _requestedTier > _completedTier ? tiers[start + _requestedTier - 1]
                    .GetProperty(propertyName: "price").GetInt32() : 0;
        }

        if (work is "repair")
        {
            int value = 0;
            for (int index = 0; index < _completedTier; index++)
            {
                value += tiers[start + index].GetProperty(propertyName: "price").GetInt32();
            }

            double health = sample.GetProperty(propertyName: "hpRatio").GetDouble();
            return _progress == 1 || _defeated || health is <= 0 or >= 1 ? 0
                    : Math.Max(val1: 1, val2: (int)Math.Ceiling(a: value * 0.5));
        }

        return definition.GetProperty(propertyName: work is "rebuild" ? "rebuildPrice" : "price").GetInt32();
    }

    private void AddDefenseSprite(Node parent, string name, string key, bool guard)
    {
        _gateway.RequireThread();
        var sprite = new Sprite2D
        {
            Name = name,
            Centered = false,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        };
        SetDefenseTexture(sprite: sprite, key: key, guard: guard);
        parent.AddChild(node: sprite);
    }

    private void SetDefenseTexture(Sprite2D sprite, string key, bool guard)
    {
        _gateway.RequireThread();
        JsonElement rect = BuildingJson.DefensePart(pack: guard ? _access : _art,
                key: key).GetProperty(propertyName: "atlasRect");
        sprite.Texture = new AtlasTexture
        {
            Atlas = guard ? _guardAtlas : _atlas,
            Region = new Rect2(x: rect[0].GetInt32(), y: rect[1].GetInt32(), width: rect[2].GetInt32(),
                    height: rect[3].GetInt32()),
            FilterClip = true
        };
        sprite.SetMeta(name: "part_key", value: key);
    }

    private Vector2 Position(JsonElement value)
    {
        _gateway.RequireThread();
        JsonElement position = value.GetProperty(propertyName: "position");
        return new Vector2(x: position[0].GetInt32(), y: position[1].GetInt32());
    }
}
