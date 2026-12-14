using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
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
        _definition = definition;
        WorldChecks.ValidateBindings(definition: _definition, read: read);
        _world = WorldJson.Read(read: read, file: "content/packs/world.json", id: "world");
        _map = WorldJson.Read(read: read, file: "content/world/map.json", id: "world-map");
        _effects = WorldJson.Read(read: read, file: "content/packs/effects-portals.json", id: "effects-portals");
        _common = WorldJson.Read(read: read, file: "content/packs/common.json", id: "common");
        _audioEvents = WorldJson.Read(read: read, file: "content/audio/events.json", id: "sound-events");
        var checks = new WorldChecks(definition: _definition, world: _world, map: _map, effects: _effects,
                common: _common, audioEvents: _audioEvents);
        checks.Validate(read: read);
    }

    internal long Epoch => _epoch;

    internal double Time => _time;

    internal string Sample => _sample;

    internal int EventCount => _events;

    internal int TransientCount => _transients.Count;

    internal string ActiveId => _activeId;

    internal string InspectorStatus => _inspectorStatus;

    internal long SelectionEpoch => _selectionEpoch;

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
        if (!InspectorAccepts(completionEpoch: epoch, currentEpoch: _selectionEpoch, completionId: id,
                currentId: _activeId, accepting: !_closed))
        {
            return false;
        }

        _inspectorStatus = status;
        ShowInspector();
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
        result.AttachInspector();
        result.SelectInspector(id: id);
        return result;
    }

    internal void SelectInspector(string id)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: _inspector && !_closed && InspectorHandles(id: id), code: "WORLD_INSPECTOR_ID");
        RetireInspector();
        _selectionEpoch = NextInspectorEpoch(previous: _selectionEpoch);
        long epoch = _selectionEpoch;
        _activeId = id;
        _inspectorStatus = "Loading";
        ShowInspector();
        try
        {
            ProjectInspector();
            CompleteInspector(epoch: epoch, id: id,
                    status: "Populated — authored view; pack adoption and acceptance pending");
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException)
        {
            RetireInspector();
            _inspectorStatus = "Error — " + id + " — " + error.Message + "; choose another resource or Recheck";
        }

        ShowInspector();
    }

    internal void ResetInspector()
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: _inspector && !_closed, code: "WORLD_INSPECTOR_CLOSED");
        _restoringInspector = true;
        SelectInspector(id: _activeId);
        _restoringInspector = false;
    }

    internal void TransformInspector(float pan, float zoom)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: !_closed && float.IsFinite(f: pan) && pan is >= -2560 and <= 2560
                && zoom is 1 or 2 or 4 or 8, code: "WORLD_VIEW_TRANSFORM");
        _pan = pan;
        _zoom = zoom;
        _choices[_activeId + ".pan"] = pan.ToString(provider: CultureInfo.InvariantCulture);
        _choices[_activeId + ".zoom"] = zoom.ToString(provider: CultureInfo.InvariantCulture);
        _root.GetNode<HSlider>(path: InspectorBody + "Choices/Pan").SetValueNoSignal(value: pan);
        _root.GetNode<OptionButton>(path: InspectorBody + "Choices/Zoom").Select(idx: (int)Math.Log2(x: zoom));
        TransformInspectorArt();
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
        _worldAtlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                path: "res://assets/world/environment.png"))
                ?? throw new InvalidDataException(message: "WORLD_ATLAS_MISSING");
        _effectAtlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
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
        if (epoch != _epoch)
        {
            return false;
        }

        Effect(id: effect);
        WorldJson.Require(valid: ValidSource(source: source) && float.IsFinite(f: originX) && float.IsFinite(f: originY)
                && float.IsFinite(f: targetX) && float.IsFinite(f: targetY)
                && Math.Abs(value: originX) <= 2560 && Math.Abs(value: targetX) <= 2560
                && Math.Abs(value: originY) <= 1024 && Math.Abs(value: targetY) <= 1024,
                code: "WORLD_EFFECT_ORIGIN");
        if (_transients.Count >= 24
                || _transients.Count(predicate: item => WorldJson.Same(left: item.Id, right: effect)) >= 4)
        {
            return false;
        }

        _transients.Add(item: new EffectState(id: effect, source: source, started: _time,
                originX: originX, originY: originY, targetX: targetX, targetY: targetY, contacted: false));
        _events++;
        Project();
        return true;
    }

    internal bool Contact(float x, float y, string material, long epoch)
    {
        _gateway.RequireThread();
        RequireActive();
        if (epoch != _epoch)
        {
            return false;
        }

        WorldJson.Require(valid: float.IsFinite(f: x) && float.IsFinite(f: y) && Math.Abs(value: x) <= 2560
                && Math.Abs(value: y) <= 1024 && _definition.GetProperty(propertyName: "projectileContacts")
                        .EnumerateArray().Any(
                                predicate: item => WorldJson.Same(left: item.GetString(), right: material)),
                code: "WORLD_CONTACT");
        int index = _transients.FindLastIndex(match: item => !item.Contacted
                && WorldJson.Same(left: WorldJson.Text(row: Effect(id: item.Id), name: "kind"), right: "projectile"));
        if (index < 0)
        {
            return false;
        }

        EffectState shot = _transients[index];
        _transients.RemoveAt(index: index);
        string effect = WorldJson.Same(left: shot.Id, right: "spit.projectile")
                ? "spit.splash" : "arrow.contact." + material;
        _transients.Add(item: new EffectState(id: effect, source: shot.Source, started: _time,
                originX: x, originY: y, targetX: x, targetY: y, contacted: false));
        _events++;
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
        _transients.RemoveAll(match: item => _time - item.Started >= WorldJson.Number(row: Effect(id: item.Id),
                name: "duration"));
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
            if (_inspector)
            {
                CloseInspector();
                return;
            }

            _closed = true;
            Cancel();
            Retire();
        }
    }

    private const string InspectorBody = "InspectorScroll/Body/";

    private readonly Func<string, byte[]?> _read = _ => null;
    private readonly Dictionary<string, string> _choices = new(comparer: StringComparer.Ordinal);
    private readonly WorldItemScenes? _itemScenes;
    private JsonElement _fixture;
    private readonly bool _inspector;
    private WorldPreview? _worldView;
    private BuildingPreview? _building;
    private Control? _item;
    private string _activeId = "";
    private string _inspectorStatus = "Empty — choose a resource";
    private string[] _inspectorStates = [];
    private long _selectionEpoch;
    private float _pan;
    private float _zoom = 1;
    private int _viewLight = -1;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _definition;
    private readonly JsonElement _world;
    private readonly JsonElement _map;
    private readonly JsonElement _effects;
    private readonly JsonElement _common;
    private readonly JsonElement _audioEvents;
    private readonly List<EffectState> _transients = [];
    private readonly List<Resource> _resources = [];
    private readonly List<Node2D> _owners = [];
    private Texture2D? _worldAtlas;
    private Texture2D? _effectAtlas;
    private bool _closed;
    private bool _attached;
    private bool _restoringInspector;
    private double _time;
    private long _epoch;
    private int _events;
    private string _sample = "portal.closed";
    private static long _nextEpoch;
    private static long _nextInspectorEpoch;

    private WorldPreview(Node2D root, MainThreadGateway gateway, Func<string, byte[]?> read,
            Dictionary<string, string> choices, WorldItemScenes itemScenes)
    {
        _root = root;
        _gateway = gateway;
        _read = read;
        _choices = choices;
        _itemScenes = itemScenes;
        _gateway.RequireThread();
        _inspector = true;
    }

    private void TransformInspectorArt()
    {
        _gateway.RequireThread();
        if (_item is not null)
        {
            AnimationPlayer player = _item.GetNode<AnimationPlayer>(path: "ZoomPlayer");
            player.Play(name: "zoom" + _zoom.ToString(provider: CultureInfo.InvariantCulture));
            player.Seek(seconds: 0, update: true);
            player.Pause();
            InspectorArt().Position = new Vector2(x: -_pan * _zoom, y: 0);
        }
        else if (_building is not null)
        {
            OptionButton control = _root.GetNode<OptionButton>(path: InspectorBody + "Art/Content/Controls/Zoom");
            control.Select(idx: (int)Math.Log2(x: _zoom));
            control.EmitSignal(signal: OptionButton.SignalName.ItemSelected, (long)control.Selected);
            InspectorArt().Position = new Vector2(x: (50 - _pan) * _zoom, y: 20 * _zoom);
        }
        else if (_worldView is not null)
        {
            Node2D content = InspectorArt();
            content.Position = new Vector2(x: 280 - _pan * _zoom, y: 280);
            content.Scale = new Vector2(x: _zoom, y: _zoom);
        }
    }

    private void AttachInspector()
    {
        _gateway.RequireThread();
        var scroll = new ScrollContainer
        {
            Name = "InspectorScroll",
            FollowFocus = true,
            Position = new Vector2(x: 0, y: 0),
            Size = new Vector2(x: 720, y: 360)
        };
        _root.AddChild(node: scroll);
        var body = new VBoxContainer { Name = "Body", CustomMinimumSize = new Vector2(x: 680, y: 0) };
        scroll.AddChild(node: body);
        var identity = new TextEdit
        {
            Name = "Identity",
            Editable = false,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            CustomMinimumSize = new Vector2(x: 640, y: 96)
        };
        body.AddChild(node: identity);
        var choices = new HFlowContainer { Name = "Choices" };
        body.AddChild(node: choices);
        AddInspectorChoice(parent: choices, name: "CurrentState", values: []);
        AddInspectorChoice(parent: choices, name: "Portal", values: ["All portals", "left.portal.1", "left.portal.2",
            "left.portal.3", "right.portal.1", "right.portal.2", "right.portal.3"]);
        AddInspectorChoice(parent: choices, name: "Light", values: ["Day", "Night", "Firelight"]);
        AddInspectorChoice(parent: choices, name: "Zoom", values: ["1x", "2x", "4x", "8x"]);
        var pan = new HSlider
        {
            Name = "Pan",
            MinValue = -2560,
            MaxValue = 2560,
            Step = 8,
            CustomMinimumSize = new Vector2(x: 320, y: 48)
        };
        choices.AddChild(node: pan);
        pan.ValueChanged += PanInspector;
        var reset = new Button
        {
            Name = "Reset",
            Text = "Reset current preview",
            CustomMinimumSize = new Vector2(x: 0, y: 48)
        };
        choices.AddChild(node: reset);
        reset.Pressed += ResetInspector;
        var step = new Button { Name = "Step", Text = "Advance 0.125s", CustomMinimumSize = new Vector2(x: 0, y: 48) };
        choices.AddChild(node: step);
        step.Pressed += StepInspector;
        var art = new ScrollContainer
        {
            Name = "Art",
            FollowFocus = true,
            CustomMinimumSize = new Vector2(x: 680, y: 420)
        };
        body.AddChild(node: art);
    }

    private void AddInspectorChoice(Node parent, string name, IEnumerable<string> values)
    {
        _gateway.RequireThread();
        var choice = new OptionButton
        {
            Name = name,
            CustomMinimumSize = new Vector2(x: 120, y: 48),
            TooltipText = name
        };
        parent.AddChild(node: choice);
        foreach (string value in values)
        {
            choice.AddItem(label: value);
        }

        choice.ItemSelected += name switch
        {
            "CurrentState" => StateInspector,
            "Portal" => PortalInspector,
            "Light" => LightInspector,
            _ => ZoomInspector,
        };
    }

    private void CloseInspector()
    {
        _gateway.RequireThread();
        _closed = true;
        _selectionEpoch++;
        Node choices = _root.GetNode(path: InspectorBody + "Choices");
        foreach (string name in new[] { "CurrentState", "Portal", "Light", "Zoom" })
        {
            choices.GetNode<OptionButton>(path: name).ItemSelected -= name switch
            {
                "CurrentState" => StateInspector,
                "Portal" => PortalInspector,
                "Light" => LightInspector,
                _ => ZoomInspector,
            };
        }
        choices.GetNode<HSlider>(path: "Pan").ValueChanged -= PanInspector;
        choices.GetNode<Button>(path: "Reset").Pressed -= ResetInspector;
        choices.GetNode<Button>(path: "Step").Pressed -= StepInspector;
        RetireInspector();
        _root.SetMeta(name: "closed", value: true);
    }

    private byte[] InspectorBytes(string file)
    {
        JsonElement binding = WorldJson.Find(rows: _fixture.GetProperty(propertyName: "bindings"), key: "file",
                value: file);
        byte[] value = _read(arg: file) ?? throw new InvalidDataException(message: "WORLD_INSPECTOR_MISSING " + file);
        WorldJson.Require(valid: value.Length is > 0 and <= 4194304 && WorldJson.Same(left: Convert.ToHexStringLower(
                inArray: SHA256.HashData(source: value)), right: WorldJson.Text(row: binding, name: "sha256")),
                code: "WORLD_INSPECTOR_HASH " + file);
        return value;
    }

    private JsonElement InspectorDocument(string file, string id)
    {
        return WorldJson.Read(read: InspectorBytes, file: file, id: id);
    }

    private void ProjectInspector()
    {
        _gateway.RequireThread();
        _fixture = WorldJson.Read(read: _read, file: "content/fixtures/world-states.json", id: "world-states");
        if (_activeId.StartsWith(value: "IT-", comparisonType: StringComparison.Ordinal))
        {
            ProjectInspectorItem();
            RestoreInspectorChoices();
            return;
        }

        var content = new Node2D { Name = "Content" };
        _root.GetNode(path: InspectorBody + "Art").AddChild(node: content);
        if (InspectorLibraryBuilding(id: _activeId))
        {
            ProjectLibraryBuilding();
            RestoreInspectorChoices();
            return;
        }
        if (_activeId.StartsWith(value: "BL-", comparisonType: StringComparison.Ordinal))
        {
            if (_activeId is "BL-15" or "BL-16")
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

        if (_activeId.StartsWith(value: "FX-", comparisonType: StringComparison.Ordinal))
        {
            ProjectLibraryWorld(content: content);
            RestoreInspectorChoices();
            return;
        }
        _worldView = Open(root: content, gateway: _gateway, read: _read);
        _worldView.Attach();
        _inspectorStates = _activeId is "world.effects" ? [.. _worldView._effects.GetProperty(propertyName: "effects")
                .EnumerateArray().Select(selector: row => "effect:" + WorldJson.Text(row: row, name: "id"))]
                : [.. _worldView._definition.GetProperty(propertyName: "samples").EnumerateArray()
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
        string[] kinds = _activeId is "BL-13" or "BL-14" ? ["main"]
                : _activeId is "BL-10" ? ["wall", "tower"] : ["main", "wall", "tower"];
        foreach (string kind in kinds)
        {
            bool main = kind is "main";
            JsonElement assemblies = InspectorDocument(file: "content/world/" + (main ? "main" : "defense")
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

        _inspectorStates = _activeId is "BL-12" ? [.. states.OrderByDescending(keySelector: state => state.Contains(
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
        JsonElement art = InspectorDocument(file: "content/packs/" + (main ? "main-buildings" : "defenses")
                + ".json", id: main ? "main-buildings" : "defenses");
        JsonElement assemblies = InspectorDocument(file: "content/world/" + (main ? "main" : "defense")
                + "-assemblies.json", id: main ? "main-assemblies" : "defense-assemblies");
        JsonElement access = InspectorDocument(file: "content/packs/" + (main ? "camp-access" : "guards")
                + ".json", id: main ? "camp-access" : "guards");
        JsonElement samples = assemblies.GetProperty(propertyName: "samples");
        WorldJson.Require(valid: tier is >= 1 and <= 3 && sampleIndex >= 0 && sampleIndex < samples.GetArrayLength(),
                code: "WORLD_LIBRARY_BUILDING_STATE");
        JsonElement sample = samples[sampleIndex];
        WorldJson.Require(valid: WorldJson.Same(left: WorldJson.Text(row: sample, name: "label"), right: pieces[3]),
                code: "WORLD_LIBRARY_BUILDING_STATE");
        _building?.Detach();
        Node2D content = _root.GetNode<Node2D>(path: InspectorBody + "Art/Content");
        foreach (Node child in content.GetChildren())
        {
            content.RemoveChild(node: child);
            child.QueueFree();
        }
        _building = main ? new BuildingPreview(root: content, gateway: _gateway, art: art, assemblies: assemblies,
                access: access, identity: _activeId) : new BuildingPreview(root: content, gateway: _gateway,
                        art: art, assemblies: assemblies, guards: access, identity: _activeId, read: _read);
        _building.Attach();
        OptionButton selector = content.GetNode<OptionButton>(path: "Controls/Tier");
        selector.Select(idx: pieces[0] is "tower" ? tier + 2 : tier - 1);
        selector.EmitSignal(signal: OptionButton.SignalName.ItemSelected, (long)selector.Selected);
        _building.Restore(completedTier: tier, requestedTier: WorldJson.Text(row: sample, name: "work") is "upgrade"
                ? Math.Min(val1: 3, val2: tier + 1) : tier, progress: WorldJson.Number(row: sample, name: "progress"),
                defeated: main ? WorldJson.Text(row: sample, name: "visual") is "defeated"
                        : sample.GetProperty(propertyName: "defeated").GetBoolean());
        _building.SelectSample(index: sampleIndex);
        ProjectLibrarySites(content: content);
        _root.SetMeta(name: "library_view", value: JsonSerializer.Serialize(value: new
        {
            id = _activeId,
            state,
            kind = pieces[0],
            tier,
            sample = pieces[3],
            epoch = _selectionEpoch,
            source = _activeId is "BL-10" ? "content/world/map.json"
                    : main ? "content/world/main-assemblies.json" : "content/world/defense-assemblies.json",
        }));
    }

    private void ProjectLibrarySites(Node2D content)
    {
        _gateway.RequireThread();
        if (_activeId is not "BL-10")
        {
            return;
        }
        WorldPreview source = Open(root: content, gateway: _gateway, read: _read);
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
        _worldView = Open(root: content, gateway: _gateway, read: _read);
        _worldView.Attach();
        _inspectorStates = _activeId switch
        {
            "BL-15" => ["rally.refuge", "rally.expanded", "rally.wall-lost"],
            "BL-16" => [.. _worldView._definition.GetProperty(propertyName: "samples").EnumerateArray()
                    .Select(selector: row => WorldJson.Text(row: row, name: "id")).Where(predicate: id => id.StartsWith(
                            value: "portal.", comparisonType: StringComparison.Ordinal))],
            "FX-11" => [.. _worldView._effects.GetProperty(propertyName: "effects").EnumerateArray()
                    .Where(predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "obligation"),
                            right: _activeId))
                    .Select(selector: row => "effect:" + WorldJson.Text(row: row, name: "id")),
                .. _worldView._effects.GetProperty(propertyName: "materialProfiles").EnumerateArray()
                        .Select(selector: row => "material:" + WorldJson.Text(row: row, name: "id"))],
            _ => [.. _worldView._effects.GetProperty(propertyName: "effects").EnumerateArray()
                    .Where(predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "obligation"),
                            right: _activeId))
                    .Select(selector: row => "effect:" + WorldJson.Text(row: row, name: "id"))],
        };
        WorldJson.Require(valid: _inspectorStates.Length > 0, code: "WORLD_LIBRARY_EMPTY " + _activeId);
        PopulateInspectorStates();
    }

    private void FilterLibraryWorld(string state)
    {
        _gateway.RequireThread();
        if (_worldView is null || (_activeId is not "BL-15" and not "BL-16"
                && !_activeId.StartsWith(value: "FX-", comparisonType: StringComparison.Ordinal)))
        {
            return;
        }
        string[] rallies = [.. _worldView._map.GetProperty(propertyName: "rallies").EnumerateArray()
                .Select(selector: row => WorldJson.Text(row: row, name: "id"))];
        foreach (CanvasItem node in _root.GetNode(path: InspectorBody + "Art/Content").FindChildren(
                pattern: "*", type: "CanvasItem", recursive: true, owned: false).OfType<CanvasItem>())
        {
            if (_worldView._owners.Any(predicate: owner => ReferenceEquals(objA: owner, objB: node)))
            {
                node.Visible = true;
                continue;
            }
            if (!node.HasMeta(name: "resource_id"))
            {
                continue;
            }
            string id = node.GetMeta(name: "resource_id").AsString();
            node.Visible = _activeId switch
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
                node.Modulate = ReadColor(row: WorldJson.Find(rows: _worldView._effects.GetProperty(
                        propertyName: "materialProfiles"), key: "id", value: state[9..]).GetProperty(
                                propertyName: "tint"));
            }
        }
        _root.SetMeta(name: "library_view", value: JsonSerializer.Serialize(value: new
        {
            id = _activeId,
            state,
            epoch = _selectionEpoch,
            source = _activeId is "BL-15" ? "content/world/map.json" : "content/packs/effects-portals.json",
            eventCount = _worldView.EventCount,
            time = _worldView.Time,
            worldEpoch = _worldView.Epoch,
        }));
    }

    private void RestoreInspectorChoices()
    {
        _gateway.RequireThread();
        TransformInspector(pan: float.Parse(s: _choices.GetValueOrDefault(key: _activeId + ".pan", defaultValue: "0"),
                provider: CultureInfo.InvariantCulture), zoom: float.Parse(s: _choices.GetValueOrDefault(
                        key: _activeId + ".zoom", defaultValue: "1"), provider: CultureInfo.InvariantCulture));
        LightInspector(index: int.Parse(s: _choices.GetValueOrDefault(key: _activeId + ".light", defaultValue: "0"),
                provider: CultureInfo.InvariantCulture));
        _root.GetNode<OptionButton>(path: InspectorBody + "Choices/Portal").Select(idx: int.Parse(
                s: _choices.GetValueOrDefault(key: _activeId + ".portal", defaultValue: "0"),
                provider: CultureInfo.InvariantCulture));
    }

    private void ProjectInspectorItem()
    {
        _gateway.RequireThread();
        int number = int.Parse(s: _activeId.AsSpan(start: 3), provider: CultureInfo.InvariantCulture);
        string pack = number <= 10 ? "items-01-10" : "items-11-24";
        JsonElement definition = InspectorDocument(file: "content/packs/" + pack + ".json", id: pack);
        InspectorBytes(file: WorldJson.Text(row: definition.GetProperty(propertyName: "atlas"), name: "path"));
        string file = "inspection/" + (number <= 10 ? "ItemsWeaponsPreview.tscn" : "ItemsWearablesPreview.tscn");
        InspectorBytes(file: file);
        WorldItemScenes scenes = _itemScenes ?? throw new InvalidOperationException(message: "WORLD_INSPECTOR_OWNER");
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

        _item = scene.Instantiate<Control>();
        _item.CustomMinimumSize = new Vector2(x: 1280, y: 720);
        _root.GetNode(path: InspectorBody + "Art").AddChild(node: _item);
        _item.GetNode<AnimationPlayer>(path: "Selection").Play(name: _activeId);
        _item.GetNode<AnimationPlayer>(path: "Selection").Seek(seconds: 0, update: true);
        JsonElement item = WorldJson.Find(rows: definition.GetProperty(propertyName: "items"), key: "id",
                value: _activeId);
        _inspectorStates = ["Current", .. item.GetProperty(propertyName: "modes").EnumerateArray()
                .Select(selector: row => WorldJson.Text(row: row, name: "node"))];
        PopulateInspectorStates();
    }

    private void ProjectInspectorBuilding()
    {
        _gateway.RequireThread();
        bool main = _activeId is "BL-01" or "BL-02" or "BL-03";
        JsonElement art = InspectorDocument(file: "content/packs/" + (main ? "main-buildings" : "defenses")
                + ".json", id: main ? "main-buildings" : "defenses");
        JsonElement assemblies = InspectorDocument(file: "content/world/" + (main ? "main" : "defense")
                + "-assemblies.json", id: main ? "main-assemblies" : "defense-assemblies");
        JsonElement access = InspectorDocument(file: "content/packs/" + (main ? "camp-access" : "guards")
                + ".json", id: main ? "camp-access" : "guards");
        Node2D content = _root.GetNode<Node2D>(path: InspectorBody + "Art/Content");
        _building = main ? new BuildingPreview(root: content, gateway: _gateway, art: art, assemblies: assemblies,
                access: access, identity: _activeId) : new BuildingPreview(root: content, gateway: _gateway,
                        art: art, assemblies: assemblies, guards: access, identity: _activeId, read: _read);
        _building.Attach();
        int number = int.Parse(s: _activeId.AsSpan(start: 3), provider: CultureInfo.InvariantCulture);
        OptionButton tier = content.GetNode<OptionButton>(path: "Controls/Tier");
        tier.Select(idx: main ? number - 1 : number - 4);
        tier.EmitSignal(signal: OptionButton.SignalName.ItemSelected, (long)tier.Selected);
        _inspectorStates = [.. assemblies.GetProperty(propertyName: "samples").EnumerateArray()
                .Select(selector: row => WorldJson.Text(row: row, name: "label"))];
        PopulateInspectorStates();
    }

    private void PopulateInspectorStates()
    {
        _gateway.RequireThread();
        OptionButton state = _root.GetNode<OptionButton>(path: InspectorBody + "Choices/CurrentState");
        state.Clear();
        foreach (string id in _inspectorStates)
        {
            state.AddItem(label: id);
        }

        string selected = _choices.GetValueOrDefault(key: _activeId + ".state", defaultValue: _inspectorStates[0]);
        int index = Array.IndexOf(array: _inspectorStates, value: selected);
        state.Select(idx: Math.Max(val1: 0, val2: index));
        bool restoring = _restoringInspector;
        _restoringInspector = true;
        StateInspector(index: state.Selected);
        _restoringInspector = restoring;
    }

    private void StateInspector(long index)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: index >= 0 && index < _inspectorStates.Length && !_closed,
                code: "WORLD_INSPECTOR_STATE");
        string state = _inspectorStates[index];
        _choices[_activeId + ".state"] = state;
        if (InspectorLibraryBuilding(id: _activeId))
        {
            SelectLibraryBuilding(state: state);
            ShowInspector();
            ApplyInspectorLight();
            return;
        }
        if (_worldView is not null)
        {
            _worldView.Restore(sample: state.StartsWith(value: "effect:", comparisonType: StringComparison.Ordinal)
                    || state.StartsWith(value: "material:", comparisonType: StringComparison.Ordinal)
                    ? "portal.closed" : state);
            if (!_restoringInspector && state.StartsWith(value: "effect:", comparisonType: StringComparison.Ordinal))
            {
                _worldView.Trigger(effect: state[7..], source: "friendly", originX: 0, originY: -24,
                        targetX: 64, targetY: -24, epoch: _worldView.Epoch);
            }
            FilterLibraryWorld(state: state);
        }

        RestoreInspectorBuilding(index: (int)index);
        if (_item is not null)
        {
            AnimationPlayer player = _item.GetNode<AnimationPlayer>(path: "State");
            player.Stop();
            ResetInspectorItem();
            if (index > 0)
            {
                player.Play(name: _activeId + "." + state);
                player.Seek(seconds: 0, update: true);
                player.Pause();
            }
        }

        ShowInspector();
        ApplyInspectorLight();
    }

    private void ResetInspectorItem()
    {
        _gateway.RequireThread();
        if (_item is null)
        {
            return;
        }

        int number = int.Parse(s: _activeId.AsSpan(start: 3), provider: CultureInfo.InvariantCulture);
        string pack = number <= 10 ? "items-01-10" : "items-11-24";
        JsonElement definition = InspectorDocument(file: "content/packs/" + pack + ".json", id: pack);
        JsonElement item = WorldJson.Find(rows: definition.GetProperty(propertyName: "items"), key: "id",
                value: _activeId);
        string art = "Groups/" + _activeId.Replace(oldChar: '-', newChar: '_') + "/ArtScroll/Canvas/Art/";
        foreach (JsonElement row in item.GetProperty(propertyName: "components").EnumerateArray())
        {
            _item.GetNode<CanvasItem>(path: art + WorldJson.Text(row: row, name: "node")).Visible = true;
        }

        foreach (JsonElement row in item.GetProperty(propertyName: "modes").EnumerateArray())
        {
            _item.GetNode<CanvasItem>(path: art + WorldJson.Text(row: row, name: "node")).Visible = false;
        }
    }

    private void RestoreInspectorBuilding(int index)
    {
        _gateway.RequireThread();
        if (_building is null)
        {
            return;
        }

        bool main = _activeId is "BL-01" or "BL-02" or "BL-03";
        JsonElement assembly = InspectorDocument(file: "content/world/" + (main ? "main" : "defense")
                + "-assemblies.json", id: main ? "main-assemblies" : "defense-assemblies");
        JsonElement sample = assembly.GetProperty(propertyName: "samples")[index];
        int number = int.Parse(s: _activeId.AsSpan(start: 3), provider: CultureInfo.InvariantCulture);
        int tier = main ? number : (number - 4) % 3 + 1;
        bool defeated = main ? WorldJson.Text(row: sample, name: "visual") is "defeated"
                : sample.GetProperty(propertyName: "defeated").GetBoolean();
        _building.Restore(completedTier: tier, requestedTier: WorldJson.Text(row: sample, name: "work") is "upgrade"
                ? Math.Min(val1: 3, val2: tier + 1) : tier,
                progress: WorldJson.Number(row: sample, name: "progress"), defeated: defeated);
        _building.SelectSample(index: index);
    }

    private void PortalInspector(long index)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: index is >= 0 and <= 6, code: "WORLD_INSPECTOR_PORTAL");
        float pan = index == 0 ? 0 : (index <= 3 ? -1 : 1) * new[] { 800, 1520, 2240 }[(index - 1) % 3];
        _choices[_activeId + ".portal"] = index.ToString(provider: CultureInfo.InvariantCulture);
        TransformInspector(pan: pan, zoom: _zoom);
    }

    private void ZoomInspector(long index)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: index is >= 0 and <= 3, code: "WORLD_VIEW_TRANSFORM");
        TransformInspector(pan: _pan, zoom: 1 << (int)index);
    }

    private void PanInspector(double value)
    {
        _gateway.RequireThread();
        TransformInspector(pan: (float)value, zoom: _zoom);
    }

    private void LightInspector(long index)
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: index is >= 0 and <= 2, code: "WORLD_INSPECTOR_LIGHT");
        _choices[_activeId + ".light"] = index.ToString(provider: CultureInfo.InvariantCulture);
        _root.GetNode<OptionButton>(path: InspectorBody + "Choices/Light").Select(idx: (int)index);
        ApplyInspectorLight();
        ShowInspector();
    }

    private Node2D InspectorArt()
    {
        _gateway.RequireThread();
        return _item is not null ? _item.GetNode<Node2D>(path: "Groups/"
                + _activeId.Replace(oldChar: '-', newChar: '_') + "/ArtScroll/Canvas/Art")
                : _root.GetNode<Node2D>(path: InspectorBody + "Art/Content"
                        + (_building is null ? "" : "/ArtScroll/Content/Art"));
    }

    private void ApplyInspectorLight()
    {
        _gateway.RequireThread();
        int index = int.Parse(s: _choices.GetValueOrDefault(key: _activeId + ".light", defaultValue: "0"),
                provider: CultureInfo.InvariantCulture);
        if (_worldView is not null)
        {
            _worldView._viewLight = index;
            _worldView.Project();
            FilterLibraryWorld(state: _choices.GetValueOrDefault(key: _activeId + ".state", defaultValue: ""));
        }

        if (_building is not null)
        {
            OptionButton control = _root.GetNode<OptionButton>(path: InspectorBody + "Art/Content/Controls/Light");
            control.Select(idx: index == 1 ? 1 : 0);
            control.EmitSignal(signal: OptionButton.SignalName.ItemSelected, (long)control.Selected);
        }

        if (_worldView is not null || _building is not null || _item is not null)
        {
            InspectorArt().Modulate = index switch
            {
                1 => new Color(r: 0.55f, g: 0.65f, b: 0.82f),
                2 => new Color(r: 0.95f, g: 0.82f, b: 0.62f),
                _ => Colors.White,
            };
        }
    }

    private void StepInspector()
    {
        _gateway.RequireThread();
        _worldView?.Advance(elapsedSeconds: 0.125);
        _building?.Tick(delta: 0.125);
        FilterLibraryWorld(state: _choices.GetValueOrDefault(key: _activeId + ".state", defaultValue: ""));
    }

    private void ShowInspector()
    {
        _gateway.RequireThread();
        _root.GetNode<TextEdit>(path: InspectorBody + "Identity").Text = _activeId + "\n" + _inspectorStatus
                + "\n" + _choices.GetValueOrDefault(key: _activeId + ".state", defaultValue: "Choose current state");
        _root.GetNode<TextEdit>(path: InspectorBody + "Identity").Text += "\nView light: "
                + _root.GetNode<OptionButton>(path: InspectorBody + "Choices/Light").Text;
    }

    private void RetireInspector()
    {
        _gateway.RequireThread();
        _worldView?.Close();
        _worldView = null;
        _building?.Detach();
        _building = null;
        foreach (Node child in _root.GetNode(path: InspectorBody + "Art").GetChildren())
        {
            _root.GetNode(path: InspectorBody + "Art").RemoveChild(node: child);
            child.Free();
        }

        _item = null;
    }

    private JsonElement Effect(string id)
    {
        return WorldJson.Find(rows: _effects.GetProperty(propertyName: "effects"), key: "id", value: id);
    }

    private bool ValidSource(string source)
    {
        return source is "friendly" or "enemy" or "tower" or "survivor" or "bloater" or "spitter"
                || _definition.GetProperty(propertyName: "portals").EnumerateArray().Any(
                        predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "id"), right: source));
    }

    private void Cancel()
    {
        _epoch = Interlocked.Increment(location: ref _nextEpoch);
        _time = 0;
        _events = 0;
        _transients.Clear();
    }

    private void RequireActive()
    {
        _gateway.RequireThread();
        WorldJson.Require(valid: !_closed && _attached && GodotObject.IsInstanceValid(instance: _root)
                && (_owners.Count == 0 || (GodotObject.IsInstanceValid(instance: _owners[0])
                        && ReferenceEquals(objA: _owners[0].GetParent(), objB: _root))),
                code: "WORLD_OWNER_CLOSED");
    }

    private void Retire()
    {
        _gateway.RequireThread();
        foreach (Node2D owner in _owners)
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

        _owners.Clear();

        foreach (Resource resource in _resources)
        {
            resource.Dispose();
        }

        _resources.Clear();
    }

    private void Project()
    {
        _gateway.RequireThread();
        RequireActive();
        Retire();
        var owner = new Node2D { Name = "WorldPreview", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        owner.SetMeta(name: "resource_id", value: _sample);
        owner.SetMeta(name: "epoch", value: _epoch);
        _owners.Add(item: owner);
        _root.AddChild(node: owner);
        JsonElement sample = WorldJson.Find(rows: _definition.GetProperty(propertyName: "samples"), key: "id",
                value: _sample);
        ProjectMap(sample: sample);
        ProjectPortals(state: PortalState(sample: sample));
        ProjectMinimap(sample: sample);
        ProjectLoops(sample: sample);
        foreach (EffectState effect in _transients)
        {
            ProjectEffect(effect: effect);
        }
    }

    private void ProjectMap(JsonElement sample)
    {
        _gateway.RequireThread();
        string stock = WorldJson.Text(row: sample, name: "stock"),
                clearing = WorldJson.Text(row: sample, name: "clearing");
        double fraction = WorldJson.Number(row: WorldJson.Find(rows: _map.GetProperty(propertyName: "stockStates"),
                key: "id", value: stock),
                name: "fraction");
        JsonElement state = WorldJson.Find(rows: _map.GetProperty(propertyName: "clearingStates"), key: "id",
                value: clearing);
        JsonElement nodes = _map.GetProperty(propertyName: "native").GetProperty(propertyName: "nodes");
        foreach (JsonElement row in nodes.EnumerateArray())
        {
            string id = WorldJson.Text(row: row, name: "id");
            if (id.Contains(value: ".portal.", comparisonType: StringComparison.Ordinal))
            {
                continue;
            }

            Sprite2D sprite = Sprite(key: WorldJson.Text(row: row, name: "part"), world: true, id: id);
            JsonElement p = row.GetProperty(propertyName: "position");
            sprite.Position = new Vector2(x: p[0].GetSingle(), y: p[1].GetSingle());
            sprite.ZIndex = row.GetProperty(propertyName: "z").GetInt32();
            sprite.Modulate = ReadColor(row: row.GetProperty(propertyName: "color"));
            if (_viewLight < 0 && WorldJson.Same(left: WorldJson.Text(row: sample, name: "lighting"), right: "night"))
            {
                JsonElement tint = _map.GetProperty(propertyName: "lighting")[3].GetProperty(propertyName: "tint");
                sprite.Modulate *= ReadColor(row: tint);
            }

            ProjectMapState(sprite: sprite, id: id, sample: sample, state: state, fraction: fraction);
        }

        ProjectGeometry(state: PortalState(sample: sample));
    }

    private void ProjectMapState(Sprite2D sprite, string id, JsonElement sample, JsonElement state, double fraction)
    {
        _gateway.RequireThread();
        foreach (JsonElement plant in _map.GetProperty(propertyName: "plants").EnumerateArray())
        {
            if (id.StartsWith(value: WorldJson.Text(row: plant, name: "id") + ".stock.",
                    comparisonType: StringComparison.Ordinal))
            {
                int layers = plant.GetProperty(propertyName: "stockLayers").GetArrayLength();
                sprite.Visible = id[^1] - '0' < Math.Ceiling(a: layers * fraction);
            }
        }

        foreach (JsonElement clearing in _map.GetProperty(propertyName: "clearings").EnumerateArray())
        {
            if (id.StartsWith(value: WorldJson.Text(row: clearing, name: "id") + ".",
                    comparisonType: StringComparison.Ordinal))
            {
                sprite.Visible = !state.GetProperty(propertyName: "stump").GetBoolean();
                float angle = state.GetProperty(propertyName: "rotation").GetSingle();
                double duration = WorldJson.Number(row: state, name: "duration");
                angle *= duration > 0 ? (float)Math.Min(val1: 1, val2: _time / duration) : 1;
                int tree = id[^1] - '0';
                JsonElement offset = clearing.GetProperty(propertyName: "trees")[tree].GetProperty(
                        propertyName: "offset");
                float pivot = clearing.GetProperty(propertyName: "x").GetSingle() * 8 + offset[0].GetSingle() * 8;
                var origin = new Vector2(x: pivot, y: 0);
                sprite.Position = origin + (sprite.Position - origin).Rotated(angle: angle);
                sprite.Rotation = angle;
            }
        }

        for (int index = 0; index < 2; index++)
        {
            JsonElement rally = _map.GetProperty(propertyName: "rallies")[index];
            if (id.StartsWith(value: WorldJson.Text(row: rally, name: "id") + ".",
                    comparisonType: StringComparison.Ordinal))
            {
                JsonElement current = WorldJson.Find(rows: _map.GetProperty(propertyName: "rallySamples"), key: "id",
                        value: WorldJson.Text(row: sample, name: "rally"));
                sprite.Position = new Vector2(x: current.GetProperty(propertyName: "rallies")[index].GetSingle() * 8,
                        y: sprite.Position.Y);
            }
        }
    }

    private void ProjectGeometry(string state)
    {
        _gateway.RequireThread();
        AddCollision(id: "ground.geometry", x: 0, y: 24, width: 5120, height: 48, layer: 1);
        AddCollision(id: "left.edge", x: -2564, y: 0, width: 8, height: 1024, layer: 4);
        AddCollision(id: "right.edge", x: 2564, y: 0, width: 8, height: 1024, layer: 4);
        if (!WorldJson.Same(left: state, right: "ruins"))
        {
            foreach (JsonElement portal in _definition.GetProperty(propertyName: "portals").EnumerateArray())
            {
                AddCollision(id: WorldJson.Text(row: portal, name: "id") + ".blocker",
                        x: portal.GetProperty(propertyName: "x").GetSingle() * 8,
                        y: -232, width: 16, height: 560, layer: 2);
            }
        }

        var navigation = new NavigationPolygon
        {
            Vertices = [new Vector2(x: -2560, y: -8), new Vector2(x: 2560, y: -8),
                new Vector2(x: 2560, y: 0), new Vector2(x: -2560, y: 0)],
            AgentRadius = 0,
        };
        navigation.AddPolygon(polygon: [0, 1, 2, 3]);
        _resources.Add(item: navigation);
        _owners[0].AddChild(node: new NavigationRegion2D { Name = "Navigation", NavigationPolygon = navigation });
        ProjectClearingMarkers();
    }

    private void AddCollision(string id, float x, float y, float width, float height, uint layer)
    {
        _gateway.RequireThread();
        var body = new StaticBody2D { Position = new Vector2(x: x, y: y), CollisionLayer = layer, CollisionMask = 1 };
        body.SetMeta(name: "resource_id", value: id);
        var shape = new RectangleShape2D { Size = new Vector2(x: width, y: height) };
        _resources.Add(item: shape);
        body.AddChild(node: new CollisionShape2D { Shape = shape });
        _owners[0].AddChild(node: body);
    }

    private void ProjectClearingMarkers()
    {
        _gateway.RequireThread();
        JsonElement sample = WorldJson.Find(rows: _definition.GetProperty(propertyName: "samples"), key: "id",
                value: _sample);
        JsonElement state = WorldJson.Find(rows: _map.GetProperty(propertyName: "clearingStates"), key: "id",
                value: WorldJson.Text(row: sample, name: "clearing"));
        bool stump = state.GetProperty(propertyName: "stump").GetBoolean();
        if (!stump && !state.GetProperty(propertyName: "mark").GetBoolean())
        {
            return;
        }

        foreach (JsonElement clearing in _map.GetProperty(propertyName: "clearings").EnumerateArray())
        {
            for (int index = 0; index < 2; index++)
            {
                Sprite2D sprite = Sprite(key: stump ? "stump" : "tree-mark", world: true,
                        id: WorldJson.Text(row: clearing, name: "id") + ".state."
                                + index.ToString(provider: CultureInfo.InvariantCulture));
                JsonElement offset = clearing.GetProperty(propertyName: "trees")[index].GetProperty(
                        propertyName: "offset");
                sprite.Position = new Vector2(x: clearing.GetProperty(propertyName: "x").GetSingle() * 8
                        + offset[0].GetSingle() * 8,
                        y: stump ? -20 : -60);
            }
        }
    }

    private void ProjectPortals(string state)
    {
        _gateway.RequireThread();
        foreach (JsonElement portal in _definition.GetProperty(propertyName: "portals").EnumerateArray())
        {
            string id = WorldJson.Text(row: portal, name: "id");
            float x = portal.GetProperty(propertyName: "x").GetSingle() * 8;
            if (WorldJson.Same(left: state, right: "ruins"))
            {
                ProjectRuin(portal: portal, x: x);
                continue;
            }

            Sprite2D back = Sprite(key: WorldJson.Text(row: portal, name: "back"), world: false, id: id + ".back");
            back.Position = new Vector2(x: x - 22, y: -70);
            back.ZIndex = 1;
            ProjectInterior(id: id, x: x, active: state is not "closed");
            Sprite2D front = Sprite(key: WorldJson.Text(row: portal, name: "front"), world: false, id: id + ".front");
            front.Position = new Vector2(x: x - 24, y: -70);
            front.ZIndex = 5;
            ProjectPortalClip(portal: portal, state: state, x: x);
            if (WorldJson.Same(left: state, right: "warning"))
            {
                ProjectWarning(effect: new EffectState(id: "portal.warning", source: id, started: 0,
                        originX: x, originY: -70, targetX: x, targetY: -70, contacted: false),
                        row: Effect(id: "portal.warning"));
            }
        }
    }

    private void ProjectRuin(JsonElement portal, float x)
    {
        _gateway.RequireThread();
        int index = 0;
        foreach (JsonElement part in portal.GetProperty(propertyName: "debris").EnumerateArray())
        {
            Sprite2D sprite = Sprite(key: part.GetString() ?? string.Empty, world: false,
                    id: WorldJson.Text(row: portal, name: "id") + ".ruin."
                            + index.ToString(provider: CultureInfo.InvariantCulture));
            sprite.Position = new Vector2(x: x - 24 + index * 3, y: -6 - (index % 2) * 3);
            sprite.ZIndex = 3;
            sprite.SetMeta(name: "permanent", value: true);
            sprite.SetMeta(name: "active", value: false);
            sprite.SetMeta(name: "passable", value: true);
            index++;
        }
    }

    private void ProjectInterior(string id, float x, bool active)
    {
        _gateway.RequireThread();
        var shader = new Shader { Code = WorldChecks.PortalShader };
        var material = new ShaderMaterial { Shader = shader };
        material.SetShaderParameter(param: "preview_time", value: (float)_time);
        material.SetShaderParameter(param: "tint",
                value: ReadColor(row: _effects.GetProperty(propertyName: "portalColor")));
        _resources.Add(item: material);
        _resources.Add(item: shader);
        var interior = new Polygon2D
        {
            Polygon = [new Vector2(x: -18, y: -62), new Vector2(x: 18, y: -62), new Vector2(x: 18, y: 0),
                new Vector2(x: -18, y: 0)],
            UV = [new Vector2(x: 0, y: 0), new Vector2(x: 1, y: 0), new Vector2(x: 1, y: 1), new Vector2(x: 0, y: 1)],
            Position = new Vector2(x: x, y: 0),
            Material = material,
            Visible = active,
            ZIndex = 2,
        };
        interior.SetMeta(name: "resource_id", value: id + ".interior");
        _owners[0].AddChild(node: interior);
    }

    private void ProjectPortalClip(JsonElement portal, string state, float x)
    {
        _gateway.RequireThread();
        string clipId = WorldJson.Text(row: _definition.GetProperty(propertyName: "clips"), name: state);
        JsonElement clip = WorldJson.Find(rows: _effects.GetProperty(propertyName: "portalClips"), key: "id",
                value: clipId);
        double length = WorldJson.Number(row: clip, name: "stop");
        double time = clip.GetProperty(propertyName: "loop").GetBoolean() ? _time % length
                : Math.Min(val1: _time, val2: length);
        int index = 0;
        foreach (JsonElement layer in clip.GetProperty(propertyName: "layers").EnumerateArray())
        {
            JsonElement[] keys = [.. layer.GetProperty(propertyName: "keys").EnumerateArray().Where(
                    predicate: key => key.TryGetProperty(propertyName: "sprite", value: out JsonElement sprite)
                            && sprite.ValueKind == JsonValueKind.String)];
            if (keys.Length == 0)
            {
                continue;
            }

            JsonElement key = keys.Last(predicate: row => WorldJson.Number(row: row, name: "time") <= time + 0.000001);
            string partKey = WorldJson.Text(row: key, name: "sprite");
            JsonElement part = WorldJson.Part(pack: _effects, key: partKey);
            Sprite2D sprite = Sprite(key: partKey, world: false, id: WorldJson.Text(row: portal, name: "id") + ".clip."
                    + index.ToString(provider: CultureInfo.InvariantCulture));
            JsonElement registration = part.GetProperty(propertyName: "registration").GetProperty(
                    propertyName: "offsetTopLeftExact");
            sprite.Position = new Vector2(x: x + registration[0].GetSingle(), y: registration[1].GetSingle()
                    - part.GetProperty(propertyName: "registration").GetProperty(propertyName: "logicalRect")
                            .GetProperty(propertyName: "height").GetSingle());
            sprite.ZIndex = 3;
            sprite.SetMeta(name: "clip_id", value: clipId);
            sprite.SetMeta(name: "sample_time", value: time);
            ProjectAnimation(layer: layer, sprite: sprite, length: length, id: clipId + "." + index.ToString(
                    provider: CultureInfo.InvariantCulture));
            index++;
        }
    }

    private void ProjectAnimation(JsonElement layer, Sprite2D sprite, double length, string id)
    {
        _gateway.RequireThread();
        var animation = new Animation { Length = (float)length };
        int track = animation.AddTrack(type: Animation.TrackType.Value);
        animation.TrackSetPath(trackIdx: track, path: ".:texture");
        animation.ValueTrackSetUpdateMode(trackIdx: track, mode: Animation.UpdateMode.Discrete);
        foreach (JsonElement key in layer.GetProperty(propertyName: "keys").EnumerateArray())
        {
            if (key.TryGetProperty(propertyName: "sprite", value: out JsonElement value)
                    && value.ValueKind == JsonValueKind.String)
            {
                animation.TrackInsertKey(trackIdx: track, time: WorldJson.Number(row: key, name: "time"),
                        key: Texture(key: value.GetString() ?? string.Empty, world: false));
            }
        }

        _resources.Add(item: animation);
        sprite.SetMeta(name: "native_animation", value: animation);
        sprite.SetMeta(name: "animation_id", value: id);
    }

    private void ProjectMinimap(JsonElement sample)
    {
        _gateway.RequireThread();
        JsonElement reveal = WorldJson.Find(
                rows: _map.GetProperty(propertyName: "reveal").GetProperty(propertyName: "samples"),
                key: "id", value: WorldJson.Text(row: sample, name: "reveal"));
        foreach (JsonElement portal in _map.GetProperty(propertyName: "portals").EnumerateArray())
        {
            double x = WorldJson.Number(row: portal, name: "x");
            bool known = reveal.GetProperty(propertyName: "explored").EnumerateArray().Any(
                    predicate: range => range[0].GetDouble() <= x && range[1].GetDouble() >= x);
            if (known)
            {
                bool destroyed = reveal.GetProperty(propertyName: "destroyedPortals").EnumerateArray().Any(
                        predicate: id => WorldJson.Same(left: id.GetString(),
                                right: WorldJson.Text(row: portal, name: "id")));
                Sprite2D sprite = Sprite(key: destroyed ? "portal-map-ruin" : "portal-map", world: true,
                        id: "minimap." + WorldJson.Text(row: portal, name: "id"));
                sprite.Position = new Vector2(x: (float)x, y: 160);
            }
        }

        foreach (JsonElement player in reveal.GetProperty(propertyName: "players").EnumerateArray())
        {
            Sprite2D sprite = Sprite(key: "pointer-map", world: true,
                    id: "minimap." + WorldJson.Text(row: player, name: "id"));
            sprite.Position = new Vector2(x: player.GetProperty(propertyName: "x").GetSingle(), y: 160);
            sprite.Modulate = ReadColor(row: player.GetProperty(propertyName: "color"));
            sprite.SetMeta(name: "player_number", value: player.GetProperty(propertyName: "number").GetInt32());
            sprite.SetMeta(name: "player_shape", value: WorldJson.Text(row: player, name: "shape"));
            sprite.SetMeta(name: "player_name", value: WorldJson.Text(row: player, name: "name"));
        }

        foreach (JsonElement id in reveal.GetProperty(propertyName: "knownDefenses").EnumerateArray())
        {
            JsonElement site = _map.GetProperty(propertyName: "walls").EnumerateArray().Concat(
                    second: _map.GetProperty(propertyName: "towers").EnumerateArray()).Single(
                            predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "id"),
                                    right: id.GetString()));
            Sprite2D sprite = Sprite(key: "tree-mark", world: true, id: "minimap." + id.GetString());
            sprite.Position = new Vector2(x: site.GetProperty(propertyName: "x").GetSingle(), y: 160);
        }
    }

    private void ProjectLoops(JsonElement sample)
    {
        _gateway.RequireThread();
        foreach (JsonElement loop in sample.GetProperty(propertyName: "loops").EnumerateArray())
        {
            string id = loop.GetString() ?? string.Empty;
            ProjectEffect(effect: new EffectState(id: id, source: "survivor", started: 0, originX: 0,
                    originY: -8, targetX: 0, targetY: -8, contacted: false));
        }

        if (sample.GetProperty(propertyName: "loops").EnumerateArray().Any(
                predicate: row => WorldJson.Same(left: row.GetString(), right: "fire.loop")))
        {
            var gradient = new Gradient();
            gradient.SetColor(point: 0, color: new Color(r: 1, g: 1, b: 1, a: 1));
            gradient.SetColor(point: 1, color: new Color(r: 0, g: 0, b: 0, a: 0));
            var texture = new GradientTexture2D
            {
                Gradient = gradient,
                Width = 64,
                Height = 64,
                Fill = GradientTexture2D.FillEnum.Radial
            };
            _resources.Add(item: texture);
            _resources.Add(item: gradient);
            var light = new PointLight2D
            {
                Texture = texture,
                Energy = 0.7f,
                Color = new Color(r: 1, g: 0.65f, b: 0.28f),
                Position = new Vector2(x: 0, y: -12)
            };
            light.SetMeta(name: "resource_id", value: "current.firelight");
            _owners[0].AddChild(node: light);
        }
    }

    private void ProjectEffect(EffectState effect)
    {
        _gateway.RequireThread();
        JsonElement row = Effect(id: effect.Id);
        double age = _time - effect.Started;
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
            Sprite2D sprite = Sprite(key: WorldJson.Text(row: row, name: "part"), world: false,
                    id: "effect." + effect.Id + "." + _events.ToString(provider: CultureInfo.InvariantCulture));
            sprite.Modulate = ReadColor(row: row.GetProperty(propertyName: "color"));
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

    private void ProjectParticles(EffectState effect, JsonElement row, double age)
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
            Texture = Texture(key: WorldJson.Text(row: row, name: "part"), world: false),
            Position = new Vector2(x: effect.OriginX, y: effect.OriginY),
            Direction = new Vector2(x: 0, y: -1),
            Spread = 45,
            InitialVelocityMin = 6,
            InitialVelocityMax = row.GetProperty(propertyName: "speedPixelsPerSecond").GetSingle(),
            Gravity = new Vector2(x: 0, y: row.GetProperty(propertyName: "gravityPixelsPerSecondSquared").GetSingle()),
            Color = ReadColor(row: row.GetProperty(propertyName: "color")),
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
        _resources.Add(item: material);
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
        _owners[0].AddChild(node: particles);
        particles.RequestParticlesProcess(processTime: (float)(loop ? age % lifetime
                : Math.Min(val1: age, val2: lifetime)));
    }

    private void ProjectWarning(EffectState effect, JsonElement row)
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
        _owners[0].AddChild(node: canvas);
        if (WorldJson.Same(left: WorldJson.Text(row: row, name: "kind"), right: "marker"))
        {
            Sprite2D marker = Sprite(key: WorldJson.Text(row: row, name: "part"), world: false,
                    id: "effect." + effect.Id + ".marker");
            marker.Position = new Vector2(x: effect.OriginX, y: effect.OriginY - 12);
            marker.Modulate = ReadColor(row: row.GetProperty(propertyName: "color"));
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
            _owners[0].AddChild(node: outline);
        }
    }

    private Sprite2D Sprite(string key, bool world, string id)
    {
        _gateway.RequireThread();
        var sprite = new Sprite2D
        {
            Texture = Texture(key: key, world: world),
            Centered = false,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest
        };
        sprite.SetMeta(name: "resource_id", value: id);
        sprite.SetMeta(name: "part", value: key);
        _owners[0].AddChild(node: sprite);
        return sprite;
    }

    private AtlasTexture Texture(string key, bool world)
    {
        _gateway.RequireThread();
        JsonElement part = WorldJson.Part(pack: world ? _world : _effects, key: key);
        JsonElement rect = part.GetProperty(propertyName: "atlasRect");
        var texture = new AtlasTexture
        {
            Atlas = world ? _worldAtlas : _effectAtlas,
            Region = new Rect2(x: rect[0].GetSingle(), y: rect[1].GetSingle(), width: rect[2].GetSingle(),
                    height: rect[3].GetSingle()),
            FilterClip = true
        };
        _resources.Add(item: texture);
        return texture;
    }

    private Color ReadColor(JsonElement row)
    {
        _gateway.RequireThread();
        return new Color(r: row[0].GetSingle(), g: row[1].GetSingle(), b: row[2].GetSingle(), a: row[3].GetSingle());
    }

    private string PortalState(JsonElement sample)
    {
        string state = WorldJson.Text(row: sample, name: "portalState");
        return WorldJson.Same(left: state, right: "destroying")
                && _time >= WorldJson.Number(row: Effect(id: "portal.destroy"), name: "duration") ? "ruins" : state;
    }

    private sealed record EffectState
    {
        internal EffectState(string id, string source, double started, float originX, float originY,
                float targetX, float targetY, bool contacted)
        {
            Id = id;
            Source = source;
            Started = started;
            OriginX = originX;
            OriginY = originY;
            TargetX = targetX;
            TargetY = targetY;
            Contacted = contacted;
        }

        internal string Id { get; init; }
        internal string Source { get; init; }
        internal double Started { get; init; }
        internal float OriginX { get; init; }
        internal float OriginY { get; init; }
        internal float TargetX { get; init; }
        internal float TargetY { get; init; }
        internal bool Contacted { get; init; }
    }

}
