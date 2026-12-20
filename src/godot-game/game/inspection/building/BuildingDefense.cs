using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Building;

/// <summary>Builds and animates the defense (wall and tower) scene of the building presenter.</summary>
internal sealed class BuildingDefense
{
    internal BuildingDefense(MainThreadGateway gateway, Node2D root, BuildingState state, BuildingPanel panel,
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

    internal void AttachDefense()
    {
        _gateway.RequireThread();
        if (_state.Attached)
        {
            throw new InvalidOperationException(message: "BUILDING_ALREADY_ATTACHED");
        }

        _state.Atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                path: "res://assets/buildings/defenses.png"))
                ?? throw new InvalidDataException(message: "DEFENSE_ATLAS_MISSING");
        _state.GuardAtlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                path: "res://assets/characters/structural-guard.png"))
                ?? throw new InvalidDataException(message: "DEFENSE_GUARD_ATLAS_MISSING");
        BuildingJson.RequireDefense(valid: _state.Atlas.GetWidth() == 1024 && _state.Atlas.GetHeight() == 512
                && _state.GuardAtlas.GetWidth() == 256 && _state.GuardAtlas.GetHeight() == 64,
                diagnostic: "IMPORTED_MEDIA_SIZE");
        _root.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        var controls = new HBoxContainer { Name = "Controls" };
        _root.AddChild(node: controls);
        _panel.AddSelector(parent: controls, name: "Tier", labels: ["Wall 1: wood", "Wall 2: reinforced wood",
            "Wall 3: metal", "Tower 1: one guard", "Tower 2: two guards", "Tower 3: three guards"]);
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
        _root.AddChild(node: new Label
        {
            Name = "Status",
            Position = new Vector2(x: 0, y: 52),
            Size = new Vector2(x: 740, y: 64),
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        });
        _panel.AddSurface();
        _state.Attached = true;
        SelectDefenseSample(index: 8);
    }

    internal void SelectDefenseSample(int index)
    {
        _gateway.RequireThread();
        JsonElement samples = _assemblies.GetProperty(propertyName: "samples");
        ArgumentOutOfRangeException.ThrowIfNegative(value: index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value: index, other: samples.GetArrayLength());
        JsonElement sample = samples[index];
        bool defeated = sample.GetProperty(propertyName: "defeated").GetBoolean();
        if (defeated && !_state.Defeated && !sample.GetProperty(propertyName: "quiet").GetBoolean())
        {
            _state.DestructionEvents++;
        }

        _state.Sample = index;
        _state.Defeated = defeated;
        _state.Progress = sample.GetProperty(propertyName: "progress").GetDouble();
        _state.RequestedTier = BuildingJson.Text(value: sample, name: "work") is "upgrade" ? Math.Min(val1: 3,
                val2: _state.CompletedTier + 1) : _state.CompletedTier;
        _root.GetNode<OptionButton>(path: "Controls/Sample").Select(idx: index);
        _state.Clock = 0;
        ProjectDefense();
    }

    internal void RestoreDefense(int completedTier, int requestedTier, double progress, bool defeated)
    {
        _gateway.RequireThread();
        _state.CompletedTier = completedTier;
        _state.RequestedTier = requestedTier;
        _state.Progress = progress;
        _state.Defeated = defeated;
        _state.Sample = defeated ? 20 : requestedTier > completedTier && progress < 1 ? 21 : 8;
        _root.GetNode<OptionButton>(path: "Controls/Tier").Select(
                idx: (_state.DefenseTower ? 3 : 0) + completedTier - 1);
        _root.GetNode<OptionButton>(path: "Controls/Sample").Select(idx: _state.Sample);
        _state.Clock = 0;
        ProjectDefense();
    }

    internal void AnimateDefense()
    {
        _gateway.RequireThread();
        Node2D art = _root.GetNode<Node2D>(path: "ArtScroll/Content/Art");
        int count = _root.GetMeta(name: "guard_count").AsInt32();
        for (int index = 0; index < count; index++)
        {
            Node2D guard = art.GetNode<Node2D>(path: "guard-" + index.ToString(provider: CultureInfo.InvariantCulture));
            double local = _state.Clock + index * 0.45;
            double time = local % 1.4;
            long cycle = (long)Math.Floor(d: (local - 0.25) / 1.4);
            float angle = (float)Math.Clamp(value: Math.Atan2(y: _state.AimY[index],
                    x: Math.Abs(value: _state.AimX[index])),
                    min: -1.3, max: 1.3);
            int facing = _state.AimX[index] < 0 ? -1 : 1;
            int frame = !_state.Firing[index] ? 1 : time >= 0.625 ? 0 : Math.Min(val1: 4, val2: (int)(time * 8));
            ProjectGuardPose(guard: guard, frame: frame, angle: angle, facing: facing);
            if (_state.Firing[index] && cycle > _state.LastCycle[index])
            {
                _state.GuardEvents[index] += cycle - _state.LastCycle[index];
                _state.ReleasedAt[index] = cycle * 1.4 + 0.25 - index * 0.45;
                _state.FlightX[index] = facing * (float)Math.Cos(d: angle);
                _state.FlightY[index] = (float)Math.Sin(a: angle);
                _state.OriginX[index] = _state.FlightX[index] * 12;
                _state.OriginY[index] = -11 + _state.FlightY[index] * 12;
            }

            _state.LastCycle[index] = cycle;
            double age = _state.Clock - _state.ReleasedAt[index];
            Sprite2D arrow = guard.GetNode<Sprite2D>(path: "Arrow");
            arrow.Visible = _state.Firing[index] && age is >= 0 and < 0.375;
            arrow.Position = new Vector2(x: _state.OriginX[index] + (float)(age * 72) * _state.FlightX[index],
                    y: _state.OriginY[index] + (float)(age * 72) * _state.FlightY[index]);
            arrow.Rotation = (float)Math.Atan2(y: _state.FlightY[index], x: _state.FlightX[index]);
            guard.SetMeta(name: "sample_time", value: time);
            guard.SetMeta(name: "release_count", value: _state.GuardEvents[index]);
        }
    }

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _root;
    private readonly BuildingState _state;
    private readonly BuildingPanel _panel;
    private readonly JsonElement _art;
    private readonly JsonElement _assemblies;
    private readonly JsonElement _access;
    private readonly string _identity;

    private void ProjectDefense()
    {
        _gateway.RequireThread();
        Node2D art = _root.GetNode<Node2D>(path: "ArtScroll/Content/Art");
        foreach (Node node in art.GetChildren())
        {
            art.RemoveChild(node: node);
            node.QueueFree();
        }

        JsonElement sample = _assemblies.GetProperty(propertyName: "samples")[_state.Sample];
        int tier = _state.Defeated ? _state.CompletedTier : BuildingPreview.FunctionalTier(
                completedTier: _state.CompletedTier,
                requestedTier: _state.RequestedTier, progress: _state.Progress);
        JsonElement definition = _assemblies.GetProperty(propertyName: "tierDefinitions")[(_state.DefenseTower ? 3 : 0)
                + tier - 1];
        string key = BuildingJson.Text(value: definition, name: "id");
        bool site = sample.GetProperty(propertyName: "site").GetBoolean();
        bool frame = sample.GetProperty(propertyName: "newConstruction").GetBoolean() && _state.Progress < 1;
        bool functional = !site && !frame && !_state.Defeated;
        string visual = _state.Defeated ? "ruin" : BuildingJson.Text(value: sample, name: "visual");
        string part = site ? BuildingJson.Text(value: definition, name: "sitePart") : frame
                ? key + (_state.Sample == 7 ? "-frame-damaged" : "-frame")
                : key + (visual is "intact" ? "" : "-" + visual);
        AddDefenseSprite(parent: art, name: "Structure", key: part, guard: false);
        ProjectDefenseMetadata(tier: tier, functional: functional, frame: frame, site: site);
        AddDefenseGeometry(parent: art, definition: definition, functional: functional);
        if (functional)
        {
            AddDefenseGuards(parent: art, definition: definition);
            if (_state.Progress < 1 && BuildingJson.Text(value: sample, name: "work") is not "none")
            {
                AddDefenseSprite(parent: art, name: "PaidWork", key: key + "-frame", guard: false);
            }
        }

        ShowDefenseStatus(tier: tier, definition: definition, sample: sample);
        AnimateDefense();
    }

    private void ProjectDefenseMetadata(int tier, bool functional, bool frame, bool site)
    {
        _gateway.RequireThread();
        _root.SetMeta(name: "functional_tier", value: functional ? tier : 0);
        _root.SetMeta(name: "previous_completed_tier", value: site || frame && _state.Sample != 18 ? 0
                : functional && _state.Progress == 1 ? tier : _state.CompletedTier);
        _root.SetMeta(name: "guard_count", value: functional && _state.DefenseTower ? tier : 0);
        _root.SetMeta(name: "faction_blocker_active", value: functional && !_state.DefenseTower);
        _root.SetMeta(name: "destruction_events", value: _state.DestructionEvents);
        _root.SetMeta(name: "health_identity", value: _identity);
        _root.SetMeta(name: "corpse_count", value: 0);
        _root.SetMeta(name: "loot_count", value: 0);
        _root.SetMeta(name: "inventory_count", value: 0);
        _root.SetMeta(name: "population_use", value: 0);
        _root.SetMeta(name: "sample_only", value: true);
        for (int index = 0; index < 3; index++)
        {
            _state.LastCycle[index] = (long)Math.Floor(d: (index * 0.45 - 0.25) / 1.4);
            _state.ReleasedAt[index] = -100;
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
            CollisionLayer = functional && !_state.DefenseTower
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
                Position = _panel.Position(value: socket)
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
            _state.ReleasedAt[index] = -100;
            index++;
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
                        provider: CultureInfo.InvariantCulture) + " · paid " + _state.Progress.ToString(format: "P0",
                                provider: CultureInfo.InvariantCulture) + " · HP " + (_state.Defeated ? 0
                                        : definition.GetProperty(propertyName: "health").GetInt32()
                                                * sample.GetProperty(propertyName: "hpRatio").GetDouble()).ToString(
                                                        format: "0", provider: CultureInfo.InvariantCulture)
                + " · completed " + _state.CompletedTier.ToString(provider: CultureInfo.InvariantCulture)
                + " · displayed " + tier.ToString(provider: CultureInfo.InvariantCulture)
                + " · guards " + _root.GetMeta(name: "guard_count").AsInt32().ToString(
                        provider: CultureInfo.InvariantCulture) + " · appearance/input pending04-32";
    }

    private int DefenseWorkPrice(JsonElement definition, JsonElement sample)
    {
        string work = BuildingJson.Text(value: sample, name: "work");
        JsonElement tiers = _assemblies.GetProperty(propertyName: "tierDefinitions");
        int start = _state.DefenseTower ? 3 : 0;
        if (work is "upgrade")
        {
            return _state.RequestedTier > _state.CompletedTier ? tiers[start + _state.RequestedTier - 1]
                    .GetProperty(propertyName: "price").GetInt32() : 0;
        }

        if (work is "repair")
        {
            int value = 0;
            for (int index = 0; index < _state.CompletedTier; index++)
            {
                value += tiers[start + index].GetProperty(propertyName: "price").GetInt32();
            }

            double health = sample.GetProperty(propertyName: "hpRatio").GetDouble();
            return _state.Progress == 1 || _state.Defeated || health is <= 0 or >= 1 ? 0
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
        _state.Textures.Show(sprite: sprite, texture: new AtlasTexture
        {
            Atlas = guard ? _state.GuardAtlas : _state.Atlas,
            Region = new Rect2(x: rect[0].GetInt32(), y: rect[1].GetInt32(), width: rect[2].GetInt32(),
                    height: rect[3].GetInt32()),
            FilterClip = true
        });
        sprite.SetMeta(name: "part_key", value: key);
    }
}
