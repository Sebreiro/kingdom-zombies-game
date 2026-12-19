using System;
using System.Collections.Generic;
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
        _assemblies = assemblies;
        _state = new BuildingState();
        _checks = new BuildingChecks(art: art, assemblies: assemblies, access: access, identity: identity);
        _panel = new BuildingPanel(gateway: gateway, root: root, state: _state, selectSample: SelectSample);
        _scene = new BuildingScene(gateway: gateway, root: root, state: _state, panel: _panel, art: art,
                assemblies: assemblies, access: access, identity: identity);
        _defenseScene = new BuildingDefense(gateway: gateway, root: root, state: _state, panel: _panel, art: art,
                assemblies: assemblies, access: access, identity: identity);
    }

    internal BuildingPreview(Node2D root, MainThreadGateway gateway, JsonElement art, JsonElement assemblies,
            JsonElement guards, string identity, Func<string, byte[]?> read)
            : this(root: root, gateway: gateway, art: art, assemblies: assemblies, access: guards, identity: identity)
    {
        _state.Defense = true;
        _checks.ValidateDefenseDefinitions();
        BuildingChecks.ValidateDefenseMedia(read: read, atlas: art.GetProperty(propertyName: "atlas"),
                expected: "assets/buildings/defenses.png", width: 1024, height: 512);
        BuildingChecks.ValidateDefenseMedia(read: read, atlas: guards.GetProperty(propertyName: "atlas"),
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
        _scene.Project();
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
        _scene.Project();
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

        _scene.Animate();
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

        _state.Textures.Retire();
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
    private readonly JsonElement _assemblies;
    private readonly BuildingState _state;
    private readonly BuildingChecks _checks;
    private readonly BuildingPanel _panel;
    private readonly BuildingScene _scene;
    private readonly BuildingDefense _defenseScene;

    private void RequireAttached()
    {
        if (!_state.Attached)
        {
            throw new InvalidOperationException(message: "BUILDING_DETACHED");
        }
    }
}
