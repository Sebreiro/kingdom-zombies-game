using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Session;
using KingdomZombies.Proofs;
using static KingdomZombies.Inspection.Session.SessionChecks;
using static KingdomZombies.Inspection.Session.SessionJson;

namespace KingdomZombies.Inspection;

/// <summary>Projects session inspection resources without running session transactions.</summary>
internal sealed class SessionLayouts
{
    internal SessionLayouts(Control root, MainThreadGateway gateway, byte[] pack, byte[][] inputs)
    {
        _root = root;
        _gateway = gateway;
        _panels = new SessionPanels(gateway: gateway, root: root, owned: _owned, generation: () => _generation,
                accepting: () => _accepting);
        JsonElement definition = Read(bytes: pack);
        _settings = Same(left: Text(value: definition, key: "id"), right: "ui-settings");
        if (_settings)
        {
            BindSettings(pack: definition, inputs: inputs);
        }
        else
        {
            Bind(pack: definition, inputs: inputs);
        }
        _data = Read(bytes: inputs[0]);
        Require(condition: Same(left: Text(value: _data, key: "id"),
                right: _settings ? "settings-errors" : "session-save-outcomes")
                && _data.GetProperty(propertyName: "sampleDataOnly").GetBoolean(), code: "SESSION_DATA_SCOPE");
        Unique(rows: _data.GetProperty(propertyName: "samples"));
        foreach (JsonElement sample in _data.GetProperty(propertyName: "samples").EnumerateArray())
        {
            Validate(state: sample);
            Require(condition: _settings == (Text(value: sample, key: "surface") is "settings" or "diagnostics"),
                    code: "SESSION_PACK_SURFACE");
        }
    }

    /// <summary>Returns the authored scope statement for a session departure example.</summary>
    internal static string Departure(bool host)
    {
        return host ? "End session for everyone?" : "Leave session? Other players can continue.";
    }

    /// <summary>Parses a bounded strict detached document before any native attachment.</summary>
    internal static JsonElement Read(byte[] bytes)
    {
        Require(condition: bytes.Length is > 0 and <= 1048576 && bytes[0] != 239,
                code: "SESSION_DOCUMENT_SIZE");
        string text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes: bytes);
        using var document = JsonDocument.Parse(json: text, options: new JsonDocumentOptions { MaxDepth = 20 });
        int count = 0;
        Check(value: document.RootElement, count: ref count);
        return document.RootElement.Clone();
    }

    /// <summary>Selects an authored visual example without running gameplay or filesystem transactions.</summary>
    internal void Open(string id)
    {
        _gateway.RequireThread();
        JsonElement state = Find(rows: _data.GetProperty(propertyName: "samples"), id: id);
        Project(snapshot: JsonSerializer.SerializeToUtf8Bytes(value: state), generation: checked(_generation + 1));
    }

    /// <summary>Validates the entire new candidate before replacing this owner's native controls.</summary>
    internal void Project(byte[] snapshot, long generation)
    {
        _gateway.RequireThread();
        JsonElement state = Read(bytes: snapshot);
        Validate(state: state);
        Require(condition: _settings == (Text(value: state, key: "surface") is "settings" or "diagnostics"),
                code: "SESSION_PACK_SURFACE");
        RequireActive(generation: generation);
        _panels.Clear();
        _generation = generation;
        if (_settings)
        {
            ProjectSettings(state: state);
            return;
        }
        VBoxContainer content = _panels.Attach(state: state);
        switch (Text(value: state, key: "surface"))
        {
            case "main": _panels.Main(content: content); break;
            case "solo": _panels.Setup(state: state, content: content, host: false); break;
            case "host": _panels.Setup(state: state, content: content, host: true); break;
            case "browser": _panels.Browser(state: state, content: content); break;
            case "manual": _panels.Manual(state: state, content: content); break;
            case "lobby": _panels.Lobby(state: state, content: content); break;
            case "join": _panels.Join(state: state, content: content); break;
            case "saves": _panels.Saves(state: state, content: content); break;
            case "host-exit": _panels.Exit(state: state, content: content, host: true); break;
            case "guest-leave": _panels.Exit(state: state, content: content, host: false); break;
            case "victory": _panels.Outcome(state: state, content: content, victory: true); break;
            case "defeat": _panels.Outcome(state: state, content: content, victory: false); break;
        }
        _panels.Diagnostics(state: state, content: content);
    }

    /// <summary>Closes acceptance before retiring only this presenter's owned native nodes.</summary>
    internal void Close()
    {
        _gateway.RequireThread();
        _accepting = false;
        _generation = checked(_generation + 1);
        _panels.Clear();
    }

    /// <summary>Inspects a supported authored canvas and UI scale inside the existing hub viewport.</summary>
    internal void Endpoint(int width, int height, int percent, bool fit)
    {
        _gateway.RequireThread();
        if (!_accepting || !_settings || !_root.IsInsideTree() || !_root.HasNode(path: "Settings"))
        {
            throw new InvalidOperationException(message: "SETTINGS_NOT_ACTIVE");
        }
        Require(condition: ((width == 1280 && height == 720) || (width == 1920 && height == 1080))
                && percent is 80 or 100 or 150, code: "SETTINGS_ENDPOINT");
        ScrollContainer viewport = _root.GetNode<ScrollContainer>(path: "Settings/Frame/Viewport");
        Control extent = viewport.GetNode<Control>(path: "Extent");
        Control canvas = extent.GetNode<Control>(path: "Canvas");
        float scale = percent / 100f;
        Vector2 available = viewport.Size.X > 0 && viewport.Size.Y > 0 ? viewport.Size
                : _root.Size - new Vector2(x: 0, y: 112);
        float zoom = fit ? Math.Min(val1: available.X / width, val2: available.Y / height) : 1;
        canvas.Size = new Vector2(x: width, y: height) / scale;
        canvas.Scale = Vector2.One * scale * zoom;
        extent.CustomMinimumSize = new Vector2(x: width, y: height) * zoom;
        extent.Size = extent.CustomMinimumSize;
        canvas.SetMeta(name: "canvas", value: new Vector2I(x: width, y: height));
        canvas.SetMeta(name: "ui_percent", value: percent);
        canvas.SetMeta(name: "inspection_zoom", value: zoom);
        canvas.SetMeta(name: "fit", value: fit);
        viewport.ScrollHorizontal = 0;
        viewport.ScrollVertical = 0;
        _root.GetNode<Label>(path: "Settings/Frame/Endpoint").Text = width + " × " + height + " / " + percent
                + "% UI · " + (fit ? "Fit to window" : "1:1 inspection — pan locally");
    }

    /// <summary>Raises the confirmation overlay for one generation; the inspection harness calls it directly.</summary>
    internal void RequestConfirmation(long generation)
    {
        _panels.RequestConfirmation(generation: generation);
    }

    private static readonly string[] _paths = ["content/ui/session-save-outcomes.json",
        "assets/ui/InspectionTheme.tres", "assets/ui/LiberationSans.ttf", "assets/ui/PerfectDOSVGA437.ttf",
        "assets/ui/Fallback.ttf", "assets/common/donor-kit.png"];
    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly SessionPanels _panels;
    private readonly JsonElement _data;
    private readonly bool _settings;
    private readonly List<Node> _owned = [];
    private bool _accepting = true;
    private long _generation;

    private static void Bind(JsonElement pack, byte[][] inputs)
    {
        Require(condition: Same(left: Text(value: pack, key: "id"), right: "ui-session")
                && pack.GetProperty(propertyName: "sampleDataOnly").GetBoolean()
                && !pack.GetProperty(propertyName: "gameplayTransactions").GetBoolean(), code: "SESSION_PACK_SCOPE");
        JsonElement bindings = pack.GetProperty(propertyName: "bindings");
        Require(condition: bindings.GetArrayLength() == _paths.Length && inputs.Length == _paths.Length,
                code: "SESSION_BINDING_COUNT");
        for (int index = 0; index < _paths.Length; index++)
        {
            Require(condition: Same(left: Text(value: bindings[index], key: "path"), right: _paths[index]),
                    code: "SESSION_BINDING_PATH " + _paths[index]);
            int maximum = Same(left: _paths[index], right: "assets/ui/InspectionTheme.tres") ? 2097152 : 1048576;
            Require(condition: inputs[index].Length > 0 && inputs[index].Length <= maximum,
                    code: "SESSION_BINDING_SIZE " + _paths[index]);
            string digest = Convert.ToHexStringLower(inArray: SHA256.HashData(source: inputs[index]));
            Require(condition: Same(left: digest, right: Text(value: bindings[index], key: "sha256")),
                    code: "SESSION_BINDING_HASH " + _paths[index]);
        }
    }

    private static void Validate(JsonElement state)
    {
        _ = Text(value: state, key: "id");
        _ = Text(value: state, key: "status");
        _ = Text(value: state, key: "title");
        string surface = Text(value: state, key: "surface");
        Require(condition: surface is "main" or "solo" or "host" or "browser" or "manual" or "lobby" or "join"
                or "saves" or "host-exit" or "guest-leave" or "victory" or "defeat" or "settings" or "diagnostics",
                code: "SESSION_SURFACE");
        switch (surface)
        {
            case "solo": case "host": case "lobby": ValidateRun(state: state); break;
            case "browser": ValidateBrowser(state: state); break;
            case "manual": _ = Text(value: state, key: "validation"); break;
            case "join": ValidateJoin(state: state); break;
            case "saves": ValidateSaves(state: state); break;
            case "host-exit": case "guest-leave": _ = Text(value: state, key: "reason"); break;
            case "victory": case "defeat": ValidateOutcome(state: state); break;
            case "settings": case "diagnostics": ValidateSettings(state: state); break;
        }
        ValidateDiagnostics(state: state);
    }

    private void RequireActive(long generation)
    {
        _gateway.RequireThread();
        if (!_accepting || generation <= _generation || !_root.IsInsideTree())
        {
            throw new InvalidOperationException(message: "SESSION_NOT_ACTIVE");
        }
    }

    private void ProjectSettings(JsonElement state)
    {
        _gateway.RequireThread();
        var panel = new PanelContainer
        {
            Name = "Settings",
            Size = _root.Size,
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres")),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        _root.AddChild(node: panel);
        _owned.Add(item: panel);
        var frame = new VBoxContainer { Name = "Frame" };
        panel.AddChild(node: frame);
        var selectors = new HBoxContainer { Name = "Selectors" };
        frame.AddChild(node: selectors);
        Selector(parent: selectors, name: "Canvas", choices: ["1280 × 720", "1920 × 1080"]);
        Selector(parent: selectors, name: "Scale", choices: ["80% UI", "100% UI", "150% UI"]);
        Selector(parent: selectors, name: "View", choices: ["Fit to window", "1:1 pan"]);
        _panels.Label(parent: frame, name: "Endpoint", text: "Authored layout endpoint");
        var viewport = new ScrollContainer
        { Name = "Viewport", FollowFocus = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        frame.AddChild(node: viewport);
        var extent = new Control { Name = "Extent" };
        viewport.AddChild(node: extent);
        var canvas = new PanelContainer
        {
            Name = "Canvas",
            MouseFilter = Control.MouseFilterEnum.Stop,
            Theme = panel.Theme
        };
        extent.AddChild(node: canvas);
        var scroll = new ScrollContainer
        {
            Name = "LocalScroll",
            FollowFocus = true,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        canvas.AddChild(node: scroll);
        var content = new VBoxContainer { Name = "Content", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(node: content);
        _panels.Label(parent: content, name: "Identity", text: Text(value: state, key: "id"));
        _panels.Label(parent: content, name: "Title", text: Text(value: state, key: "title"));
        _panels.Label(parent: content, name: "World", text: Text(value: state, key: "world"));
        _panels.Label(parent: content, name: "Scope",
                text: "Inspection example — no settings, saves or bindings are persisted.");
        _panels.Label(parent: content, name: "Status", text: Text(value: state, key: "status"));
        _panels.Label(parent: content, name: "Local", text: "Local preferences — this device only; World continues.");
        SettingsFields(state: state, content: content);
        _panels.Label(parent: content, name: "Host", text: "Host balance — host chooses at new-run start or load; "
                + "no live reload. Local preferences are separate.");
        _panels.Label(parent: content, name: "Placeholder", text: Text(value: state, key: "placeholder"));
        _panels.Label(parent: content, name: "Expanded", text: Text(value: state, key: "expanded"));
        _panels.Diagnostics(state: state, content: content);
        _panels.Action(parent: content, name: "CopyDetails", text: "Copy complete diagnostics");
        _panels.Action(parent: content, name: "Recheck", text: "Recheck resources example");
        _panels.Action(parent: content, name: "Return", text: "Return to active world");
        WireSelectors(selectors: selectors, state: state);
    }

    private void Selector(Node parent, string name, string[] choices)
    {
        _gateway.RequireThread();
        var selector = new OptionButton
        {
            Name = name,
            TooltipText = "Inspection " + name,
            CustomMinimumSize = new Vector2(x: 224, y: 48)
        };
        foreach (string choice in choices)
        {
            selector.AddItem(label: choice);
        }
        parent.AddChild(node: selector);
    }

    private void WireSelectors(HBoxContainer selectors, JsonElement state)
    {
        _gateway.RequireThread();
        OptionButton canvas = selectors.GetNode<OptionButton>(path: "Canvas");
        OptionButton scale = selectors.GetNode<OptionButton>(path: "Scale");
        OptionButton view = selectors.GetNode<OptionButton>(path: "View");
        int requested = state.GetProperty(propertyName: "preferences").GetProperty(propertyName: "scale").GetInt32();
        scale.Select(idx: requested == 80 ? 0 : requested == 100 ? 1 : 2);
        long generation = _generation;
        OptionButton.ItemSelectedEventHandler apply = index => ApplySelectors(selectors: selectors,
                generation: generation, index: index);
        canvas.ItemSelected += apply;
        scale.ItemSelected += apply;
        view.ItemSelected += apply;
        ApplySelectors(selectors: selectors, generation: generation, index: 0);
    }

    private void ApplySelectors(HBoxContainer selectors, long generation, long index)
    {
        _gateway.RequireThread();
        _ = index;
        if (_accepting && generation == _generation)
        {
            OptionButton canvas = selectors.GetNode<OptionButton>(path: "Canvas");
            OptionButton scale = selectors.GetNode<OptionButton>(path: "Scale");
            OptionButton view = selectors.GetNode<OptionButton>(path: "View");
            Endpoint(width: canvas.Selected == 0 ? 1280 : 1920, height: canvas.Selected == 0 ? 720 : 1080,
                    percent: scale.Selected == 0 ? 80 : scale.Selected == 1 ? 100 : 150, fit: view.Selected == 0);
        }
    }

    private void SettingsFields(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        JsonElement preferences = state.GetProperty(propertyName: "preferences");
        var fields = new GridContainer { Name = "Preferences", Columns = 2 };
        content.AddChild(node: fields);
        _panels.Label(parent: fields, name: "ResolutionCaption", text: "Display resolution");
        Selector(parent: fields, name: "Resolution", choices: ["1280x720", "1920x1080"]);
        fields.GetNode<OptionButton>(path: "Resolution").Select(idx:
                Same(left: Text(value: preferences, key: "resolution"), right: "1280x720") ? 0 : 1);
        _panels.Label(parent: fields, name: "FullscreenCaption", text: "Fullscreen");
        var fullscreen = new CheckButton
        {
            Name = "Fullscreen",
            ButtonPressed = preferences.GetProperty(propertyName: "fullscreen").GetBoolean()
        };
        fields.AddChild(node: fullscreen);
        _panels.Label(parent: fields, name: "UiScaleCaption", text: "UI scale — independent of world zoom");
        Selector(parent: fields, name: "UiScale", choices: ["80%", "100%", "150%"]);
        int percent = preferences.GetProperty(propertyName: "scale").GetInt32();
        fields.GetNode<OptionButton>(path: "UiScale").Select(idx: percent == 80 ? 0 : percent == 100 ? 1 : 2);
        foreach (string key in new[] { "master", "effects", "ambience" })
        {
            _panels.Label(parent: fields, name: key + "Caption", text: key + " volume (0–100)");
            var slider = new HSlider
            {
                Name = key,
                MinValue = 0,
                MaxValue = 100,
                Step = 1,
                Value = preferences.GetProperty(propertyName: key).GetInt32(),
                CustomMinimumSize = new Vector2(x: 224, y: 48)
            };
            fields.AddChild(node: slider);
        }
        Bindings(state: state, content: content);
        bool loading = Same(left: Text(value: state, key: "status"), right: "loading");
        if (loading)
        {
            _panels.Label(parent: content, name: "Loading", text: "Loading local preferences — wait; World continues.");
            foreach (Control control in fields.GetChildren().OfType<Control>())
            {
                control.FocusMode = Control.FocusModeEnum.None;
                control.MouseFilter = Control.MouseFilterEnum.Ignore;
                if (control is BaseButton button)
                {
                    button.Disabled = true;
                }
                if (control is Slider slider)
                {
                    slider.Editable = false;
                }
            }
        }
    }

    private void Bindings(JsonElement state, VBoxContainer content)
    {
        _gateway.RequireThread();
        var bindings = new VBoxContainer { Name = "Bindings" };
        content.AddChild(node: bindings);
        _panels.Label(parent: bindings, name: "Caption",
                text: "Current input references — sample remapping and conflicts");
        foreach (JsonElement binding in state.GetProperty(propertyName: "bindings").EnumerateArray())
        {
            var row = new VBoxContainer { Name = "Binding" + bindings.GetChildCount() };
            bindings.AddChild(node: row);
            _panels.Label(parent: row, name: "Action", text: Text(value: binding, key: "action"));
            _panels.Label(parent: row, name: "Current", text: "Current: " + Text(value: binding, key: "current"));
            _panels.Label(parent: row, name: "Default", text: "Default: " + Text(value: binding, key: "default"));
            _panels.Label(parent: row, name: "State", text: Text(value: binding, key: "state"));
        }
        if (state.GetProperty(propertyName: "bindings").GetArrayLength() == 0)
        {
            _panels.Label(parent: bindings, name: "Empty", text: "No input actions available — 0 results.");
        }
        _panels.Action(parent: bindings, name: "Reset", text: "Reset bindings example");
    }
}
