using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.World;

/// <summary>Selects, projects, resets and transforms the item, building and world views of a world inspector.</summary>
internal sealed class WorldInspectorViews
{
    internal WorldInspectorViews(MainThreadGateway gateway, Node2D root, WorldInspectorState state,
            WorldCanvas canvas)
    {
        _gateway = gateway;
        _root = root;
        _state = state;
        _chrome = new WorldInspectorChrome(gateway: gateway, root: root, state: state, host: this);
        _library = new WorldInspectorLibrary(gateway: gateway, root: root, state: state, chrome: _chrome,
                canvas: canvas, host: this);
    }

    internal WorldInspectorChrome Chrome => _chrome;

    internal WorldInspectorLibrary Library => _library;

    internal bool CompleteInspector(long epoch, string id, string status)
    {
        _gateway.RequireThread();
        if (!WorldPreview.InspectorAccepts(completionEpoch: epoch, currentEpoch: _state.SelectionEpoch,
                completionId: id, currentId: _state.ActiveId, accepting: !_state.Closed))
        {
            return false;
        }

        _state.InspectorStatus = status;
        _chrome.ShowInspector();
        return true;
    }

    internal void SelectInspector(string id)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: _state.Inspector && !_state.Closed && WorldPreview.InspectorHandles(id: id),
                code: "WORLD_INSPECTOR_ID");
        _chrome.RetireInspector();
        _state.SelectionEpoch = WorldPreview.NextInspectorEpoch(previous: _state.SelectionEpoch);
        long epoch = _state.SelectionEpoch;
        _state.ActiveId = id;
        _state.InspectorStatus = "Loading";
        _chrome.ShowInspector();
        try
        {
            ProjectInspector();
            CompleteInspector(epoch: epoch, id: id,
                    status: "Populated — authored view; pack adoption and acceptance pending");
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException)
        {
            _chrome.RetireInspector();
            _state.InspectorStatus = "Error — " + id + " — " + error.Message + "; choose another resource or Recheck";
        }

        _chrome.ShowInspector();
    }

    internal void ResetInspector()
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: _state.Inspector && !_state.Closed, code: "WORLD_INSPECTOR_CLOSED");
        _state.Restoring = true;
        SelectInspector(id: _state.ActiveId);
        _state.Restoring = false;
    }

    internal void TransformInspector(float pan, float zoom)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: !_state.Closed && float.IsFinite(f: pan) && pan is >= -2560 and <= 2560
                && zoom is 1 or 2 or 4 or 8, code: "WORLD_VIEW_TRANSFORM");
        _state.Pan = pan;
        _state.Zoom = zoom;
        _state.Choices[_state.ActiveId + ".pan"] = pan.ToString(provider: CultureInfo.InvariantCulture);
        _state.Choices[_state.ActiveId + ".zoom"] = zoom.ToString(provider: CultureInfo.InvariantCulture);
        _root.GetNode<HSlider>(path: InspectorBody + "Choices/Pan").SetValueNoSignal(value: pan);
        _root.GetNode<OptionButton>(path: InspectorBody + "Choices/Zoom").Select(idx: (int)Math.Log2(x: zoom));
        _chrome.TransformInspectorArt();
    }

    internal void StateInspector(long index)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: index >= 0 && index < _state.States.Length && !_state.Closed,
                code: "WORLD_INSPECTOR_STATE");
        string state = _state.States[index];
        _state.Choices[_state.ActiveId + ".state"] = state;
        if (WorldInspectorLibrary.InspectorLibraryBuilding(id: _state.ActiveId))
        {
            _library.SelectLibraryBuilding(state: state);
            _chrome.ShowInspector();
            _chrome.ApplyInspectorLight();
            return;
        }
        if (_state.View is not null)
        {
            _state.View.Restore(sample: state.StartsWith(value: "effect:", comparisonType: StringComparison.Ordinal)
                    || state.StartsWith(value: "material:", comparisonType: StringComparison.Ordinal)
                    ? "portal.closed" : state);
            if (!_state.Restoring && state.StartsWith(value: "effect:", comparisonType: StringComparison.Ordinal))
            {
                _state.View.Trigger(effect: state[7..], source: "friendly", originX: 0, originY: -24,
                        targetX: 64, targetY: -24, epoch: _state.View.Epoch);
            }
            _library.FilterLibraryWorld(state: state);
        }

        RestoreInspectorBuilding(index: (int)index);
        if (_state.Item is not null)
        {
            AnimationPlayer player = _state.Item.GetNode<AnimationPlayer>(path: "State");
            player.Stop();
            ResetInspectorItem();
            if (index > 0)
            {
                player.Play(name: _state.ActiveId + "." + state);
                player.Seek(seconds: 0, update: true);
                player.Pause();
            }
        }

        _chrome.ShowInspector();
        _chrome.ApplyInspectorLight();
    }

    internal void PopulateInspectorStates()
    {
        _gateway.RequireThread();
        OptionButton state = _root.GetNode<OptionButton>(path: InspectorBody + "Choices/CurrentState");
        state.Clear();
        foreach (string id in _state.States)
        {
            state.AddItem(label: id);
        }

        string selected = _state.Choices.GetValueOrDefault(key: _state.ActiveId + ".state",
                defaultValue: _state.States[0]);
        int index = Array.IndexOf(array: _state.States, value: selected);
        state.Select(idx: Math.Max(val1: 0, val2: index));
        bool restoring = _state.Restoring;
        _state.Restoring = true;
        StateInspector(index: state.Selected);
        _state.Restoring = restoring;
    }

    private const string InspectorBody = WorldInspectorChrome.InspectorBody;

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _root;
    private readonly WorldInspectorState _state;
    private readonly WorldInspectorChrome _chrome;
    private readonly WorldInspectorLibrary _library;

    private void ProjectInspector()
    {
        _gateway.RequireThread();
        _state.Fixture = WorldJson.Read(read: _state.Read, file: "content/fixtures/world-states.json",
                id: "world-states");
        if (_state.ActiveId.StartsWith(value: "IT-", comparisonType: StringComparison.Ordinal))
        {
            ProjectInspectorItem();
            RestoreInspectorChoices();
            return;
        }

        var content = new Node2D { Name = "Content" };
        _root.GetNode(path: InspectorBody + "Art").AddChild(node: content);
        if (WorldInspectorLibrary.InspectorLibraryBuilding(id: _state.ActiveId))
        {
            _library.ProjectLibraryBuilding();
            RestoreInspectorChoices();
            return;
        }
        if (_state.ActiveId.StartsWith(value: "BL-", comparisonType: StringComparison.Ordinal))
        {
            if (_state.ActiveId is "BL-15" or "BL-16")
            {
                _library.ProjectLibraryWorld(content: content);
            }
            else
            {
                ProjectInspectorBuilding();
            }
            RestoreInspectorChoices();
            return;
        }

        if (_state.ActiveId.StartsWith(value: "FX-", comparisonType: StringComparison.Ordinal))
        {
            _library.ProjectLibraryWorld(content: content);
            RestoreInspectorChoices();
            return;
        }
        _state.View = WorldPreview.Open(root: content, gateway: _gateway, read: _state.Read);
        _state.View.Attach();
        _state.States = _state.ActiveId is "world.effects"
                ? [.. _state.View.Effects.GetProperty(propertyName: "effects").EnumerateArray()
                        .Select(selector: row => "effect:" + WorldJson.Text(row: row, name: "id"))]
                : [.. _state.View.Definition.GetProperty(propertyName: "samples").EnumerateArray()
                        .Select(selector: row => WorldJson.Text(row: row, name: "id"))];
        PopulateInspectorStates();
        RestoreInspectorChoices();
    }

    private void RestoreInspectorChoices()
    {
        _gateway.RequireThread();
        TransformInspector(pan: float.Parse(s: _state.Choices.GetValueOrDefault(
                key: _state.ActiveId + ".pan", defaultValue: "0"), provider: CultureInfo.InvariantCulture),
                zoom: float.Parse(s: _state.Choices.GetValueOrDefault(
                        key: _state.ActiveId + ".zoom", defaultValue: "1"), provider: CultureInfo.InvariantCulture));
        _chrome.LightInspector(index: int.Parse(
                s: _state.Choices.GetValueOrDefault(key: _state.ActiveId + ".light", defaultValue: "0"),
                provider: CultureInfo.InvariantCulture));
        _root.GetNode<OptionButton>(path: InspectorBody + "Choices/Portal").Select(idx: int.Parse(
                s: _state.Choices.GetValueOrDefault(key: _state.ActiveId + ".portal", defaultValue: "0"),
                provider: CultureInfo.InvariantCulture));
    }

    private void ProjectInspectorItem()
    {
        _gateway.RequireThread();
        int number = int.Parse(s: _state.ActiveId.AsSpan(start: 3), provider: CultureInfo.InvariantCulture);
        string pack = number <= 10 ? "items-01-10" : "items-11-24";
        JsonElement definition = _chrome.InspectorDocument(file: "content/packs/" + pack + ".json", id: pack);
        _chrome.InspectorBytes(file: WorldJson.Text(row: definition.GetProperty(propertyName: "atlas"), name: "path"));
        string file = "inspection/" + (number <= 10 ? "ItemsWeaponsPreview.tscn" : "ItemsWearablesPreview.tscn");
        _chrome.InspectorBytes(file: file);
        WorldItemScenes scenes = _state.ItemScenes
                ?? throw new InvalidOperationException(message: "WORLD_INSPECTOR_OWNER");
        PackedScene scene = (number <= 10 ? scenes.Weapons : scenes.Wearables)
                ?? HubResources.Keep(resource: ResourceLoader.Load<PackedScene>(path: "res://" + file))
                        ?? throw new InvalidDataException(message: "WORLD_INSPECTOR_SCENE " + file);
        if (number <= 10)
        {
            scenes.Weapons = scene;
        }
        else
        {
            scenes.Wearables = scene;
        }

        _state.Item = scene.Instantiate<Control>();
        _state.Item.CustomMinimumSize = new Vector2(x: 1280, y: 720);
        _root.GetNode(path: InspectorBody + "Art").AddChild(node: _state.Item);
        _state.Item.GetNode<AnimationPlayer>(path: "Selection").Play(name: _state.ActiveId);
        _state.Item.GetNode<AnimationPlayer>(path: "Selection").Seek(seconds: 0, update: true);
        JsonElement item = WorldJson.Find(rows: definition.GetProperty(propertyName: "items"), key: "id",
                value: _state.ActiveId);
        _state.States = ["Current", .. item.GetProperty(propertyName: "modes").EnumerateArray()
                .Select(selector: row => WorldJson.Text(row: row, name: "node"))];
        PopulateInspectorStates();
    }

    private void ProjectInspectorBuilding()
    {
        _gateway.RequireThread();
        bool main = _state.ActiveId is "BL-01" or "BL-02" or "BL-03";
        JsonElement art = _chrome.InspectorDocument(file: "content/packs/" + (main ? "main-buildings" : "defenses")
                + ".json", id: main ? "main-buildings" : "defenses");
        JsonElement assemblies = _chrome.InspectorDocument(file: "content/world/" + (main ? "main" : "defense")
                + "-assemblies.json", id: main ? "main-assemblies" : "defense-assemblies");
        JsonElement access = _chrome.InspectorDocument(file: "content/packs/" + (main ? "camp-access" : "guards")
                + ".json", id: main ? "camp-access" : "guards");
        Node2D content = _root.GetNode<Node2D>(path: InspectorBody + "Art/Content");
        _state.Building = main ? new BuildingPreview(root: content, gateway: _gateway, art: art, assemblies: assemblies,
                access: access, identity: _state.ActiveId) : new BuildingPreview(root: content, gateway: _gateway,
                        art: art, assemblies: assemblies, guards: access, identity: _state.ActiveId, read: _state.Read);
        _state.Building.Attach();
        int number = int.Parse(s: _state.ActiveId.AsSpan(start: 3), provider: CultureInfo.InvariantCulture);
        OptionButton tier = content.GetNode<OptionButton>(path: "Controls/Tier");
        tier.Select(idx: main ? number - 1 : number - 4);
        tier.EmitSignal(signal: OptionButton.SignalName.ItemSelected, (long)tier.Selected);
        _state.States = [.. assemblies.GetProperty(propertyName: "samples").EnumerateArray()
                .Select(selector: row => WorldJson.Text(row: row, name: "label"))];
        PopulateInspectorStates();
    }

    private void ResetInspectorItem()
    {
        _gateway.RequireThread();
        if (_state.Item is null)
        {
            return;
        }

        int number = int.Parse(s: _state.ActiveId.AsSpan(start: 3), provider: CultureInfo.InvariantCulture);
        string pack = number <= 10 ? "items-01-10" : "items-11-24";
        JsonElement definition = _chrome.InspectorDocument(file: "content/packs/" + pack + ".json", id: pack);
        JsonElement item = WorldJson.Find(rows: definition.GetProperty(propertyName: "items"), key: "id",
                value: _state.ActiveId);
        string art = "Groups/" + _state.ActiveId.Replace(oldChar: '-', newChar: '_') + "/ArtScroll/Canvas/Art/";
        foreach (JsonElement row in item.GetProperty(propertyName: "components").EnumerateArray())
        {
            _state.Item.GetNode<CanvasItem>(path: art + WorldJson.Text(row: row, name: "node")).Visible = true;
        }

        foreach (JsonElement row in item.GetProperty(propertyName: "modes").EnumerateArray())
        {
            _state.Item.GetNode<CanvasItem>(path: art + WorldJson.Text(row: row, name: "node")).Visible = false;
        }
    }

    private void RestoreInspectorBuilding(int index)
    {
        _gateway.RequireThread();
        if (_state.Building is null)
        {
            return;
        }

        bool main = _state.ActiveId is "BL-01" or "BL-02" or "BL-03";
        JsonElement assembly = _chrome.InspectorDocument(file: "content/world/" + (main ? "main" : "defense")
                + "-assemblies.json", id: main ? "main-assemblies" : "defense-assemblies");
        JsonElement sample = assembly.GetProperty(propertyName: "samples")[index];
        int number = int.Parse(s: _state.ActiveId.AsSpan(start: 3), provider: CultureInfo.InvariantCulture);
        int tier = main ? number : (number - 4) % 3 + 1;
        bool defeated = main ? WorldJson.Text(row: sample, name: "visual") is "defeated"
                : sample.GetProperty(propertyName: "defeated").GetBoolean();
        _state.Building.Restore(completedTier: tier,
                requestedTier: WorldJson.Text(row: sample, name: "work") is "upgrade"
                        ? Math.Min(val1: 3, val2: tier + 1) : tier,
                progress: WorldJson.Number(row: sample, name: "progress"), defeated: defeated);
        _state.Building.SelectSample(index: index);
    }
}
