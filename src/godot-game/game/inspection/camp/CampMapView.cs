using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using KingdomZombies.Proofs;
using static KingdomZombies.Inspection.Camp.CampJson;

namespace KingdomZombies.Inspection.Camp;

/// <summary>Projects the shared explored map, its spectator controls, warnings and inspection selector.</summary>
internal sealed class CampMapView
{
    internal CampMapView(Control root, MainThreadGateway gateway, JsonElement data, JsonElement definitions,
            CampWidgets widgets, Func<bool> accepting, Func<long> generation, Action<byte[], long> project,
            Action<string> open)
    {
        _root = root;
        _gateway = gateway;
        _data = data;
        _definitions = definitions;
        _widgets = widgets;
        _accepting = accepting;
        _generation = generation;
        _project = project;
        _open = open;
    }

    internal void MapView(JsonElement state)
    {
        _gateway.RequireThread();
        var panel = new PanelContainer
        {
            Name = "Map",
            Position = new Vector2(x: 24, y: 240),
            Size = new Vector2(x: 1232, y: 456),
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres"))
        };
        _root.AddChild(node: panel);
        _widgets.Own(node: panel);
        panel.SetMeta(name: "resource_id", value: Text(value: state, key: "id"));
        var scroll = new ScrollContainer
        {
            Name = "Scroll",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        var content = new VBoxContainer { Name = "Content" };
        panel.AddChild(node: scroll);
        scroll.AddChild(node: content);
        _widgets.AddLabel(parent: content, name: "Scope",
                text: "Layout example · shared explored map · world continues");
        _widgets.AddLabel(parent: content, name: "Status", text: Text(value: state, key: "reason"));
        MapTerrain(state: state, content: content);
        MapMarkers(state: state, content: content);
        Spectator(state: state, content: content);
        var ordinary = new PanelContainer
        {
            Name = "OrdinaryPanel",
            Position = new Vector2(x: 760, y: 300),
            Size = new Vector2(x: 440, y: 160),
            ZIndex = OrdinaryZ,
            Theme = panel.Theme
        };
        _root.AddChild(node: ordinary);
        _widgets.Own(node: ordinary);
        _widgets.AddLabel(parent: ordinary, name: "Context", text: Text(value: state, key: "ordinaryPanel")
                + " panel open · inspection context · world continues");
        Notifications(state: state);
        MapControls(state: state);
    }

    /// <summary>The layer of the panel that a player has open beside the map.</summary>
    private const int OrdinaryZ = 5;

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _data;
    private readonly JsonElement _definitions;
    private readonly CampWidgets _widgets;
    private readonly Func<bool> _accepting;
    private readonly Func<long> _generation;
    private readonly Action<byte[], long> _project;
    private readonly Action<string> _open;

    private void MapTerrain(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        int from = state.GetProperty(propertyName: "exploredFrom").GetInt32();
        int to = state.GetProperty(propertyName: "exploredTo").GetInt32();
        var viewport = new Control
        {
            Name = "Terrain",
            ClipContents = true,
            CustomMinimumSize = new Vector2(x: 1000, y: Text(value: state, key: "mode") is "expanded"
                    ? 140 : 64),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        content.AddChild(node: viewport);
        var unknown = new ColorRect
        {
            Name = "Unexplored",
            Size = new Vector2(x: 1000, y: 48),
            Color = Color.FromHtml(rgba: "#151C20"),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        viewport.AddChild(node: unknown);
        var revealed = new ColorRect
        {
            Name = "SharedExplored",
            Position = new Vector2(x: (from + 320)
                    * 1000 / 640f, y: 0),
            Size = new Vector2(x: (to - from) * 1000 / 640f, y: 48),
            Color = Color.FromHtml(rgba: "#59714C"),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        viewport.AddChild(node: revealed);
        foreach (string key in new[] { "portals", "defenses", "players" })
        {
            foreach (JsonElement item in state.GetProperty(propertyName: key).EnumerateArray())
            {
                if (key is not "portals" || CampLayouts.PortalVisible(known: item.GetProperty(propertyName: "known")
                        .GetBoolean()))
                {
                    MapPoint(viewport: viewport, item: item, kind: key);
                }
            }
        }

        _widgets.AddLabel(parent: content, name: "Legend", text: "Shared explored " + from.ToString(
                provider: CultureInfo.InvariantCulture) + " to " + to.ToString(provider: CultureInfo.InvariantCulture)
                + " · Dark: unexplored · Portal: active/destroyed · Defense · P1–P4 number/name/shape");
        _widgets.AddLabel(parent: content, name: "Border", text: "Camp border −60 to60 · no unexplored enemy radar");
    }

    private void MapMarkers(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        foreach (string key in new[] { "portals", "defenses", "players" })
        {
            var rows = new VBoxContainer { Name = key };
            content.AddChild(node: rows);
            foreach (JsonElement item in state.GetProperty(propertyName: key).EnumerateArray())
            {
                if (key is "portals"
                        && !CampLayouts.PortalVisible(known: item.GetProperty(propertyName: "known").GetBoolean()))
                {
                    continue;
                }

                string id = Text(value: item, key: "id");
                JsonElement definition = Find(rows: _definitions.GetProperty(propertyName: key), id: id);
                string text = key is "players" ? Text(value: definition, key: "number") + " · "
                        + Text(value: definition, key: "name") + " · " + Text(value: definition, key: "shape")
                        + " · x " + item.GetProperty(propertyName: "x") + " · Quantity "
                        + item.GetProperty(propertyName: "quantity")
                        : key is "portals" ? id + " · " + Text(value: item, key: "state")
                                + " · x " + definition.GetProperty(propertyName: "x")
                                : id + " · x " + item.GetProperty(propertyName: "x") + " · Quantity "
                                        + item.GetProperty(propertyName: "quantity");
                _widgets.AddLabel(parent: rows, name: "Marker", text: text, id: id);
                if (key is "players")
                {
                    var label = (Label)rows.GetChild(idx: rows.GetChildCount() - 1);
                    label.Modulate = Color.FromHtml(rgba: Text(value: definition, key: "color"));
                }
            }
        }
    }

    private void MapPoint(Control viewport, JsonElement item, string kind)
    {
        _gateway.RequireThread();
        string id = Text(value: item, key: "id");
        JsonElement definition = Find(rows: _definitions.GetProperty(propertyName: kind), id: id);
        int x = (kind is "portals" ? definition : item).GetProperty(propertyName: "x").GetInt32();
        var marker = new Control
        {
            Name = "Marker",
            Position = new Vector2(x: (x + 320) * 1000 / 640f, y: 8),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        marker.SetMeta(name: "resource_id", value: id);
        viewport.AddChild(node: marker);
        string shape = kind is "players" ? Text(value: definition, key: "shape") : "square";
        Vector2[] points = shape switch
        {
            "square" => [new(x: 0, y: 0), new(x: 12, y: 0), new(x: 12, y: 12), new(x: 0, y: 12)],
            "triangle" => [new(x: 6, y: 0), new(x: 12, y: 12), new(x: 0, y: 12)],
            "diamond" => [new(x: 6, y: 0), new(x: 12, y: 6), new(x: 6, y: 12), new(x: 0, y: 6)],
            _ => [new(x: 4, y: 0), new(x: 8, y: 0), new(x: 8, y: 4), new(x: 12, y: 4),
                new(x: 12, y: 8), new(x: 8, y: 8), new(x: 8, y: 12), new(x: 4, y: 12),
                new(x: 4, y: 8), new(x: 0, y: 8), new(x: 0, y: 4), new(x: 4, y: 4)]
        };
        marker.AddChild(node: new Polygon2D
        {
            Name = "Shape",
            Polygon = points,
            Antialiased = false,
            Color = kind is "players" ? Color.FromHtml(rgba: Text(value: definition, key: "color"))
                    : Color.FromHtml(rgba: "#F4F2E8")
        });
    }

    private void Spectator(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        JsonElement player = Find(rows: _definitions.GetProperty(propertyName: "players"),
                id: Text(value: state, key: "follow"));
        bool teammates = state.GetProperty(propertyName: "players").GetArrayLength() > 0;
        _widgets.AddLabel(parent: content, name: "Follow", text: teammates ? "Spectator following "
                + Text(value: player, key: "number") + " · " + Text(value: player, key: "name")
                + " · " + Text(value: player, key: "shape") : "No living teammate available to follow.");
        _widgets.AddAction(parent: content, name: "Previous", text: "Previous teammate",
                reason: "Inspection follow sample", available: teammates);
        _widgets.AddAction(parent: content, name: "Next", text: "Next teammate", reason: "Inspection follow sample",
                available: teammates);
        long generation = _generation();
        content.GetNode<Button>(path: "Previous").Connect(signal: Button.SignalName.Pressed,
                callable: Callable.From(action: () => Cycle(state: state, offset: -1, generation: generation)),
                flags: (uint)GodotObject.ConnectFlags.Deferred);
        content.GetNode<Button>(path: "Next").Connect(signal: Button.SignalName.Pressed,
                callable: Callable.From(action: () => Cycle(state: state, offset: 1, generation: generation)),
                flags: (uint)GodotObject.ConnectFlags.Deferred);
        bool eligible = state.GetProperty(propertyName: "eligible").GetBoolean();
        _widgets.AddAction(parent: content, name: "Request", text: "Request survivor",
                reason: CampLayouts.SpectatorReason(available: eligible), available: eligible);
        _widgets.AddAction(parent: content, name: "Ownership", text: "Control survivor", reason:
                "Spectating: inventory, purchases and orders unavailable until a requested transfer completes.",
                available: false);
        _widgets.AddLabel(parent: content, name: "Transfer", text: Text(value: state, key: "succession"));
    }

    private void Cycle(JsonElement state, int offset, long generation)
    {
        _gateway.RequireThread();
        if (!_accepting() || generation != _generation() || !_root.IsInsideTree())
        {
            return;
        }

        string id = Text(value: state, key: "follow");
        int slot = int.Parse(s: id.AsSpan(start: 7), provider: CultureInfo.InvariantCulture);
        JsonNode candidate = JsonNode.Parse(json: state.GetRawText())
                ?? throw new InvalidDataException(message: "CAMP_MAP_STATE");
        candidate[propertyName: "follow"] = "player-" + ((slot - 1 + offset + 4) % 4 + 1)
                .ToString(provider: CultureInfo.InvariantCulture);
        _project(arg1: Encoding.UTF8.GetBytes(s: candidate.ToJsonString()), arg2: checked(_generation() + 1));
    }

    /// <summary>
    /// Adds the messages. They lie over the ordinary panel of the preview and are a part of it, so they never cover the
    /// page around it.
    /// </summary>
    private void Notifications(JsonElement state)
    {
        _gateway.RequireThread();
        var warnings = new Control
        {
            Name = "Warnings",
            ZIndex = OrdinaryZ + 1,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _root.AddChild(node: warnings);
        _widgets.Own(node: warnings);
        var scroll = new ScrollContainer
        {
            Name = "WarningScroll",
            Position = new Vector2(x: 24, y: 16),
            Size = new Vector2(x: 1232, y: 176),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres"))
        };
        warnings.AddChild(node: scroll);
        var rows = new VBoxContainer
        {
            Name = "Messages",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        scroll.AddChild(node: rows);
        foreach (JsonElement item in state.GetProperty(propertyName: "notifications").EnumerateArray())
        {
            string id = Text(value: item, key: "id");
            JsonElement definition = Find(rows: _definitions.GetProperty(propertyName: "notifications"), id: id);
            _widgets.AddLabel(parent: rows, name: "Warning",
                    text: CampLayouts.WarningText(text: Text(value: definition, key: "text"),
                            muted: state.GetProperty(propertyName: "muted").GetBoolean()), id: id);
            var label = (Label)rows.GetChild(idx: rows.GetChildCount() - 1);
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            label.FocusMode = Control.FocusModeEnum.None;
        }
    }

    private void MapControls(JsonElement state)
    {
        _gateway.RequireThread();
        var controls = new HBoxContainer
        {
            Name = "InspectionControls",
            Position = new Vector2(x: 24, y: 192),
            Size = new Vector2(x: 1232, y: 48),
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres"))
        };
        _root.AddChild(node: controls);
        _widgets.Own(node: controls);
        var selector = new OptionButton { Name = "State", CustomMinimumSize = new Vector2(x: 360, y: 48) };
        controls.AddChild(node: selector);
        JsonElement samples = _data.GetProperty(propertyName: "samples");
        int index = 0;
        foreach (JsonElement sample in samples.EnumerateArray())
        {
            selector.AddItem(label: Text(value: sample, key: "id"));
            if (Same(left: Text(value: state, key: "id"), right: Text(value: sample, key: "id")))
            {
                selector.Selected = index;
            }

            index++;
        }

        long generation = _generation();
        selector.Connect(signal: OptionButton.SignalName.ItemSelected, callable: Callable.From<long>(
                action: index => MapSelected(index: index, generation: generation)),
                flags: (uint)GodotObject.ConnectFlags.Deferred);
        _widgets.AddLabel(parent: controls, name: "Fixture", text: "Inspection controls ·1280×720 ·100% · "
                + Text(value: state, key: "fixture"));
    }

    private void MapSelected(long index, long generation)
    {
        _gateway.RequireThread();
        if (!_accepting() || generation != _generation() || !_root.IsInsideTree())
        {
            return;
        }

        _open(obj: Text(value: _data.GetProperty(propertyName: "samples")[checked((int)index)], key: "id"));
    }
}
