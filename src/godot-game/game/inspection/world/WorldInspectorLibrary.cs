using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.World;

/// <summary>Projects the library building and library world views of a world inspector.</summary>
internal sealed class WorldInspectorLibrary
{
    internal WorldInspectorLibrary(MainThreadGateway gateway, Node2D root, WorldInspectorState state,
            WorldInspectorChrome chrome, WorldCanvas canvas, WorldInspectorViews host)
    {
        _gateway = gateway;
        _root = root;
        _state = state;
        _chrome = chrome;
        _canvas = canvas;
        _host = host;
    }

    internal static bool InspectorLibraryBuilding(string id)
    {
        return id is "BL-10" or "BL-11" or "BL-12" or "BL-13" or "BL-14";
    }

    internal void ProjectLibraryBuilding()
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
        _host.PopulateInspectorStates();
    }

    internal void SelectLibraryBuilding(string state)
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

    internal void ProjectLibraryWorld(Node2D content)
    {
        _gateway.RequireThread();
        _state.View = WorldPreview.Open(root: content, gateway: _gateway, read: _state.Read);
        _state.View.Attach();
        _state.States = _state.ActiveId switch
        {
            "BL-15" => ["rally.refuge", "rally.expanded", "rally.wall-lost"],
            "BL-16" => [.. _state.View.Definition.GetProperty(propertyName: "samples").EnumerateArray()
                    .Select(selector: row => WorldJson.Text(row: row, name: "id")).Where(predicate: id => id.StartsWith(
                            value: "portal.", comparisonType: StringComparison.Ordinal))],
            "FX-11" => [.. _state.View.Effects.GetProperty(propertyName: "effects").EnumerateArray()
                    .Where(predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "obligation"),
                            right: _state.ActiveId))
                    .Select(selector: row => "effect:" + WorldJson.Text(row: row, name: "id")),
                .. _state.View.Effects.GetProperty(propertyName: "materialProfiles").EnumerateArray()
                        .Select(selector: row => "material:" + WorldJson.Text(row: row, name: "id"))],
            _ => [.. _state.View.Effects.GetProperty(propertyName: "effects").EnumerateArray()
                    .Where(predicate: row => WorldJson.Same(left: WorldJson.Text(row: row, name: "obligation"),
                            right: _state.ActiveId))
                    .Select(selector: row => "effect:" + WorldJson.Text(row: row, name: "id"))],
        };
        WorldJson.Require(valid: _state.States.Length > 0, code: "WORLD_LIBRARY_EMPTY " + _state.ActiveId);
        _host.PopulateInspectorStates();
    }

    internal void FilterLibraryWorld(string state)
    {
        _gateway.RequireThread();
        if (_state.View is null || (_state.ActiveId is not "BL-15" and not "BL-16"
                && !_state.ActiveId.StartsWith(value: "FX-", comparisonType: StringComparison.Ordinal)))
        {
            return;
        }
        string[] rallies = [.. _state.View.Map.GetProperty(propertyName: "rallies").EnumerateArray()
                .Select(selector: row => WorldJson.Text(row: row, name: "id"))];
        foreach (CanvasItem node in _root.GetNode(path: InspectorBody + "Art/Content").FindChildren(
                pattern: "*", type: "CanvasItem", recursive: true, owned: false).OfType<CanvasItem>())
        {
            if (_state.View.OwnerNodes.Any(predicate: owner => ReferenceEquals(objA: owner, objB: node)))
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
                node.Modulate = _canvas.ReadColor(row: WorldJson.Find(rows: _state.View.Effects.GetProperty(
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

    private const string InspectorBody = WorldInspectorChrome.InspectorBody;

    private readonly MainThreadGateway _gateway;
    private readonly Node2D _root;
    private readonly WorldInspectorState _state;
    private readonly WorldInspectorChrome _chrome;
    private readonly WorldCanvas _canvas;
    private readonly WorldInspectorViews _host;

    private void ProjectLibrarySites(Node2D content)
    {
        _gateway.RequireThread();
        if (_state.ActiveId is not "BL-10")
        {
            return;
        }
        var source = WorldPreview.Open(root: content, gateway: _gateway, read: _state.Read);
        JsonElement map = source.Map;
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
}
