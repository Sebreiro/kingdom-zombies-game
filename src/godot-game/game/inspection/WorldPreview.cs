using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Godot;
using KingdomZombies.Core;
using KingdomZombies.Inspection.World;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Projects authenticated authored world resources and explicitly requested cosmetic effects.</summary>
internal sealed class WorldPreview
{
    internal WorldPreview(Node2D root, MainThreadGateway gateway, Func<string, byte[]?> read,
            JsonElement definition)
    {
        _root = root;
        _gateway = gateway;
        _gateway.RequireThread();
        _state = new WorldInspectorState(read: _ => null, choices: new(comparer: StringComparer.Ordinal),
                itemScenes: null, inspector: false);
        _definition = definition;
        WorldChecks.ValidateBindings(definition: _definition, read: read);
        JsonElement world = WorldJson.Read(read: read, file: "content/packs/world.json", id: "world");
        _map = WorldJson.Read(read: read, file: "content/world/map.json", id: "world-map");
        _effects = WorldJson.Read(read: read, file: "content/packs/effects-portals.json", id: "effects-portals");
        _common = WorldJson.Read(read: read, file: "content/packs/common.json", id: "common");
        _audioEvents = WorldJson.Read(read: read, file: "content/audio/events.json", id: "sound-events");
        var checks = new WorldChecks(definition: _definition, world: world, map: _map, effects: _effects,
                common: _common, audioEvents: _audioEvents);
        checks.Validate(read: read);
        _canvas = new WorldCanvas(gateway: _gateway, world: world, effects: _effects);
        _mapScene = new WorldMapScene(gateway: _gateway, canvas: _canvas, definition: _definition, map: _map);
        _effectScene = new WorldEffectScene(gateway: _gateway, canvas: _canvas, definition: _definition);
        _portalScene = new WorldPortalScene(gateway: _gateway, canvas: _canvas, definition: _definition,
                effects: _effects, effectScene: _effectScene);
        _chrome = new WorldInspectorChrome(gateway: _gateway, root: _root, state: _state, host: this);
    }

    internal long Epoch => _effectScene.Epoch;

    internal double Time => _time;

    internal string Sample => _sample;

    internal int EventCount => _effectScene.Events;

    internal int TransientCount => _effectScene.Transients.Count;

    internal string ActiveId => _state.ActiveId;

    internal string InspectorStatus => _state.InspectorStatus;

    internal long SelectionEpoch => _state.SelectionEpoch;

    internal int ViewLight { get; set; } = -1;

    internal static string InspectorDiagnostics(IEnumerable<string> diagnostics, IEnumerable<string> readErrors,
            string category, string selected)
    {
        IEnumerable<string> errors = category is "Known issues" ? diagnostics
                : diagnostics.Where(predicate: error => error.StartsWith(value: selected + ":",
                        comparisonType: StringComparison.Ordinal) || error.StartsWith(value: "expected:",
                                comparisonType: StringComparison.Ordinal) || error.StartsWith(value: "pack:",
                                        comparisonType: StringComparison.Ordinal));
        return string.Join(separator: "\n", values: errors.Concat(second: readErrors)
                .Distinct(comparer: StringComparer.Ordinal));
    }

    internal static long InspectorReadLength(ulong expected, int limit, long retained)
    {
        if (expected > (ulong)limit)
        {
            throw new IOException(message: "missing or oversized resource");
        }

        if (retained + (long)expected > 268_435_456)
        {
            throw new IOException(message: "pack read budget exceeds256MiB; resource remains incomplete");
        }

        return (long)expected;
    }

    internal static byte[] InspectorReadComplete(byte[] bytes, long expected, bool successful)
    {
        if (!successful || bytes.LongLength != expected)
        {
            throw new IOException(message: "native resource read failed");
        }

        return bytes;
    }

    internal static long NextInspectorEpoch(long previous)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value: previous);
        return Interlocked.Increment(location: ref _nextInspectorEpoch);
    }

    internal static bool InspectorAccepts(long completionEpoch, long currentEpoch, string completionId,
            string currentId, bool accepting)
    {
        return accepting && completionEpoch == currentEpoch && WorldJson.Same(left: completionId, right: currentId);
    }

    internal bool CompleteInspector(long epoch, string id, string status)
    {
        _gateway.RequireThread();
        if (!InspectorAccepts(completionEpoch: epoch, currentEpoch: _state.SelectionEpoch, completionId: id,
                currentId: _state.ActiveId, accepting: !_closed))
        {
            return false;
        }

        _state.InspectorStatus = status;
        _chrome.ShowInspector();
        return true;
    }

    internal static string[] InspectorIds(string category)
    {
        return category switch
        {
            "Items" => [.. Enumerable.Range(start: 1, count: 24).Select(selector: number => "IT-"
                    + number.ToString(format: "00", provider: CultureInfo.InvariantCulture))],
            "Buildings/world" => [.. Enumerable.Range(start: 1, count: 16).Select(selector: number => "BL-"
                    + number.ToString(format: "00", provider: CultureInfo.InvariantCulture)),
                .. Enumerable.Range(start: 1, count: 12).Select(selector: number => "FX-"
                        + number.ToString(format: "00", provider: CultureInfo.InvariantCulture)),
                "world.assembled", "world.portals", "world.effects", "world.wildlife"],
            _ => [],
        };
    }

    internal static bool InspectorHandles(string id)
    {
        return InspectorIds(category: "Items").Concat(second: InspectorIds(category: "Buildings/world"))
                .Contains(value: id, comparer: StringComparer.Ordinal);
    }

    internal static string InspectorResourcePath(string path)
    {
        if (path is "inspection/ItemsWeaponsPreview.tscn" or "inspection/ItemsWearablesPreview.tscn")
        {
            return path;
        }

        WorldJson.Require(valid: !path.EndsWith(value: ".tscn", comparisonType: StringComparison.OrdinalIgnoreCase),
                code: "WORLD_INSPECTOR_SCENE_PATH " + path);
        return ContentPack.ResourcePath(path: "src/godot-game/" + path);
    }

    internal static WorldPreview OpenInspector(Node2D root, MainThreadGateway gateway,
            Func<string, byte[]?> read, string id, Dictionary<string, string> choices, WorldItemScenes itemScenes)
    {
        gateway.RequireThread();
        var result = new WorldPreview(root: root, gateway: gateway, read: read, choices: choices,
                itemScenes: itemScenes);
        result._chrome.AttachInspector();
        result.SelectInspector(id: id);
        return result;
    }

    internal void SelectInspector(string id)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: _state.Inspector && !_closed && InspectorHandles(id: id), code: "WORLD_INSPECTOR_ID");
        _chrome.RetireInspector();
        _state.SelectionEpoch = NextInspectorEpoch(previous: _state.SelectionEpoch);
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
        WorldJson.Require(valid: _state.Inspector && !_closed, code: "WORLD_INSPECTOR_CLOSED");
        _state.Restoring = true;
        SelectInspector(id: _state.ActiveId);
        _state.Restoring = false;
    }

    internal void TransformInspector(float pan, float zoom)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: !_closed && float.IsFinite(f: pan) && pan is >= -2560 and <= 2560
                && zoom is 1 or 2 or 4 or 8, code: "WORLD_VIEW_TRANSFORM");
        _state.Pan = pan;
        _state.Zoom = zoom;
        _state.Choices[_state.ActiveId + ".pan"] = pan.ToString(provider: CultureInfo.InvariantCulture);
        _state.Choices[_state.ActiveId + ".zoom"] = zoom.ToString(provider: CultureInfo.InvariantCulture);
        _root.GetNode<HSlider>(path: InspectorBody + "Choices/Pan").SetValueNoSignal(value: pan);
        _root.GetNode<OptionButton>(path: InspectorBody + "Choices/Zoom").Select(idx: (int)Math.Log2(x: zoom));
        _chrome.TransformInspectorArt();
    }

    internal static WorldPreview Open(Node2D root, MainThreadGateway gateway, Func<string, byte[]?> read)
    {
        gateway.RequireThread();
        return new WorldPreview(root: root, gateway: gateway, read: read,
                definition: WorldJson.Read(read: read, file: "content/world/portal-assemblies.json",
                        id: "portal-assemblies"));
    }

    internal void Attach()
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: !_closed && !_attached, code: "WORLD_ATTACH_STATE");
        _canvas.WorldAtlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                path: "res://assets/world/environment.png"))
                ?? throw new InvalidDataException(message: "WORLD_ATLAS_MISSING");
        _canvas.EffectAtlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                path: "res://assets/effects/effects.png"))
                ?? throw new InvalidDataException(message: "EFFECT_ATLAS_MISSING");
        _attached = true;
        Restore(sample: "portal.closed");
    }

    internal void Restore(string sample)
    {
        _gateway.RequireThread();
        RequireActive();
        WorldJson.Require(valid: _definition.GetProperty(propertyName: "samples").EnumerateArray().Any(
                predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "id"), right: sample)),
                code: "WORLD_SAMPLE");
        Cancel();
        _sample = sample;
        Project();
    }

    internal bool Trigger(string effect, string source, float originX, float originY, float targetX,
            float targetY, long epoch)
    {
        _gateway.RequireThread();
        RequireActive();
        if (epoch != _effectScene.Epoch)
        {
            return false;
        }

        _canvas.Effect(id: effect);
        WorldJson.Require(valid: _effectScene.ValidSource(source: source) && float.IsFinite(f: originX)
                && float.IsFinite(f: originY) && float.IsFinite(f: targetX) && float.IsFinite(f: targetY)
                && Math.Abs(value: originX) <= 2560 && Math.Abs(value: targetX) <= 2560
                && Math.Abs(value: originY) <= 1024 && Math.Abs(value: targetY) <= 1024,
                code: "WORLD_EFFECT_ORIGIN");
        if (_effectScene.Transients.Count >= 24
                || _effectScene.Transients.Count(predicate: item => WorldJson.Same(left: item.Id, right: effect)) >= 4)
        {
            return false;
        }

        _effectScene.Transients.Add(item: new WorldEffectState(id: effect, source: source, started: _time,
                originX: originX, originY: originY, targetX: targetX, targetY: targetY, contacted: false));
        _effectScene.Events++;
        Project();
        return true;
    }

    internal bool Contact(float x, float y, string material, long epoch)
    {
        _gateway.RequireThread();
        RequireActive();
        if (epoch != _effectScene.Epoch)
        {
            return false;
        }

        WorldJson.Require(valid: float.IsFinite(f: x) && float.IsFinite(f: y) && Math.Abs(value: x) <= 2560
                && Math.Abs(value: y) <= 1024 && _definition.GetProperty(propertyName: "projectileContacts")
                        .EnumerateArray().Any(
                                predicate: item => WorldJson.Same(left: item.GetString(), right: material)),
                code: "WORLD_CONTACT");
        int index = _effectScene.Transients.FindLastIndex(match: item => !item.Contacted
                && WorldJson.Same(left: WorldJson.Text(row: _canvas.Effect(id: item.Id), name: "kind"),
                        right: "projectile"));
        if (index < 0)
        {
            return false;
        }

        WorldEffectState shot = _effectScene.Transients[index];
        _effectScene.Transients.RemoveAt(index: index);
        string effect = WorldJson.Same(left: shot.Id, right: "spit.projectile")
                ? "spit.splash" : "arrow.contact." + material;
        _effectScene.Transients.Add(item: new WorldEffectState(id: effect, source: shot.Source, started: _time,
                originX: x, originY: y, targetX: x, targetY: y, contacted: false));
        _effectScene.Events++;
        Project();
        return true;
    }

    internal void Advance(double elapsedSeconds)
    {
        _gateway.RequireThread();
        RequireActive();
        WorldJson.Require(valid: double.IsFinite(d: elapsedSeconds) && elapsedSeconds is >= 0 and <= 60,
                code: "WORLD_ELAPSED");
        _time += elapsedSeconds;
        _effectScene.Transients.RemoveAll(match: item => _time - item.Started
                >= WorldJson.Number(row: _canvas.Effect(id: item.Id), name: "duration"));
        Project();
    }

    internal void Reset()
    {
        _gateway.RequireThread();
        RequireActive();
        Cancel();
        Project();
    }

    internal void Close()
    {
        _gateway.RequireThread();
        if (!_closed)
        {
            if (_state.Inspector)
            {
                _closed = true;
                _chrome.CloseInspector();
                return;
            }

            _closed = true;
            Cancel();
            Retire();
        }
    }

    internal void FilterLibraryWorld(string state)
    {
        _gateway.RequireThread();
        if (_state.View is null || (_state.ActiveId is not "BL-15" and not "BL-16"
                && !_state.ActiveId.StartsWith(value: "FX-", comparisonType: StringComparison.Ordinal)))
        {
            return;
        }
        string[] rallies = [.. _state.View._map.GetProperty(propertyName: "rallies").EnumerateArray()
                .Select(selector: row => WorldJson.Text(row: row, name: "id"))];
        foreach (CanvasItem node in _root.GetNode(path: InspectorBody + "Art/Content").FindChildren(
                pattern: "*", type: "CanvasItem", recursive: true, owned: false).OfType<CanvasItem>())
        {
            if (_state.View._canvas.Owners.Any(predicate: owner => ReferenceEquals(objA: owner, objB: node)))
            {
                node.Visible = true;
                continue;
            }
            if (!node.HasMeta(name: "resource_id"))
            {
                continue;
            }
            string id = node.GetMeta(name: "resource_id").AsString();
            node.Visible = _state.ActiveId switch
            {
                "BL-15" => rallies.Any(predicate: rally => id.StartsWith(value: rally + ".",
                        comparisonType: StringComparison.Ordinal)),
                "BL-16" => id.StartsWith(value: "left.portal.", comparisonType: StringComparison.Ordinal)
                        || id.StartsWith(value: "right.portal.", comparisonType: StringComparison.Ordinal),
                _ => id.StartsWith(value: "effect.", comparisonType: StringComparison.Ordinal)
                        || id is "ground" || state.StartsWith(value: "material:",
                                comparisonType: StringComparison.Ordinal),
            };
            if (state.StartsWith(value: "material:", comparisonType: StringComparison.Ordinal))
            {
                node.Modulate = _canvas.ReadColor(row: WorldJson.Find(rows: _state.View._effects.GetProperty(
                        propertyName: "materialProfiles"), key: "id", value: state[9..]).GetProperty(
                                propertyName: "tint"));
            }
        }
        _root.SetMeta(name: "library_view", value: JsonSerializer.Serialize(value: new
        {
            id = _state.ActiveId,
            state,
            epoch = _state.SelectionEpoch,
            source = _state.ActiveId is "BL-15" ? "content/world/map.json" : "content/packs/effects-portals.json",
            eventCount = _state.View.EventCount,
            time = _state.View.Time,
            worldEpoch = _state.View.Epoch,
        }));
    }

    internal void StateInspector(long index)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: index >= 0 && index < _state.States.Length && !_closed,
                code: "WORLD_INSPECTOR_STATE");
        string state = _state.States[index];
        _state.Choices[_state.ActiveId + ".state"] = state;
        if (InspectorLibraryBuilding(id: _state.ActiveId))
        {
            SelectLibraryBuilding(state: state);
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
            FilterLibraryWorld(state: state);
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

    internal void Project()
    {
        _gateway.RequireThread();
        RequireActive();
        Retire();
        var owner = new Node2D { Name = "WorldPreview", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        owner.SetMeta(name: "resource_id", value: _sample);
        owner.SetMeta(name: "epoch", value: _effectScene.Epoch);
        _canvas.Owners.Add(item: owner);
        _root.AddChild(node: owner);
        JsonElement sample = WorldJson.Find(rows: _definition.GetProperty(propertyName: "samples"), key: "id",
                value: _sample);
        _mapScene.ProjectMap(sample: sample, time: _time, viewLight: ViewLight);
        _mapScene.ProjectGeometry(state: _portalScene.PortalState(sample: sample, time: _time), sampleId: _sample);
        _portalScene.ProjectPortals(state: _portalScene.PortalState(sample: sample, time: _time), time: _time);
        _mapScene.ProjectMinimap(sample: sample);
        _portalScene.ProjectLoops(sample: sample, time: _time);
        foreach (WorldEffectState effect in _effectScene.Transients)
        {
            _effectScene.ProjectEffect(effect: effect, time: _time);
        }
    }

    private const string InspectorBody = WorldInspectorChrome.InspectorBody;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _definition;
    private readonly JsonElement _map;
    private readonly JsonElement _effects;
    private readonly JsonElement _common;
    private readonly JsonElement _audioEvents;
    private readonly WorldCanvas _canvas;
    private readonly WorldMapScene _mapScene;
    private readonly WorldPortalScene _portalScene;
    private readonly WorldEffectScene _effectScene;
    private readonly WorldInspectorState _state;
    private readonly WorldInspectorChrome _chrome;
    private bool _closed;
    private bool _attached;
    private double _time;
    private string _sample = "portal.closed";
    private static long _nextEpoch;
    private static long _nextInspectorEpoch;

    private WorldPreview(Node2D root, MainThreadGateway gateway, Func<string, byte[]?> read,
            Dictionary<string, string> choices, WorldItemScenes itemScenes)
    {
        _root = root;
        _gateway = gateway;
        _gateway.RequireThread();
        _state = new WorldInspectorState(read: read, choices: choices, itemScenes: itemScenes, inspector: true);
        _canvas = new WorldCanvas(gateway: _gateway, world: default, effects: default);
        _mapScene = new WorldMapScene(gateway: _gateway, canvas: _canvas, definition: default, map: default);
        _effectScene = new WorldEffectScene(gateway: _gateway, canvas: _canvas, definition: default);
        _portalScene = new WorldPortalScene(gateway: _gateway, canvas: _canvas, definition: default, effects: default,
                effectScene: _effectScene);
        _chrome = new WorldInspectorChrome(gateway: _gateway, root: _root, state: _state, host: this);
    }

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
        if (InspectorLibraryBuilding(id: _state.ActiveId))
        {
            ProjectLibraryBuilding();
            RestoreInspectorChoices();
            return;
        }
        if (_state.ActiveId.StartsWith(value: "BL-", comparisonType: StringComparison.Ordinal))
        {
            if (_state.ActiveId is "BL-15" or "BL-16")
            {
                ProjectLibraryWorld(content: content);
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
            ProjectLibraryWorld(content: content);
            RestoreInspectorChoices();
            return;
        }
        _state.View = Open(root: content, gateway: _gateway, read: _state.Read);
        _state.View.Attach();
        _state.States = _state.ActiveId is "world.effects"
                ? [.. _state.View._effects.GetProperty(propertyName: "effects").EnumerateArray()
                        .Select(selector: row => "effect:" + WorldJson.Text(row: row, name: "id"))]
                : [.. _state.View._definition.GetProperty(propertyName: "samples").EnumerateArray()
                        .Select(selector: row => WorldJson.Text(row: row, name: "id"))];
        PopulateInspectorStates();
        RestoreInspectorChoices();
    }

    private static bool InspectorLibraryBuilding(string id)
    {
        return id is "BL-10" or "BL-11" or "BL-12" or "BL-13" or "BL-14";
    }

    private void ProjectLibraryBuilding()
    {
        _gateway.RequireThread();
        var states = new List<string>();
        string[] kinds = _state.ActiveId is "BL-13" or "BL-14" ? ["main"]
                : _state.ActiveId is "BL-10" ? ["wall", "tower"] : ["main", "wall", "tower"];
        foreach (string kind in kinds)
        {
            bool main = kind is "main";
            JsonElement assemblies = _chrome.InspectorDocument(file: "content/world/" + (main ? "main" : "defense")
                    + "-assemblies.json", id: main ? "main-assemblies" : "defense-assemblies");
            for (int tier = 1; tier <= 3; tier++)
            {
                int index = 0;
                foreach (JsonElement sample in assemblies.GetProperty(propertyName: "samples").EnumerateArray())
                {
                    states.Add(item: kind + "|" + tier.ToString(provider: CultureInfo.InvariantCulture) + "|"
                            + index.ToString(provider: CultureInfo.InvariantCulture) + "|" + WorldJson.Text(row: sample,
                                    name: "label"));
                    index++;
                }
            }
        }

        _state.States = _state.ActiveId is "BL-12" ? [.. states.OrderByDescending(keySelector: state => state.Contains(
                value: "Defeated remains", comparisonType: StringComparison.Ordinal))] : [.. states];
        PopulateInspectorStates();
    }

    private void SelectLibraryBuilding(string state)
    {
        _gateway.RequireThread();
        string[] pieces = state.Split(separator: '|');
        WorldJson.Require(valid: pieces.Length == 4 && pieces[0] is "main" or "wall" or "tower",
                code: "WORLD_LIBRARY_BUILDING_STATE");
        bool main = pieces[0] is "main";
        int tier = int.Parse(s: pieces[1], provider: CultureInfo.InvariantCulture);
        int sampleIndex = int.Parse(s: pieces[2], provider: CultureInfo.InvariantCulture);
        JsonElement art = _chrome.InspectorDocument(file: "content/packs/" + (main ? "main-buildings" : "defenses")
                + ".json", id: main ? "main-buildings" : "defenses");
        JsonElement assemblies = _chrome.InspectorDocument(file: "content/world/" + (main ? "main" : "defense")
                + "-assemblies.json", id: main ? "main-assemblies" : "defense-assemblies");
        JsonElement access = _chrome.InspectorDocument(file: "content/packs/" + (main ? "camp-access" : "guards")
                + ".json", id: main ? "camp-access" : "guards");
        JsonElement samples = assemblies.GetProperty(propertyName: "samples");
        WorldJson.Require(valid: tier is >= 1 and <= 3 && sampleIndex >= 0 && sampleIndex < samples.GetArrayLength(),
                code: "WORLD_LIBRARY_BUILDING_STATE");
        JsonElement sample = samples[sampleIndex];
        WorldJson.Require(valid: WorldJson.Same(left: WorldJson.Text(row: sample, name: "label"), right: pieces[3]),
                code: "WORLD_LIBRARY_BUILDING_STATE");
        _state.Building?.Detach();
        Node2D content = _root.GetNode<Node2D>(path: InspectorBody + "Art/Content");
        foreach (Node child in content.GetChildren())
        {
            content.RemoveChild(node: child);
            child.QueueFree();
        }
        _state.Building = main ? new BuildingPreview(root: content, gateway: _gateway, art: art, assemblies: assemblies,
                access: access, identity: _state.ActiveId) : new BuildingPreview(root: content, gateway: _gateway,
                        art: art, assemblies: assemblies, guards: access, identity: _state.ActiveId, read: _state.Read);
        _state.Building.Attach();
        OptionButton selector = content.GetNode<OptionButton>(path: "Controls/Tier");
        selector.Select(idx: pieces[0] is "tower" ? tier + 2 : tier - 1);
        selector.EmitSignal(signal: OptionButton.SignalName.ItemSelected, (long)selector.Selected);
        _state.Building.Restore(completedTier: tier,
                requestedTier: WorldJson.Text(row: sample, name: "work") is "upgrade"
                        ? Math.Min(val1: 3, val2: tier + 1) : tier,
                progress: WorldJson.Number(row: sample, name: "progress"),
                defeated: main ? WorldJson.Text(row: sample, name: "visual") is "defeated"
                        : sample.GetProperty(propertyName: "defeated").GetBoolean());
        _state.Building.SelectSample(index: sampleIndex);
        ProjectLibrarySites(content: content);
        _root.SetMeta(name: "library_view", value: JsonSerializer.Serialize(value: new
        {
            id = _state.ActiveId,
            state,
            kind = pieces[0],
            tier,
            sample = pieces[3],
            epoch = _state.SelectionEpoch,
            source = _state.ActiveId is "BL-10" ? "content/world/map.json"
                    : main ? "content/world/main-assemblies.json" : "content/world/defense-assemblies.json",
        }));
    }

    private void ProjectLibrarySites(Node2D content)
    {
        _gateway.RequireThread();
        if (_state.ActiveId is not "BL-10")
        {
            return;
        }
        WorldPreview source = Open(root: content, gateway: _gateway, read: _state.Read);
        JsonElement map = source._map;
        source.Close();
        foreach (string family in new[] { "walls", "towers" })
        {
            foreach (JsonElement site in map.GetProperty(propertyName: family).EnumerateArray())
            {
                float x = site.GetProperty(propertyName: "x").GetSingle() * 8;
                var marker = new Line2D
                {
                    Points = [new Vector2(x: x - 8, y: -20), new Vector2(x: x, y: -32),
                        new Vector2(x: x + 8, y: -20)],
                    Width = 2,
                };
                marker.SetMeta(name: "site", value: site.GetRawText());
                content.AddChild(node: marker);
                content.AddChild(node: new Label
                {
                    Position = new Vector2(x: x, y: -52),
                    Text = WorldJson.Text(row: site, name: "id") + " · " + family
                });
            }
        }
    }

    private void ProjectLibraryWorld(Node2D content)
    {
        _gateway.RequireThread();
        _state.View = Open(root: content, gateway: _gateway, read: _state.Read);
        _state.View.Attach();
        _state.States = _state.ActiveId switch
        {
            "BL-15" => ["rally.refuge", "rally.expanded", "rally.wall-lost"],
            "BL-16" => [.. _state.View._definition.GetProperty(propertyName: "samples").EnumerateArray()
                    .Select(selector: row => WorldJson.Text(row: row, name: "id")).Where(predicate: id => id.StartsWith(
                            value: "portal.", comparisonType: StringComparison.Ordinal))],
            "FX-11" => [.. _state.View._effects.GetProperty(propertyName: "effects").EnumerateArray()
                    .Where(predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "obligation"),
                            right: _state.ActiveId))
                    .Select(selector: row => "effect:" + WorldJson.Text(row: row, name: "id")),
                .. _state.View._effects.GetProperty(propertyName: "materialProfiles").EnumerateArray()
                        .Select(selector: row => "material:" + WorldJson.Text(row: row, name: "id"))],
            _ => [.. _state.View._effects.GetProperty(propertyName: "effects").EnumerateArray()
                    .Where(predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "obligation"),
                            right: _state.ActiveId))
                    .Select(selector: row => "effect:" + WorldJson.Text(row: row, name: "id"))],
        };
        WorldJson.Require(valid: _state.States.Length > 0, code: "WORLD_LIBRARY_EMPTY " + _state.ActiveId);
        PopulateInspectorStates();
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
                ?? ResourceLoader.Load<PackedScene>(path: "res://" + file)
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

    private void PopulateInspectorStates()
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

    private void Cancel()
    {
        _effectScene.Epoch = Interlocked.Increment(location: ref _nextEpoch);
        _time = 0;
        _effectScene.Events = 0;
        _effectScene.Transients.Clear();
    }

    private void RequireActive()
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: !_closed && _attached && GodotObject.IsInstanceValid(instance: _root)
                && (_canvas.Owners.Count == 0 || (GodotObject.IsInstanceValid(instance: _canvas.Owners[0])
                        && ReferenceEquals(objA: _canvas.Owners[0].GetParent(), objB: _root))),
                code: "WORLD_OWNER_CLOSED");
    }

    private void Retire()
    {
        _gateway.RequireThread();
        foreach (Node2D owner in _canvas.Owners)
        {
            if (GodotObject.IsInstanceValid(instance: owner))
            {
                if (GodotObject.IsInstanceValid(instance: _root))
                {
                    _root.RemoveChild(node: owner);
                }

                owner.Free();
            }
        }

        _canvas.Owners.Clear();

        foreach (Resource resource in _canvas.Resources)
        {
            resource.Dispose();
        }

        _canvas.Resources.Clear();
    }
}
