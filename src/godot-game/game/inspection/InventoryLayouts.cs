using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Inventory;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Owns reusable inventory inspection projections, separate from gameplay transactions.</summary>
internal sealed class InventoryLayouts
{
    internal InventoryLayouts(Control root, MainThreadGateway gateway, byte[] pack, byte[][] inputs)
    {
        _root = root;
        _gateway = gateway;
        _pack = Read(bytes: pack);
        _legacy = InventoryJson.Same(left: InventoryJson.Text(value: _pack, key: "id"), right: "ui-legacy-stash");
        Bind(inputs: inputs);
        _data = Read(bytes: inputs[0]);
        _definitions = Read(bytes: inputs[1]).GetProperty(propertyName: "definitions").Clone();
        _icons = Read(bytes: inputs[2]).GetProperty(propertyName: "items").Clone();
        _checks = new InventoryChecks(definitions: _definitions, icons: _icons);
        _legacyChecks = new InventoryLegacyChecks(checks: _checks, data: _data, definitions: _definitions);
        _checks.ValidateIcons(weapons: Read(bytes: inputs[3]), clothing: Read(bytes: inputs[4]));
        ValidateData();
    }

    /// <summary>Returns the logical equipment identities exposed by this projection.</summary>
    internal static string[] SlotIds()
    {
        return ["headwear", "face", "torso", "legs", "body-armor", "gloves", "boots", "backpack", "belt",
            "left-hand", "right-hand"];
    }

    /// <summary>Returns the displayed cell footprint for an inspection item.</summary>
    internal static int[] Footprint(int width, int height, bool rotated)
    {
        if (width is < 1 or > 16 || height is < 1 or > 16)
        {
            throw new InvalidDataException(message: "INVENTORY_FOOTPRINT");
        }

        return rotated ? [height, width] : [width, height];
    }

    /// <summary>Returns detached saved geometry independently of the current destination preview.</summary>
    internal static JsonElement SavedLayout(JsonElement sample)
    {
        return sample.GetProperty(propertyName: "saved").Clone();
    }

    /// <summary>Returns exact target identities in their displayed selection order.</summary>
    internal static string[] TargetIds(JsonElement sample)
    {
        return [.. sample.GetProperty(propertyName: "targets").EnumerateArray()
                .Select(selector: row => InventoryJson.Text(value: row, key: "id"))];
    }

    /// <summary>Resolves a food shortcut to its actual carried instance.</summary>
    internal static JsonElement? ResolveQuick(JsonElement state, int index)
    {
        if (index is < 0 or > 3)
        {
            throw new InvalidDataException(message: "INVENTORY_QUICK_INDEX");
        }

        JsonElement reference = state.GetProperty(propertyName: "quick")[index];
        if (reference.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        string id = reference.GetString() ?? throw new InvalidDataException(message: "INVENTORY_QUICK");
        foreach (JsonElement item in state.GetProperty(propertyName: "items").EnumerateArray())
        {
            if (InventoryJson.Same(left: InventoryJson.Text(value: item, key: "id"), right: id))
            {
                return item.Clone();
            }
        }

        return null;
    }

    /// <summary>Reads strict detached UTF-8 data before any native access.</summary>
    internal static JsonElement Read(byte[] bytes)
    {
        if (bytes.Length is 0 or > 1048576 || bytes[0] == 239)
        {
            throw new InvalidDataException(message: "INVENTORY_DOCUMENT_SIZE");
        }

        string text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes: bytes);
        using var document = JsonDocument.Parse(json: text, options: new JsonDocumentOptions { MaxDepth = 24 });
        int count = 0;
        InventoryJson.CheckValue(value: document.RootElement, count: ref count);
        return document.RootElement.Clone();
    }

    /// <summary>Projects a named sample, never performing the game operation it describes.</summary>
    internal void Open(string id)
    {
        _gateway.RequireThread();
        JsonElement state = InventoryJson.Find(rows: _data.GetProperty(propertyName: "samples"), id: id);
        Project(snapshot: JsonSerializer.SerializeToUtf8Bytes(value: state), generation: checked(_generation + 1));
    }

    /// <summary>Rejects stale generations and invalid candidates before replacing owned controls.</summary>
    internal void Project(byte[] snapshot, long generation)
    {
        _gateway.RequireThread();
        JsonElement state = Read(bytes: snapshot);
        if (_legacy)
        {
            _legacyChecks.ValidateLegacyState(state: state);
        }
        else
        {
            _checks.ValidateState(state: state);
        }

        if (!_accepting || generation <= _generation || !_root.IsInsideTree())
        {
            throw new InvalidOperationException(message: "INVENTORY_NOT_ACTIVE");
        }

        Clear();
        _generation = generation;
        Attach(state: state);
        if (_legacy)
        {
            ProjectLegacy(state: state);
        }
        else
        {
            ProjectInventory(state: state);
        }
    }

    /// <summary>Closes acceptance before native rows and owned atlas views are retired.</summary>
    internal void Close()
    {
        _gateway.RequireThread();
        _accepting = false;
        _generation = checked(_generation + 1);
        Clear();
    }

    private static readonly string[] _paths = ["content/ui/inventory.json", "content/config/items.json",
        "content/packs/ui-identity.json", "content/packs/items-01-10.json", "content/packs/items-11-24.json",
        "assets/equipment/items-01-10.png", "assets/equipment/items-11-24.png", "assets/ui/InspectionTheme.tres",
        "assets/ui/LiberationSans.ttf", "assets/ui/PerfectDOSVGA437.ttf", "assets/ui/Fallback.ttf",
        "assets/common/donor-kit.png"];
    private readonly bool _legacy;
    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _pack;
    private readonly JsonElement _data;
    private readonly JsonElement _definitions;
    private readonly JsonElement _icons;
    private readonly InventoryChecks _checks;
    private readonly InventoryLegacyChecks _legacyChecks;
    private readonly List<Node> _owned = [];
    private readonly List<AtlasTexture> _textures = [];
    private readonly List<StyleBoxFlat> _styles = [];
    private bool _accepting = true;
    private long _generation;

    private void Bind(byte[][] inputs)
    {
        JsonElement bindings = _pack.GetProperty(propertyName: "bindings");
        if (!InventoryJson.Same(left: InventoryJson.Text(value: _pack, key: "id"), right: "ui-inventory")
                && !_legacy
                || !_pack.GetProperty(propertyName: "sampleDataOnly").GetBoolean()
                || bindings.GetArrayLength() != _paths.Length || inputs.Length != _paths.Length)
        {
            throw new InvalidDataException(message: "INVENTORY_BINDINGS");
        }

        for (int index = 0; index < _paths.Length; index++)
        {
            string digest = Convert.ToHexStringLower(inArray: SHA256.HashData(source: inputs[index]));
            if (!InventoryJson.Same(left: InventoryJson.Text(value: bindings[index], key: "path"),
                    right: _legacy && index == 0 ? "content/ui/legacy-stash-targets.json" : _paths[index])
                    || !InventoryJson.Same(left: InventoryJson.Text(value: bindings[index], key: "sha256"),
                            right: digest))
            {
                throw new InvalidDataException(message: "INVENTORY_BINDING_HASH " + _paths[index]);
            }
        }
    }

    private void ValidateData()
    {
        if (_legacy)
        {
            _legacyChecks.ValidateLegacyData();
            return;
        }

        if (!InventoryJson.Same(left: InventoryJson.Text(value: _data, key: "id"), right: "inventory-layouts")
                || _data.GetProperty(propertyName: "version").GetInt32() != 1)
        {
            throw new InvalidDataException(message: "INVENTORY_DATA_ID");
        }

        JsonElement samples = _data.GetProperty(propertyName: "samples");
        InventoryJson.Unique(rows: samples);
        if (samples.GetArrayLength() is < 1 or > 64)
        {
            throw new InvalidDataException(message: "INVENTORY_SAMPLE_COUNT");
        }

        foreach (JsonElement state in samples.EnumerateArray())
        {
            _checks.ValidateState(state: state);
        }
    }

    private void Attach(JsonElement state)
    {
        _gateway.RequireThread();
        var panel = new PanelContainer
        {
            Name = "Inventory",
            Position = new Vector2(x: 0, y: 80),
            Size = new Vector2(x: 1168, y: 600),
            Theme = HubResources.Keep(resource: ResourceLoader.Load<Theme>(
                    path: "res://assets/ui/InspectionTheme.tres"))
        };
        var scroll = new ScrollContainer { Name = "Scroll" };
        var content = new VBoxContainer { Name = "Content", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _root.AddChild(node: panel);
        _owned.Add(item: panel);
        panel.AddChild(node: scroll);
        scroll.AddChild(node: content);
        AddLabel(parent: content, name: "Title", text: InventoryJson.Text(value: state, key: "name") + " · "
                + InventoryJson.Text(value: state, key: "id"));
        AddLabel(parent: content, name: "Scope", text: "Layout example — gameplay actions are not active.");
        var warning = new Label
        {
            Name = "Warning",
            Text = "World continues. " + InventoryJson.Text(value: state, key: "warning"),
            ZIndex = 100,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Size = new Vector2(x: 1168, y: 76),
            Theme = panel.Theme
        };
        _root.AddChild(node: warning);
        _owned.Add(item: warning);
    }

    private void ProjectInventory(JsonElement state)
    {
        _gateway.RequireThread();
        Node content = _root.GetNode(path: "Inventory/Scroll/Content");
        JsonElement hud = state.GetProperty(propertyName: "hud");
        AddLabel(parent: content, name: "HUD", text: "Health " + hud.GetProperty(propertyName: "health")
                + " / 100 · Stamina " + hud.GetProperty(propertyName: "stamina") + " / 100 · Day "
                + hud.GetProperty(propertyName: "day") + " · " + hud.GetProperty(propertyName: "hour")
                + ":00 · " + InventoryJson.Text(value: hud, key: "phase") + " · "
                + InventoryJson.Text(value: hud, key: "load"));
        decimal weight = 0;
        int money = 0;
        foreach (JsonElement item in state.GetProperty(propertyName: "items").EnumerateArray())
        {
            JsonElement definition = InventoryJson.Find(rows: _definitions,
                    id: InventoryJson.Text(value: item, key: "definition"));
            weight += definition.GetProperty(propertyName: "weightKilograms").GetDecimal()
                    * item.GetProperty(propertyName: "quantity").GetInt32();
            money += InventoryJson.Text(value: item, key: "definition") is "IT-01"
                    ? item.GetProperty(propertyName: "quantity").GetInt32() : 0;
        }

        AddLabel(parent: content, name: "Weight", text: "Carried weight " + weight.ToString(
                provider: CultureInfo.InvariantCulture) + " kg · Money "
                + money.ToString(provider: CultureInfo.InvariantCulture));
        AddLabel(parent: content, name: "Teammates", text: string.Join(separator: " · ", values:
                hud.GetProperty(propertyName: "teammates").EnumerateArray()
                        .Select(selector: value => value.GetString())));
        ProjectSlots(state: state, content: content);
        ProjectGrids(state: state, content: content);
        ProjectActions(state: state, content: content);
    }

    private void ProjectSlots(JsonElement state, Node content)
    {
        _gateway.RequireThread();
        var slots = new VBoxContainer { Name = "Slots" };
        content.AddChild(node: slots);
        foreach (JsonElement slot in state.GetProperty(propertyName: "slots").EnumerateArray())
        {
            string id = InventoryJson.Text(value: slot, key: "id");
            var row = new HBoxContainer { Name = id };
            slots.AddChild(node: row);
            row.SetMeta(name: "resource_id", value: id);
            AddLabel(parent: row, name: "Location", text: id);
            JsonElement reference = slot.GetProperty(propertyName: "item");
            if (reference.ValueKind == JsonValueKind.Null)
            {
                AddLabel(parent: row, name: "Empty", text: "Empty");
            }
            else
            {
                JsonElement item = InventoryJson.Find(rows: state.GetProperty(propertyName: "items"),
                        id: reference.GetString() ?? "");
                AddIcon(parent: row, item: item, rotated: false);
                AddLabel(parent: row, name: "Item", text: Details(item: item));
            }
        }

        var quick = new VBoxContainer { Name = "Quick" };
        content.AddChild(node: quick);
        for (int index = 0; index < 4; index++)
        {
            JsonElement? item = ResolveQuick(state: state, index: index);
            string text = item.HasValue ? Details(item: item.Value)
                    : state.GetProperty(propertyName: "quick")[index].ValueKind == JsonValueKind.Null
                            ? "Unbound" : "Reference lost — exact stack no longer carried";
            AddLabel(parent: quick, name: "Quick" + (index + 1).ToString(provider: CultureInfo.InvariantCulture),
                    text: "Food reference " + (index + 1).ToString(provider: CultureInfo.InvariantCulture)
                            + " · " + text);
        }
    }

    private void ProjectGrids(JsonElement state, Node content)
    {
        _gateway.RequireThread();
        var grids = new VBoxContainer { Name = "Grids" };
        content.AddChild(node: grids);
        foreach (JsonElement grid in state.GetProperty(propertyName: "grids").EnumerateArray())
        {
            var section = new VBoxContainer { Name = InventoryJson.Text(value: grid, key: "id") };
            grids.AddChild(node: section);
            section.SetMeta(name: "resource_id", value: InventoryJson.Text(value: grid, key: "id"));
            AddLabel(parent: section, name: "Title", text: InventoryJson.Text(value: grid, key: "title") + " · "
                    + InventoryJson.Text(value: grid, key: "source") + " · Depth "
                    + grid.GetProperty(propertyName: "depth")
                    + " · " + string.Join(separator: " > ", values: grid.GetProperty(propertyName: "breadcrumbs")
                            .EnumerateArray().Select(selector: value => value.GetString())));
            int columns = grid.GetProperty(propertyName: "columns").GetInt32();
            int rows = grid.GetProperty(propertyName: "rows").GetInt32();
            var surface = new Control
            {
                Name = "Cells",
                CustomMinimumSize = new Vector2(x: columns * 40, y: rows * 40)
            };
            section.AddChild(node: surface);
            AddCells(parent: surface, columns: columns, rows: rows);
            foreach (JsonElement item in state.GetProperty(propertyName: "items").EnumerateArray().Where(
                    predicate: item => InventoryJson.Same(left: item.GetProperty(propertyName: "grid").ToString(),
                            right: InventoryJson.Text(value: grid, key: "id"))))
            {
                AddPlaced(parent: surface, item: item);
                AddLabel(parent: section, name: "Details" + InventoryJson.Text(value: item, key: "id"),
                        text: Details(item: item));
            }
        }

        int count = state.GetProperty(propertyName: "items").GetArrayLength();
        AddLabel(parent: content, name: "Collection", text: count.ToString(provider: CultureInfo.InvariantCulture)
                + (count == 1 ? " item" : " items") + " · " + InventoryJson.Text(value: state, key: "status"));
    }

    private void AddCells(Control parent, int columns, int rows)
    {
        _gateway.RequireThread();
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                parent.AddChild(node: new ColorRect
                {
                    Name = "Cell" + x.ToString(provider: CultureInfo.InvariantCulture)
                            + "_" + y.ToString(provider: CultureInfo.InvariantCulture),
                    Position = new Vector2(x: x * 40, y: y * 40),
                    Size = new Vector2(x: 39, y: 39),
                    Color = Color.FromHtml(rgba: "#35433F"),
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
            }
        }
    }

    private void AddPlaced(Control parent, JsonElement item)
    {
        _gateway.RequireThread();
        int[] size = _checks.ItemSize(item: item);
        var box = new Control
        {
            Name = InventoryJson.Text(value: item, key: "id"),
            Position = new Vector2(x: item.GetProperty(propertyName: "x").GetInt32() * 40,
                    y: item.GetProperty(propertyName: "y").GetInt32() * 40),
            Size = new Vector2(x: size[0] * 40, y: size[1] * 40),
            TooltipText = Details(item: item),
            ZIndex = 1
        };
        parent.AddChild(node: box);
        box.SetMeta(name: "resource_id", value: InventoryJson.Text(value: item, key: "id"));
        AddIcon(parent: box, item: item, rotated: item.GetProperty(propertyName: "rotated").GetBoolean());
        AddLabel(parent: box, name: "Count", text: "×" + item.GetProperty(propertyName: "quantity"));
    }

    private void AddIcon(Node parent, JsonElement item, bool rotated)
    {
        _gateway.RequireThread();
        JsonElement icon = InventoryJson.Find(rows: _icons, id: InventoryJson.Text(value: item, key: "definition"));
        int[] rect = [.. icon.GetProperty(propertyName: "atlasRect").EnumerateArray()
                .Select(selector: value => value.GetInt32())];
        var texture = new AtlasTexture
        {
            Atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                    path: "res://" + InventoryJson.Text(value: icon, key: "texture"))),
            Region = new Rect2(x: rect[0], y: rect[1],
                    width: rect[2], height: rect[3]),
            FilterClip = true
        };
        _textures.Add(item: texture);
        var image = new TextureRect
        {
            Name = "Icon",
            Texture = texture,
            Size = new Vector2(x: 32, y: 32),
            CustomMinimumSize = new Vector2(x: 32, y: 32),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            RotationDegrees = rotated ? 90 : 0,
            PivotOffset = new Vector2(x: 16, y: 16),
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        image.SetMeta(name: "canonical_icon", value: InventoryJson.Text(value: icon, key: "icon"));
        parent.AddChild(node: image);
    }

    private string Details(JsonElement item)
    {
        JsonElement definition = InventoryJson.Find(rows: _definitions,
                id: InventoryJson.Text(value: item, key: "definition"));
        int[] size = _checks.ItemSize(item: item);
        JsonElement maximum = definition.GetProperty(propertyName: "conditionMaximum");
        string condition = maximum.ValueKind == JsonValueKind.Null ? "No condition wear"
                : item.GetProperty(propertyName: "current") + " / " + maximum
                        + (item.GetProperty(propertyName: "current").GetInt32() == 0 ? " · X Broken" : " · Usable");
        return InventoryJson.Text(value: item, key: "label") + " · " + InventoryJson.Text(value: item, key: "id")
                + " · "
                + InventoryJson.Text(value: item, key: "definition") + " · Quantity "
                + item.GetProperty(propertyName: "quantity")
                + " / " + definition.GetProperty(propertyName: "maxStack") + " · " + size[0].ToString(
                        provider: CultureInfo.InvariantCulture) + "×"
                + size[1].ToString(provider: CultureInfo.InvariantCulture)
                + " cells · " + condition + " · Unit weight " + definition.GetProperty(propertyName: "weightKilograms")
                + " kg · Slot " + definition.GetProperty(propertyName: "slot") + " · Storage "
                + definition.GetProperty(propertyName: "storage") + " · Location "
                + (item.GetProperty(propertyName: "grid").ValueKind == JsonValueKind.Null ? "Equipped"
                        : item.GetProperty(propertyName: "grid").ToString()) + " · "
                + InventoryJson.Text(value: definition, key: "descriptionKey");
    }

    private void ProjectActions(JsonElement state, Node content)
    {
        _gateway.RequireThread();
        JsonElement drag = state.GetProperty(propertyName: "drag");
        if (drag.ValueKind != JsonValueKind.Null)
        {
            JsonElement item = InventoryJson.Find(rows: state.GetProperty(propertyName: "items"),
                    id: InventoryJson.Text(value: drag, key: "item"));
            var ghost = new HBoxContainer { Name = "DragGhost" };
            content.AddChild(node: ghost);
            bool rotated = drag.GetProperty(propertyName: "rotated").GetBoolean();
            JsonElement definition = InventoryJson.Find(rows: _definitions,
                    id: InventoryJson.Text(value: item, key: "definition"));
            JsonElement footprint = definition.GetProperty(propertyName: "footprint");
            int[] size = Footprint(width: footprint[0].GetInt32(), height: footprint[1].GetInt32(), rotated: rotated);
            var layout = new Control
            {
                Name = "Footprint",
                CustomMinimumSize = new Vector2(x: size[0] * 40,
                        y: size[1] * 40),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
            };
            ghost.AddChild(node: layout);
            layout.SetMeta(name: "resource_id", value: InventoryJson.Text(value: item, key: "id"));
            AddIcon(parent: layout, item: item, rotated: rotated);
            layout.GetNode<TextureRect>(path: "Icon").Position = new Vector2(x: size[0] * 20 - 16,
                    y: size[1] * 20 - 16);
            AddLabel(parent: ghost, name: "Fit", text: (_checks.Fits(state: state) ? "Valid fit" : "Invalid fit")
                    + " · " + InventoryJson.Text(value: drag, key: "grid") + " · Depth "
                    + drag.GetProperty(propertyName: "depth")
                    + " · Preview only; original item remains in place");
        }

        JsonElement split = state.GetProperty(propertyName: "split");
        if (split.ValueKind != JsonValueKind.Null)
        {
            AddLabel(parent: content, name: "Split", text: "Split preview · "
                    + InventoryJson.Text(value: split, key: "item")
                    + " · Move " + split.GetProperty(propertyName: "amount") + " · No quantities changed");
        }

        AddLabel(parent: content, name: "Transfer", text: InventoryJson.Text(value: state, key: "transfer"));
        AddLabel(parent: content, name: "WorldDrop", text: InventoryJson.Text(value: state, key: "worldDrop"));
        AddLabel(parent: content, name: "Actions", text: "Rotate · Split · Transfer · Assign food reference"
                + " · Drop to world"
                + " — layout samples only");
    }

    private void AddLabel(Node parent, string name, string text)
    {
        _gateway.RequireThread();
        parent.AddChild(node: new Label
        {
            Name = name,
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        });
    }

    private void ProjectLegacy(JsonElement state)
    {
        _gateway.RequireThread();
        Node content = _root.GetNode(path: "Inventory/Scroll/Content");
        AddLabel(parent: content, name: "CharacterContext", text: "Character · "
                + InventoryJson.Text(value: state.GetProperty(propertyName: "character"), key: "id"));
        ProjectInventory(state: state.GetProperty(propertyName: "character"));
        var legacy = new VBoxContainer { Name = "Compatibility" };
        content.AddChild(node: legacy);
        AddLabel(parent: legacy, name: "Notice", text: "Saved layout differs from current rules."
                + " Existing contents are shown in their saved positions.");
        AddLabel(parent: legacy, name: "Badges", text: string.Join(separator: " · ", values:
                state.GetProperty(propertyName: "badges").EnumerateArray()
                        .Select(selector: value => value.GetString())));
        ProjectHistoric(parent: legacy, grid: SavedLayout(sample: state), name: "Saved", current: false);
        ProjectHistoric(parent: legacy, grid: state.GetProperty(propertyName: "currentDestination"),
                name: "CurrentDestination", current: true);
        AddLabel(parent: legacy, name: "Guidance", text: InventoryJson.Text(value: state, key: "guidance"));
        AddLabel(parent: legacy, name: "Extraction", text: InventoryJson.Text(value: state, key: "extraction"));
        ProjectStash(state: state, content: content);
        ProjectTargets(state: state, content: content);
    }

    private void ProjectHistoric(Node parent, JsonElement grid, string name, bool current)
    {
        _gateway.RequireThread();
        var section = new VBoxContainer { Name = name };
        parent.AddChild(node: section);
        section.SetMeta(name: "resource_id", value: InventoryJson.Text(value: grid, key: "id"));
        AddLabel(parent: section, name: "Title", text: (current ? "Current destination" : "Saved layout")
                + " · " + InventoryJson.Text(value: grid, key: "title") + " · "
                + InventoryJson.Text(value: grid, key: "id")
                + " · Depth " + grid.GetProperty(propertyName: "depth") + " · Slot "
                + InventoryJson.Text(value: grid, key: "slot"));
        var surface = new Control
        {
            Name = "Cells",
            ClipContents = true,
            CustomMinimumSize = new Vector2(
                    x: grid.GetProperty(propertyName: "columns").GetInt32() * 40,
                    y: grid.GetProperty(propertyName: "rows").GetInt32() * 40)
        };
        section.AddChild(node: surface);
        AddCells(parent: surface, columns: grid.GetProperty(propertyName: "columns").GetInt32(),
                rows: grid.GetProperty(propertyName: "rows").GetInt32());
        foreach (JsonElement item in grid.GetProperty(propertyName: "items").EnumerateArray())
        {
            ProjectHistoricItem(parent: surface, item: item, current: current);
        }

        AddLabel(parent: section, name: "Count", text: grid.GetProperty(propertyName: "items").GetArrayLength()
                .ToString(provider: CultureInfo.InvariantCulture) + " items · Contents unchanged by preview");
    }

    private void ProjectHistoricItem(Control parent, JsonElement item, bool current)
    {
        _gateway.RequireThread();
        JsonElement saved = item.GetProperty(propertyName: "savedFootprint");
        bool rotated = item.GetProperty(propertyName: "rotated").GetBoolean();
        int[] size = current ? _checks.ItemSize(item: item) : Footprint(width: saved[0].GetInt32(),
                height: saved[1].GetInt32(), rotated: rotated);
        var box = new Control
        {
            Name = InventoryJson.Text(value: item, key: "id"),
            ZIndex = 2,
            Position = new Vector2(x: item.GetProperty(propertyName: "x").GetInt32() * 40,
                    y: item.GetProperty(propertyName: "y").GetInt32() * 40),
            Size = new Vector2(x: size[0] * 40, y: size[1] * 40)
        };
        parent.AddChild(node: box);
        box.SetMeta(name: "resource_id", value: InventoryJson.Text(value: item, key: "id"));
        if (InventoryJson.Same(left: InventoryJson.Text(value: item, key: "definition"), right: "IT-99"))
        {
            AddLabel(parent: box, name: "Missing", text: "Missing definition IT-99 · Original save preserved");
        }
        else
        {
            AddIcon(parent: box, item: item, rotated: rotated);
            box.TooltipText = Details(item: item) + " · Saved footprint " + saved;
        }

        AddLabel(parent: box, name: "Count", text: "×" + item.GetProperty(propertyName: "quantity"));
        AddLabel(parent: box, name: "Identity", text: InventoryJson.Text(value: item, key: "label") + " · "
                + InventoryJson.Text(value: item, key: "id"));
    }

    private void ProjectStash(JsonElement state, Node content)
    {
        _gateway.RequireThread();
        JsonElement data = state.GetProperty(propertyName: "stash");
        var stash = new VBoxContainer { Name = "Stash" };
        content.AddChild(node: stash);
        AddLabel(parent: stash, name: "Context", text: "Shared stash · "
                + InventoryJson.Text(value: data, key: "context"));
        AddLabel(parent: stash, name: "Pages", text: "Page " + data.GetProperty(propertyName: "page")
                + " · Unlimited pages · Previous page / Next page · Create another page when needed");
        AddLabel(parent: stash, name: "Filters", text: "Visual filter example only · Name: "
                + InventoryJson.Text(value: data, key: "nameFilter") + " · Type: "
                + InventoryJson.Text(value: data, key: "typeFilter")
                + " · Gameplay filtering deferred to Phase 12");
        AddLabel(parent: stash, name: "Feedback", text: InventoryJson.Text(value: data, key: "feedback"));
        foreach (JsonElement grid in data.GetProperty(propertyName: "pages").EnumerateArray())
        {
            ProjectHistoric(parent: stash, grid: grid, name: InventoryJson.Text(value: grid, key: "id"), current: true);
        }
    }

    private void ProjectTargets(JsonElement state, Node content)
    {
        _gateway.RequireThread();
        var targets = new VBoxContainer { Name = "Targets" };
        content.AddChild(node: targets);
        AddLabel(parent: targets, name: "Selector", text: "Overlapping target selector · Selected "
                + InventoryJson.Text(value: state, key: "selected"));
        var map = new Control
        {
            Name = "Regions",
            CustomMinimumSize = new Vector2(x: 600, y: 160),
            ClipContents = true
        };
        targets.AddChild(node: map);
        foreach (JsonElement target in state.GetProperty(propertyName: "targets").EnumerateArray())
        {
            ProjectTargetRegion(parent: map, target: target,
                    selected: InventoryJson.Text(value: state, key: "selected"));
            var row = new VBoxContainer { Name = InventoryJson.Text(value: target, key: "id") };
            targets.AddChild(node: row);
            row.SetMeta(name: "resource_id", value: InventoryJson.Text(value: target, key: "id"));
            AddLabel(parent: row, name: "Identity", text: InventoryJson.Text(value: target, key: "name") + " · "
                    + InventoryJson.Text(value: target, key: "id") + " · "
                    + InventoryJson.Text(value: target, key: "kind"));
            AddLabel(parent: row, name: "Transfer", text: target.GetProperty(propertyName: "permitted").GetBoolean()
                    ? "Transfer preview permitted · No belongings moved" : "Transfer unavailable · "
                            + InventoryJson.Text(value: target, key: "feedback"));
            AddLabel(parent: row, name: "Feedback", text: InventoryJson.Text(value: target, key: "feedback"));
            ProjectSlots(state: target.GetProperty(propertyName: "gear"), content: row);
            ProjectHistoric(parent: row, grid: target.GetProperty(propertyName: "contents"),
                    name: "Contents", current: true);
        }
    }

    private void ProjectTargetRegion(Control parent, JsonElement target, string selected)
    {
        _gateway.RequireThread();
        JsonElement region = target.GetProperty(propertyName: "region");
        var box = new Panel
        {
            Name = InventoryJson.Text(value: target, key: "id"),
            Position = new Vector2(x: region[0].GetInt32(), y: region[1].GetInt32()),
            Size = new Vector2(x: region[2].GetInt32(), y: region[3].GetInt32())
        };
        parent.AddChild(node: box);
        box.SetMeta(name: "resource_id", value: InventoryJson.Text(value: target, key: "id"));
        if (InventoryJson.Same(left: InventoryJson.Text(value: target, key: "id"), right: selected))
        {
            var outline = new StyleBoxFlat
            {
                BgColor = new Color(r: 0, g: 0, b: 0, a: 0),
                BorderColor = Color.FromHtml(rgba: "#F4F2E8"),
                BorderWidthLeft = 1,
                BorderWidthRight = 1,
                BorderWidthTop = 1,
                BorderWidthBottom = 1
            };
            _styles.Add(item: outline);
            box.AddThemeStyleboxOverride(name: "panel", stylebox: outline);
            AddLabel(parent: box, name: "Marker", text: "Selected · " + InventoryJson.Text(value: target, key: "id"));
        }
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
        foreach (StyleBoxFlat style in _styles)
        {
            style.Dispose();
        }

        _styles.Clear();
    }
}
