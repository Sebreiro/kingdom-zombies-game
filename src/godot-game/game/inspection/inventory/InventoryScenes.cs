using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Inventory;

/// <summary>Builds the inventory sample scenes and owns the nodes, textures and styles they create.</summary>
internal sealed class InventoryScenes
{
    internal InventoryScenes(Control root, MainThreadGateway gateway, JsonElement definitions, JsonElement icons,
            InventoryChecks checks)
    {
        _root = root;
        _gateway = gateway;
        _definitions = definitions;
        _icons = icons;
        _checks = checks;
    }

    internal void Attach(JsonElement state)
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

    internal void ProjectInventory(JsonElement state)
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

    internal void ProjectSlots(JsonElement state, Node content)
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
            JsonElement? item = InventoryLayouts.ResolveQuick(state: state, index: index);
            string text = item.HasValue ? Details(item: item.Value)
                    : state.GetProperty(propertyName: "quick")[index].ValueKind == JsonValueKind.Null
                            ? "Unbound" : "Reference lost — exact stack no longer carried";
            AddLabel(parent: quick, name: "Quick" + (index + 1).ToString(provider: CultureInfo.InvariantCulture),
                    text: "Food reference " + (index + 1).ToString(provider: CultureInfo.InvariantCulture)
                            + " · " + text);
        }
    }

    internal void AddCells(Control parent, int columns, int rows)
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

    internal void AddIcon(Node parent, JsonElement item, bool rotated)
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

    internal string Details(JsonElement item)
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

    internal void AddLabel(Node parent, string name, string text)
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

    internal void ProjectTargetRegion(Control parent, JsonElement target, string selected)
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

    internal void Clear()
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

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _definitions;
    private readonly JsonElement _icons;
    private readonly InventoryChecks _checks;
    private readonly List<Node> _owned = [];
    private readonly List<AtlasTexture> _textures = [];
    private readonly List<StyleBoxFlat> _styles = [];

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
            int[] size = InventoryLayouts.Footprint(width: footprint[0].GetInt32(), height: footprint[1].GetInt32(),
                    rotated: rotated);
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
}
