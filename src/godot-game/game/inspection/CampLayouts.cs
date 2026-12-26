using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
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
        JsonElement icons = Read(bytes: inputs[5]).GetProperty(propertyName: "items");
        _checks = new CampChecks(data: _data, definitions: _definitions, icons: icons);
        _widgets = new CampWidgets(root: root, gateway: gateway, icons: icons);
        _map = new CampMapView(root: root, gateway: gateway, data: _data, definitions: _definitions,
                widgets: _widgets, accepting: () => _accepting, generation: () => _generation, project: Project,
                open: Open);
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
        JsonElement icons = Read(bytes: inputs[2]);
        _checks = new CampChecks(data: _data, definitions: _definitions, icons: icons);
        _widgets = new CampWidgets(root: root, gateway: gateway, icons: icons);
        _map = new CampMapView(root: root, gateway: gateway, data: _data, definitions: _definitions,
                widgets: _widgets, accepting: () => _accepting, generation: () => _generation, project: Project,
                open: Open);
        _checks.ValidateMapDefinitions(map: ReadDocument(bytes: inputs[1], mapDependency: true));
        Unique(rows: _data.GetProperty(propertyName: "samples"));
        foreach (JsonElement sample in _data.GetProperty(propertyName: "samples").EnumerateArray())
        {
            _checks.ValidateMapState(state: sample);
        }
    }

    /// <summary>Sets that the map is one preview among other controls, so its messages stay inside it.</summary>
    internal bool InPanel
    {
        init => _map.InPanel = value;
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

        _widgets.Clear();
        _generation = generation;
        if (_mapMode)
        {
            _map.MapView(state: state);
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
        _widgets.Clear();
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _data;
    private readonly JsonElement _definitions;
    private readonly bool _mapMode;
    private readonly CampChecks _checks;
    private readonly CampWidgets _widgets;
    private readonly CampMapView _map;
    private bool _accepting = true;
    private long _generation;

    private static JsonElement ReadMap(JsonElement manifest, byte[][] inputs)
    {
        Bind(manifest: manifest, inputs: inputs);
        return ReadDocument(bytes: inputs[4], mapDependency: true);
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
        _widgets.Own(node: panel);
        panel.AddChild(node: scroll);
        scroll.AddChild(node: content);
        panel.SetMeta(name: "resource_id", value: Text(value: state, key: "id"));
        _widgets.AddLabel(parent: content, name: "Title", text: Text(value: state, key: "name"));
        _widgets.AddLabel(parent: content, name: "Scope",
                text: "Layout example · world continues · no gameplay purchase");
        return content;
    }

    private void People(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        int capacity = Capacity(completedTier: state.GetProperty(propertyName: "completedTier").GetInt32(),
                pendingTier: state.GetProperty(propertyName: "pendingTier").GetInt32());
        _widgets.AddLabel(parent: content, name: "Population", text: "Unassigned "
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
            _widgets.AddLabel(parent: roster, name: "Person", text: Text(value: person, key: "name") + " · "
                    + Text(value: role, key: "label") + " · " + Text(value: person, key: "activity"),
                    id: Text(value: person, key: "id"));
        }

        foreach (JsonElement role in _definitions.GetProperty(propertyName: "roles").EnumerateArray())
        {
            _widgets.AddLabel(parent: jobs, name: "Job", text: Text(value: role, key: "label") + " · "
                    + role.GetProperty(propertyName: "price") + " carried money · "
                    + Text(value: role, key: "equipment"), id: Text(value: role, key: "id"));
        }

        string reason = Text(value: state, key: "reason");
        _widgets.AddLabel(parent: content, name: "Funds", text: "Personal carried money "
                + state.GetProperty(propertyName: "personalCash") + " · Buy recruit12");
        _widgets.AddAction(parent: content, name: "Recruit", text: "Buy recruit ·12", reason: reason,
                available: Same(left: reason, right: "Ready"));
        JsonElement selected = Find(rows: state.GetProperty(propertyName: "people"),
                id: Text(value: state, key: "selected"));
        bool eligible = !selected.GetProperty(propertyName: "controlled").GetBoolean()
                && selected.GetProperty(propertyName: "atMain").GetBoolean();
        _widgets.AddAction(parent: jobs, name: "Assign", text: "Assign selected job", reason: eligible ? reason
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
            _widgets.AddIcon(parent: ledger, id: Text(value: food, key: "id"));
            _widgets.AddLabel(parent: ledger, name: "Food", text: Text(value: food, key: "label"));
            _widgets.AddLabel(parent: ledger, name: "Stock",
                    text: "Stash stock " + stock.GetProperty(propertyName: "quantity"),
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
        _widgets.AddLabel(parent: content, name: "Quote", text: Text(value: selected, key: "label") + " · Selected "
                + amount.ToString(provider: CultureInfo.InvariantCulture) + " · Unit "
                + unit.ToString(provider: CultureInfo.InvariantCulture) + " · Total "
                + (amount * unit).ToString(provider: CultureInfo.InvariantCulture));
        _widgets.AddLabel(parent: content, name: "StashMoney", text: "Stash money " + balance.ToString(
                provider: CultureInfo.InvariantCulture) + " → "
                + result.ToString(provider: CultureInfo.InvariantCulture));
        _widgets.AddLabel(parent: content, name: "Deposit", text: "Proceeds are physical money in the shared stash. "
                + "Carried food must be deposited first; personal cash stays unchanged.");
        _widgets.AddAction(parent: content, name: "Sell", text: "Sell selected stash food", reason: Text(value: state,
                key: "reason"), available: current && amount > 0);
        if (Text(value: state, key: "state") is "quantity")
        {
            _widgets.Modal(amount: amount, result: result);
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
        _widgets.AddLabel(parent: facts, name: "Tier", text: Text(value: state, key: "structure")
                + " · Previous completed tier " + state.GetProperty(propertyName: "completedTier"));
        _widgets.AddLabel(parent: facts, name: "Health", text: "Health " + state.GetProperty(propertyName: "health")
                + " / " + definition.GetProperty(propertyName: "health"));
        _widgets.AddLabel(parent: facts, name: "Prerequisite", text: "Completed main tier "
                + state.GetProperty(propertyName: "mainTier") + " · Stash unlimited");
        _widgets.AddLabel(parent: facts, name: "Cash", text: "Personal carried money "
                + state.GetProperty(propertyName: "personalCash") + " · " + action + " quote "
                + price.ToString(provider: CultureInfo.InvariantCulture));
        bool paid = state.GetProperty(propertyName: "paid").GetBoolean();
        _widgets.AddLabel(parent: content, name: "Order",
                text: paid ? "Paid order · original price retained · no refund" : "No paid order");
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
        _widgets.AddLabel(parent: content, name: "Workers",
                text: "Workers " + state.GetProperty(propertyName: "workers")
                        + " /3 · " + (state.GetProperty(propertyName: "safe").GetBoolean() ? "Safe" : "Unsafe: waiting")
                        + " · Completed work " + state.GetProperty(propertyName: "progress"));
        _widgets.AddLabel(parent: content, name: "Policy", text: "Repair fee is fixed50% full valuation, "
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
        _widgets.AddAction(parent: content, name: "Purchase", text: action + " · personal cash", reason: reason,
                available: available);
    }

    private void Rally(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        var squad = new HBoxContainer { Name = "Squad" };
        content.AddChild(node: squad);
        _widgets.AddLabel(parent: squad, name: "Side", text: "Side " + Text(value: state, key: "side"));
        _widgets.AddLabel(parent: squad, name: "Stationed",
                text: "Stationed " + state.GetProperty(propertyName: "stationed"));
        _widgets.AddLabel(parent: squad, name: "Ready",
                text: "Combat-ready " + state.GetProperty(propertyName: "ready"));
        var mix = new GridContainer { Name = "Mix", Columns = 2 };
        content.AddChild(node: mix);
        _widgets.AddLabel(parent: mix, name: "Melee",
                text: "Melee " + state.GetProperty(propertyName: "melee") + " · Desired4");
        _widgets.AddLabel(parent: mix, name: "Archers", text: "Archers "
                + state.GetProperty(propertyName: "archer") + " · Desired4");
        JsonElement portal = state.GetProperty(propertyName: "portal");
        _widgets.AddLabel(parent: content, name: "Portal",
                text: portal.ValueKind == JsonValueKind.Null ? "No target portal" : "Target " + portal.GetString());
        bool active = state.GetProperty(propertyName: "active").GetBoolean();
        bool returning = state.GetProperty(propertyName: "returning").GetBoolean();
        _widgets.AddLabel(parent: content, name: "Mission", text: returning ? "Returning · no teleport/refund"
                : active ? "Active assault · nightfall does not recall warriors" : "Stationed");
        _widgets.AddLabel(parent: content, name: "Funds", text: "Launch25 personal carried money · Cash "
                + state.GetProperty(propertyName: "personalCash") + " · Squad8 · One assault per side");
        string reason = RallyReason(hasTarget: portal.ValueKind != JsonValueKind.Null, active: active,
                ready: state.GetProperty(propertyName: "ready").GetInt32(),
                personalCash: state.GetProperty(propertyName: "personalCash").GetInt32());
        _widgets.AddAction(parent: content, name: "Launch", text: "Launch squad", reason: reason,
                available: Same(left: reason, right: "Ready"));
        _widgets.AddAction(parent: content, name: "Recall", text: "Recall · Free", reason: active && !returning
                ? "Return to this side; launch fee is not refunded." : "No active outbound squad to recall.",
                available: active && !returning);
    }
}
