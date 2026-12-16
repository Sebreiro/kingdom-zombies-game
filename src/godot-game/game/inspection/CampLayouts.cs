using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using KingdomZombies.Inspection.Camp;
using KingdomZombies.Proofs;
using static KingdomZombies.Inspection.Camp.CampJson;

namespace KingdomZombies.Inspection;

/// <summary>Projects inspection-only camp state without executing gameplay purchases.</summary>
internal sealed class CampLayouts
{
    internal CampLayouts(Control root, MainThreadGateway gateway, byte[] pack, byte[][] inputs)
    {
        _root = root;
        _gateway = gateway;
        JsonElement manifest = Read(bytes: pack);
        JsonElement map = ReadMap(manifest: manifest, inputs: inputs);
        _data = Read(bytes: inputs[0]);
        _definitions = _data.GetProperty(propertyName: "definitions");
        _icons = Read(bytes: inputs[5]).GetProperty(propertyName: "items");
        _checks = new CampChecks(data: _data, definitions: _definitions, icons: _icons);
        _checks.ValidateIconDefinitions();
        _checks.ValidateDefinitions(items: Read(bytes: inputs[1]), main: Read(bytes: inputs[2]),
                defenses: Read(bytes: inputs[3]), map: map);
        Unique(rows: _data.GetProperty(propertyName: "samples"));
        foreach (JsonElement sample in _data.GetProperty(propertyName: "samples").EnumerateArray())
        {
            _checks.Validate(state: sample);
        }
    }

    internal CampLayouts(Control root, MainThreadGateway gateway, byte[] pack, byte[][] inputs, bool mapWarnings)
    {
        _root = root;
        _gateway = gateway;
        Require(condition: mapWarnings, code: "CAMP_MAP_MODE");
        _mapMode = true;
        JsonElement manifest = Read(bytes: pack);
        BindWarnings(manifest: manifest, inputs: inputs);
        _data = Read(bytes: inputs[0]);
        _definitions = _data.GetProperty(propertyName: "definitions");
        _icons = Read(bytes: inputs[2]);
        _checks = new CampChecks(data: _data, definitions: _definitions, icons: _icons);
        _checks.ValidateMapDefinitions(map: ReadDocument(bytes: inputs[1], mapDependency: true));
        Unique(rows: _data.GetProperty(propertyName: "samples"));
        foreach (JsonElement sample in _data.GetProperty(propertyName: "samples").EnumerateArray())
        {
            _checks.ValidateMapState(state: sample);
        }
    }

    /// <summary>Quotes the stash balance after selling selected stored food.</summary>
    internal static int SaleMoney(int stashStock, int selected, int unitPrice, int stashMoney, int carriedFood)
    {
        if (stashStock is < 0 or > 1000000 || selected < 0 || selected > stashStock
                || unitPrice is not (1 or 2 or 4) || stashMoney is < 0 or > 100000000 || carriedFood < 0)
        {
            throw new InvalidDataException(message: "CAMP_SALE_DOMAIN");
        }

        return checked(stashMoney + selected * unitPrice);
    }

    /// <summary>Returns capacity from the last completed main-building tier.</summary>
    internal static int Capacity(int completedTier, int pendingTier)
    {
        if (completedTier is < 1 or > 3 || pendingTier < 0 || pendingTier > 3
                || (pendingTier != 0 && pendingTier != completedTier + 1))
        {
            throw new InvalidDataException(message: "CAMP_TIER_DOMAIN");
        }

        return completedTier * 4 + 4;
    }

    /// <summary>Returns the exact reason an inspection assault action is unavailable.</summary>
    internal static string RallyReason(bool hasTarget, bool active, int ready, int personalCash)
    {
        return !hasTarget ? "No surviving portal on this side."
                : active ? "An assault is already active on this side."
                        : ready < 8 ? "Need8 combat-ready warriors on this side."
                                : personalCash < 25 ? "Need25 personal carried money."
                                        : "Ready";
    }

    /// <summary>Retains the full critical warning when audio is muted.</summary>
    internal static string WarningText(string text, bool muted)
    {
        return muted ? text + " · Sound muted" : text;
    }

    /// <summary>Determines whether a known portal is eligible for any map presentation.</summary>
    internal static bool PortalVisible(bool known)
    {
        return known;
    }

    /// <summary>Explains why a spectator cannot request a controlled survivor action.</summary>
    internal static string SpectatorReason(bool available)
    {
        return available ? "Request an eligible survivor"
                : "No eligible survivor; request waits without ownership actions.";
    }

    /// <summary>Parses detached bounded strict Unicode data before any engine operation.</summary>
    internal static JsonElement Read(byte[] bytes)
    {
        return ReadDocument(bytes: bytes, mapDependency: false);
    }

    /// <summary>Opens a saved inspection example without buying or changing game state.</summary>
    internal void Open(string id)
    {
        _gateway.RequireThread();
        JsonElement state = Find(rows: _data.GetProperty(propertyName: "samples"), id: id);
        Project(snapshot: JsonSerializer.SerializeToUtf8Bytes(value: state), generation: checked(_generation + 1));
    }

    /// <summary>Validates an entire candidate before replacing this owner's current controls.</summary>
    internal void Project(byte[] snapshot, long generation)
    {
        _gateway.RequireThread();
        JsonElement state = Read(bytes: snapshot);
        if (_mapMode)
        {
            _checks.ValidateMapState(state: state);
        }
        else
        {
            _checks.Validate(state: state);
        }
        if (!_accepting || generation <= _generation || !_root.IsInsideTree())
        {
            throw new InvalidOperationException(message: "CAMP_NOT_ACTIVE");
        }

        Clear();
        _generation = generation;
        if (_mapMode)
        {
            MapView(state: state);
            return;
        }

        VBoxContainer content = Attach(state: state);
        switch (Text(value: state, key: "surface"))
        {
            case "people": People(state: state, content: content); break;
            case "sale": Sale(state: state, content: content); break;
            case "site": Site(state: state, content: content); break;
            case "rally": Rally(state: state, content: content); break;
        }
    }

    /// <summary>Revokes completion acceptance before freeing only this owner's controls and textures.</summary>
    internal void Close()
    {
        _gateway.RequireThread();
        _accepting = false;
        _generation = checked(_generation + 1);
        Clear();
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _data;
    private readonly JsonElement _definitions;
    private readonly JsonElement _icons;
    private readonly CampChecks _checks;
    private readonly bool _mapMode;
    private readonly List<Node> _owned = [];
    private readonly List<AtlasTexture> _textures = [];
    private bool _accepting = true;
    private long _generation;

    private static JsonElement ReadMap(JsonElement manifest, byte[][] inputs)
    {
        Bind(manifest: manifest, inputs: inputs);
        return ReadDocument(bytes: inputs[4], mapDependency: true);
    }

    private void MapView(JsonElement state)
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
        _owned.Add(item: panel);
        panel.SetMeta(name: "resource_id", value: Text(value: state, key: "id"));
        var scroll = new ScrollContainer
        {
            Name = "Scroll",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        var content = new VBoxContainer { Name = "Content" };
        panel.AddChild(node: scroll);
        scroll.AddChild(node: content);
        AddLabel(parent: content, name: "Scope", text: "Layout example · shared explored map · world continues");
        AddLabel(parent: content, name: "Status", text: Text(value: state, key: "reason"));
        MapTerrain(state: state, content: content);
        MapMarkers(state: state, content: content);
        Spectator(state: state, content: content);
        var ordinary = new PanelContainer
        {
            Name = "OrdinaryPanel",
            Position = new Vector2(x: 760, y: 300),
            Size = new Vector2(x: 440, y: 160),
            ZIndex = 5,
            Theme = panel.Theme
        };
        _root.AddChild(node: ordinary);
        _owned.Add(item: ordinary);
        AddLabel(parent: ordinary, name: "Context", text: Text(value: state, key: "ordinaryPanel")
                + " panel open · inspection context · world continues");
        Notifications(state: state);
        MapControls(state: state);
    }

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
                if (key is not "portals" || PortalVisible(known: item.GetProperty(propertyName: "known")
                        .GetBoolean()))
                {
                    MapPoint(viewport: viewport, item: item, kind: key);
                }
            }
        }

        AddLabel(parent: content, name: "Legend", text: "Shared explored " + from.ToString(
                provider: CultureInfo.InvariantCulture) + " to " + to.ToString(provider: CultureInfo.InvariantCulture)
                + " · Dark: unexplored · Portal: active/destroyed · Defense · P1–P4 number/name/shape");
        AddLabel(parent: content, name: "Border", text: "Camp border −60 to60 · no unexplored enemy radar");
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
                if (key is "portals" && !PortalVisible(known: item.GetProperty(propertyName: "known").GetBoolean()))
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
                AddLabel(parent: rows, name: "Marker", text: text, id: id);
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
        AddLabel(parent: content, name: "Follow", text: teammates ? "Spectator following "
                + Text(value: player, key: "number") + " · " + Text(value: player, key: "name")
                + " · " + Text(value: player, key: "shape") : "No living teammate available to follow.");
        AddAction(parent: content, name: "Previous", text: "Previous teammate", reason: "Inspection follow sample",
                available: teammates);
        AddAction(parent: content, name: "Next", text: "Next teammate", reason: "Inspection follow sample",
                available: teammates);
        long generation = _generation;
        content.GetNode<Button>(path: "Previous").Connect(signal: Button.SignalName.Pressed,
                callable: Callable.From(action: () => Cycle(state: state, offset: -1, generation: generation)),
                flags: (uint)GodotObject.ConnectFlags.Deferred);
        content.GetNode<Button>(path: "Next").Connect(signal: Button.SignalName.Pressed,
                callable: Callable.From(action: () => Cycle(state: state, offset: 1, generation: generation)),
                flags: (uint)GodotObject.ConnectFlags.Deferred);
        bool eligible = state.GetProperty(propertyName: "eligible").GetBoolean();
        AddAction(parent: content, name: "Request", text: "Request survivor", reason: SpectatorReason(
                available: eligible), available: eligible);
        AddAction(parent: content, name: "Ownership", text: "Control survivor", reason:
                "Spectating: inventory, purchases and orders unavailable until a requested transfer completes.",
                available: false);
        AddLabel(parent: content, name: "Transfer", text: Text(value: state, key: "succession"));
    }

    private void Cycle(JsonElement state, int offset, long generation)
    {
        _gateway.RequireThread();
        if (!_accepting || generation != _generation || !_root.IsInsideTree())
        {
            return;
        }

        string id = Text(value: state, key: "follow");
        int slot = int.Parse(s: id.AsSpan(start: 7), provider: CultureInfo.InvariantCulture);
        JsonNode candidate = JsonNode.Parse(json: state.GetRawText())
                ?? throw new InvalidDataException(message: "CAMP_MAP_STATE");
        candidate[propertyName: "follow"] = "player-" + ((slot - 1 + offset + 4) % 4 + 1)
                .ToString(provider: CultureInfo.InvariantCulture);
        Project(snapshot: Encoding.UTF8.GetBytes(s: candidate.ToJsonString()), generation: checked(_generation + 1));
    }

    private void Notifications(JsonElement state)
    {
        _gateway.RequireThread();
        var layer = new CanvasLayer { Name = "Warnings", Layer = 40 };
        _root.AddChild(node: layer);
        _owned.Add(item: layer);
        var scroll = new ScrollContainer
        {
            Name = "WarningScroll",
            Position = new Vector2(x: 24, y: 16),
            Size = new Vector2(x: 1232, y: 176),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres"))
        };
        layer.AddChild(node: scroll);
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
            AddLabel(parent: rows, name: "Warning", text: WarningText(text: Text(value: definition, key: "text"),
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
        _owned.Add(item: controls);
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

        long generation = _generation;
        selector.Connect(signal: OptionButton.SignalName.ItemSelected, callable: Callable.From<long>(
                action: index => MapSelected(index: index, generation: generation)),
                flags: (uint)GodotObject.ConnectFlags.Deferred);
        AddLabel(parent: controls, name: "Fixture", text: "Inspection controls ·1280×720 ·100% · "
                + Text(value: state, key: "fixture"));
    }

    private void MapSelected(long index, long generation)
    {
        _gateway.RequireThread();
        if (!_accepting || generation != _generation || !_root.IsInsideTree())
        {
            return;
        }

        Open(id: Text(value: _data.GetProperty(propertyName: "samples")[checked((int)index)], key: "id"));
    }

    private VBoxContainer Attach(JsonElement state)
    {
        _gateway.RequireThread();
        var panel = new PanelContainer
        {
            Name = "Camp",
            Position = new Vector2(x: 24, y: 112),
            Size = new Vector2(x: 1232, y: 584),
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres"))
        };
        var scroll = new ScrollContainer
        {
            Name = "Scroll",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        var content = new VBoxContainer { Name = "Content", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _root.AddChild(node: panel);
        _owned.Add(item: panel);
        panel.AddChild(node: scroll);
        scroll.AddChild(node: content);
        panel.SetMeta(name: "resource_id", value: Text(value: state, key: "id"));
        AddLabel(parent: content, name: "Title", text: Text(value: state, key: "name"));
        AddLabel(parent: content, name: "Scope", text: "Layout example · world continues · no gameplay purchase");
        return content;
    }

    private void People(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        int capacity = Capacity(completedTier: state.GetProperty(propertyName: "completedTier").GetInt32(),
                pendingTier: state.GetProperty(propertyName: "pendingTier").GetInt32());
        AddLabel(parent: content, name: "Population", text: "Unassigned "
                + state.GetProperty(propertyName: "unassigned")
                + " / " + capacity.ToString(provider: CultureInfo.InvariantCulture) + " · Fireside now "
                + state.GetProperty(propertyName: "fireside") + " · Total " + state.GetProperty(propertyName: "total")
                + " /100 · Controlled " + state.GetProperty(propertyName: "controlled"));
        var split = new HBoxContainer { Name = "PeopleColumns" };
        var roster = new VBoxContainer { Name = "Roster", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var jobs = new VBoxContainer { Name = "Jobs", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        content.AddChild(node: split);
        split.AddChild(node: roster);
        split.AddChild(node: jobs);
        foreach (JsonElement person in state.GetProperty(propertyName: "people").EnumerateArray())
        {
            JsonElement role = Find(rows: _definitions.GetProperty(propertyName: "roles"),
                    id: Text(value: person, key: "role"));
            AddLabel(parent: roster, name: "Person", text: Text(value: person, key: "name") + " · "
                    + Text(value: role, key: "label") + " · " + Text(value: person, key: "activity"),
                    id: Text(value: person, key: "id"));
        }

        foreach (JsonElement role in _definitions.GetProperty(propertyName: "roles").EnumerateArray())
        {
            AddLabel(parent: jobs, name: "Job", text: Text(value: role, key: "label") + " · "
                    + role.GetProperty(propertyName: "price") + " carried money · "
                    + Text(value: role, key: "equipment"), id: Text(value: role, key: "id"));
        }

        string reason = Text(value: state, key: "reason");
        AddLabel(parent: content, name: "Funds", text: "Personal carried money "
                + state.GetProperty(propertyName: "personalCash") + " · Buy recruit12");
        AddAction(parent: content, name: "Recruit", text: "Buy recruit ·12", reason: reason,
                available: Same(left: reason, right: "Ready"));
        JsonElement selected = Find(rows: state.GetProperty(propertyName: "people"),
                id: Text(value: state, key: "selected"));
        bool eligible = !selected.GetProperty(propertyName: "controlled").GetBoolean()
                && selected.GetProperty(propertyName: "atMain").GetBoolean();
        AddAction(parent: jobs, name: "Assign", text: "Assign selected job", reason: eligible ? reason
                : "Return an uncontrolled survivor to the main building, deposit cargo and obsolete role gear.",
                available: eligible && Same(left: reason, right: "Ready"));
    }

    private void Sale(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        var ledger = new GridContainer { Name = "StashLedger", Columns = 3 };
        content.AddChild(node: ledger);
        foreach (JsonElement stock in state.GetProperty(propertyName: "stock").EnumerateArray())
        {
            JsonElement food = Find(rows: _definitions.GetProperty(propertyName: "foods"),
                    id: Text(value: stock, key: "id"));
            AddIcon(parent: ledger, id: Text(value: food, key: "id"));
            AddLabel(parent: ledger, name: "Food", text: Text(value: food, key: "label"));
            AddLabel(parent: ledger, name: "Stock", text: "Stash stock " + stock.GetProperty(propertyName: "quantity"),
                    id: Text(value: food, key: "id"));
        }

        JsonElement selected = Find(rows: _definitions.GetProperty(propertyName: "foods"),
                id: Text(value: state, key: "food"));
        int amount = state.GetProperty(propertyName: "selected").GetInt32();
        int unit = selected.GetProperty(propertyName: "price").GetInt32();
        bool current = state.GetProperty(propertyName: "stockRevision").GetInt32()
                == state.GetProperty(propertyName: "quotedRevision").GetInt32();
        int balance = state.GetProperty(propertyName: "stashMoney").GetInt32();
        int stockAmount = Find(rows: state.GetProperty(propertyName: "stock"),
                id: Text(value: selected, key: "id"))
                .GetProperty(propertyName: "quantity").GetInt32();
        int result = current ? SaleMoney(stashStock: stockAmount, selected: amount, unitPrice: unit,
                stashMoney: balance, carriedFood: state.GetProperty(propertyName: "carriedFood").GetInt32()) : balance;
        var quantity = new SpinBox
        {
            Name = "Quantity",
            MinValue = 0,
            MaxValue = stockAmount,
            Step = 1,
            Value = amount,
            Editable = false,
            CustomMinimumSize = new Vector2(x: 240, y: 48)
        };
        content.AddChild(node: quantity);
        AddLabel(parent: content, name: "Quote", text: Text(value: selected, key: "label") + " · Selected "
                + amount.ToString(provider: CultureInfo.InvariantCulture) + " · Unit "
                + unit.ToString(provider: CultureInfo.InvariantCulture) + " · Total "
                + (amount * unit).ToString(provider: CultureInfo.InvariantCulture));
        AddLabel(parent: content, name: "StashMoney", text: "Stash money " + balance.ToString(
                provider: CultureInfo.InvariantCulture) + " → "
                + result.ToString(provider: CultureInfo.InvariantCulture));
        AddLabel(parent: content, name: "Deposit", text: "Proceeds are physical money in the shared stash. "
                + "Carried food must be deposited first; personal cash stays unchanged.");
        AddAction(parent: content, name: "Sell", text: "Sell selected stash food", reason: Text(value: state,
                key: "reason"), available: current && amount > 0);
        if (Text(value: state, key: "state") is "quantity")
        {
            Modal(amount: amount, result: result);
        }
    }

    private void Site(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        JsonElement definition = Find(rows: _definitions.GetProperty(propertyName: "structures"),
                id: Text(value: state, key: "structure"));
        string action = Text(value: state, key: "action");
        JsonElement workDefinition = definition;
        int price = definition.GetProperty(propertyName: action is "repair" ? "repair"
                : action is "rebuild" ? "rebuild" : "price").GetInt32();
        if (action is "upgrade" && Text(value: definition, key: "kind") is "main")
        {
            JsonElement destination = Find(rows: _definitions.GetProperty(propertyName: "structures"),
                    id: "main-" + state.GetProperty(propertyName: "pendingTier"));
            price = destination.GetProperty(propertyName: "price").GetInt32();
            workDefinition = destination;
        }

        var facts = new GridContainer { Name = "SiteFacts", Columns = 2 };
        content.AddChild(node: facts);
        AddLabel(parent: facts, name: "Tier", text: Text(value: state, key: "structure")
                + " · Previous completed tier " + state.GetProperty(propertyName: "completedTier"));
        AddLabel(parent: facts, name: "Health", text: "Health " + state.GetProperty(propertyName: "health")
                + " / " + definition.GetProperty(propertyName: "health"));
        AddLabel(parent: facts, name: "Prerequisite", text: "Completed main tier "
                + state.GetProperty(propertyName: "mainTier") + " · Stash unlimited");
        AddLabel(parent: facts, name: "Cash", text: "Personal carried money "
                + state.GetProperty(propertyName: "personalCash") + " · " + action + " quote "
                + price.ToString(provider: CultureInfo.InvariantCulture));
        bool paid = state.GetProperty(propertyName: "paid").GetBoolean();
        AddLabel(parent: content, name: "Order", text: paid ? "Paid order · original price retained · no refund"
                : "No paid order");
        var progress = new ProgressBar
        {
            Name = "Work",
            MinValue = 0,
            MaxValue = Math.Max(val1: 1,
                    val2: action is "repair" ? definition.GetProperty(propertyName: "health").GetInt32()
                            : workDefinition.GetProperty(propertyName: "work").GetInt32()),
            Value = state.GetProperty(propertyName: "progress").GetInt32(),
            CustomMinimumSize = new Vector2(x: 0, y: 32)
        };
        content.AddChild(node: progress);
        AddLabel(parent: content, name: "Workers", text: "Workers " + state.GetProperty(propertyName: "workers")
                + " /3 · " + (state.GetProperty(propertyName: "safe").GetBoolean() ? "Safe" : "Unsafe: waiting")
                + " · Completed work " + state.GetProperty(propertyName: "progress"));
        AddLabel(parent: content, name: "Policy", text: "Repair fee is fixed50% full valuation, "
                + "independent of missing HP. Active paid repair covers additional damage until full health. "
                + "Replacement workers retain paid progress.");
        string reason = Text(value: state, key: "reason");
        bool available = !paid && (action is "rebuild"
                ? state.GetProperty(propertyName: "ruin").GetBoolean()
                        && Text(value: definition, key: "kind") is not "main"
                : !state.GetProperty(propertyName: "ruin").GetBoolean()
                        && state.GetProperty(propertyName: "health").GetInt32()
                                < definition.GetProperty(propertyName: "health").GetInt32())
                && state.GetProperty(propertyName: "personalCash").GetInt32() >= price
                && Text(value: state, key: "state") is not "locked";
        AddAction(parent: content, name: "Purchase", text: action + " · personal cash", reason: reason,
                available: available);
    }

    private void Rally(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        var squad = new HBoxContainer { Name = "Squad" };
        content.AddChild(node: squad);
        AddLabel(parent: squad, name: "Side", text: "Side " + Text(value: state, key: "side"));
        AddLabel(parent: squad, name: "Stationed", text: "Stationed " + state.GetProperty(propertyName: "stationed"));
        AddLabel(parent: squad, name: "Ready", text: "Combat-ready " + state.GetProperty(propertyName: "ready"));
        var mix = new GridContainer { Name = "Mix", Columns = 2 };
        content.AddChild(node: mix);
        AddLabel(parent: mix, name: "Melee", text: "Melee " + state.GetProperty(propertyName: "melee") + " · Desired4");
        AddLabel(parent: mix, name: "Archers", text: "Archers "
                + state.GetProperty(propertyName: "archer") + " · Desired4");
        JsonElement portal = state.GetProperty(propertyName: "portal");
        AddLabel(parent: content, name: "Portal", text: portal.ValueKind == JsonValueKind.Null ? "No target portal"
                : "Target " + portal.GetString());
        bool active = state.GetProperty(propertyName: "active").GetBoolean();
        bool returning = state.GetProperty(propertyName: "returning").GetBoolean();
        AddLabel(parent: content, name: "Mission", text: returning ? "Returning · no teleport/refund"
                : active ? "Active assault · nightfall does not recall warriors" : "Stationed");
        AddLabel(parent: content, name: "Funds", text: "Launch25 personal carried money · Cash "
                + state.GetProperty(propertyName: "personalCash") + " · Squad8 · One assault per side");
        string reason = RallyReason(hasTarget: portal.ValueKind != JsonValueKind.Null, active: active,
                ready: state.GetProperty(propertyName: "ready").GetInt32(),
                personalCash: state.GetProperty(propertyName: "personalCash").GetInt32());
        AddAction(parent: content, name: "Launch", text: "Launch squad", reason: reason,
                available: Same(left: reason, right: "Ready"));
        AddAction(parent: content, name: "Recall", text: "Recall · Free", reason: active && !returning
                ? "Return to this side; launch fee is not refunded." : "No active outbound squad to recall.",
                available: active && !returning);
    }

    private void AddLabel(Node parent, string name, string text, string id = "")
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(x: 0, y: 32),
            FocusMode = Control.FocusModeEnum.All
        };
        parent.AddChild(node: label);
        label.SetMeta(name: "resource_id", value: id);
    }

    private void AddAction(Node parent, string name, string text, string reason, bool available)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Name = name,
            Text = text,
            Disabled = !available,
            FocusMode = available ? Control.FocusModeEnum.All : Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(x: 0, y: 48),
            TooltipText = "Inspection example only. " + reason
        };
        parent.AddChild(node: button);
        AddLabel(parent: parent, name: name + "Reason", text: reason);
    }

    private void AddIcon(Node parent, string id)
    {
        _gateway.RequireThread();
        JsonElement icon = Find(rows: _icons, id: id);
        int[] rectangle = [.. icon.GetProperty(propertyName: "atlasRect").EnumerateArray()
                .Select(selector: number => number.GetInt32())];
        string path = Text(value: icon, key: "texture");
        var texture = new AtlasTexture
        {
            Atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                    path: "res://" + path)),
            Region = new Rect2(x: rectangle[0], y: rectangle[1], width: rectangle[2], height: rectangle[3])
        };
        _textures.Add(item: texture);
        var image = new TextureRect
        {
            Name = "Icon",
            Texture = texture,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            CustomMinimumSize = new Vector2(x: 48, y: 48),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
        };
        parent.AddChild(node: image);
        image.SetMeta(name: "resource_id", value: id);
    }

    private void Clear()
    {
        _gateway.RequireThread();
        foreach (Node node in _owned)
        {
            _root.RemoveChild(node: node);
            node.Free();
        }

        _owned.Clear();
        foreach (AtlasTexture texture in _textures)
        {
            texture.Dispose();
        }

        _textures.Clear();
    }

    private void Modal(int amount, int result)
    {
        _gateway.RequireThread();
        var panel = new PanelContainer
        {
            Name = "SaleConfirmation",
            Position = new Vector2(x: 300, y: 180),
            Size = new Vector2(x: 680, y: 300),
            ZIndex = 50,
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres")),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        var content = new VBoxContainer { Name = "Confirmation" };
        _root.AddChild(node: panel);
        _owned.Add(item: panel);
        panel.AddChild(node: content);
        AddLabel(parent: content, name: "Message", text: "Inspection confirmation · Sell "
                + amount.ToString(provider: CultureInfo.InvariantCulture) + " stash food · Result stash money "
                + result.ToString(provider: CultureInfo.InvariantCulture));
        AddAction(parent: content, name: "Confirm", text: "Confirm example", reason: "No gameplay transaction",
                available: true);
        AddAction(parent: content, name: "Cancel", text: "Return to sale example", reason: "Retain selection",
                available: true);
        content.GetNode<Button>(path: "Confirm").GrabFocus();
    }
}
