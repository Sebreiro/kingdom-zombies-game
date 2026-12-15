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
        Definition = definition;
        WorldChecks.ValidateBindings(definition: Definition, read: read);
        JsonElement world = WorldJson.Read(read: read, file: "content/packs/world.json", id: "world");
        Map = WorldJson.Read(read: read, file: "content/world/map.json", id: "world-map");
        Effects = WorldJson.Read(read: read, file: "content/packs/effects-portals.json", id: "effects-portals");
        JsonElement common = WorldJson.Read(read: read, file: "content/packs/common.json", id: "common");
        JsonElement audioEvents = WorldJson.Read(read: read, file: "content/audio/events.json", id: "sound-events");
        var checks = new WorldChecks(definition: Definition, world: world, map: Map, effects: Effects,
                common: common, audioEvents: audioEvents);
        checks.Validate(read: read);
        _canvas = new WorldCanvas(gateway: _gateway, world: world, effects: Effects);
        _mapScene = new WorldMapScene(gateway: _gateway, canvas: _canvas, definition: Definition, map: Map);
        _effectScene = new WorldEffectScene(gateway: _gateway, canvas: _canvas, definition: Definition);
        _portalScene = new WorldPortalScene(gateway: _gateway, canvas: _canvas, definition: Definition,
                effects: Effects, effectScene: _effectScene);
        _inspector = new WorldInspectorViews(gateway: _gateway, root: _root, state: _state, canvas: _canvas);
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

    internal JsonElement Definition { get; }

    internal JsonElement Map { get; }

    internal JsonElement Effects { get; }

    internal List<Node2D> OwnerNodes => _canvas.Owners;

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
        result._inspector.Chrome.AttachInspector();
        result._inspector.SelectInspector(id: id);
        return result;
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
        WorldJson.Require(valid: !_state.Closed && !_attached, code: "WORLD_ATTACH_STATE");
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
        WorldJson.Require(valid: Definition.GetProperty(propertyName: "samples").EnumerateArray().Any(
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
                && Math.Abs(value: y) <= 1024 && Definition.GetProperty(propertyName: "projectileContacts")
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
        if (!_state.Closed)
        {
            if (_state.Inspector)
            {
                _state.Closed = true;
                _inspector.Chrome.CloseInspector();
                return;
            }

            _state.Closed = true;
            Cancel();
            Retire();
        }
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
        JsonElement sample = WorldJson.Find(rows: Definition.GetProperty(propertyName: "samples"), key: "id",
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

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly WorldCanvas _canvas;
    private readonly WorldMapScene _mapScene;
    private readonly WorldPortalScene _portalScene;
    private readonly WorldEffectScene _effectScene;
    private readonly WorldInspectorState _state;
    private readonly WorldInspectorViews _inspector;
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
        _inspector = new WorldInspectorViews(gateway: _gateway, root: _root, state: _state, canvas: _canvas);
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
        WorldJson.Require(valid: !_state.Closed && _attached && GodotObject.IsInstanceValid(instance: _root)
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
