using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The equipment and carried storage of the inventory workspace: the equipment slots with the silhouette, the four
/// quick slots, the carried storage with its bag boards, and the slot and board builders that the nearby pane and the
/// bag windows share.
/// </summary>
internal sealed class InventoryPaneStorage
{
    internal InventoryPaneStorage(FoundationInventoryWorkspace owner, MainThreadGateway gateway,
            FoundationInventoryInteraction model, InventoryPaneLayout layout, InventoryPanePointer pointer,
            InventoryPaneBags bags)
    {
        _owner = owner;
        _gateway = gateway;
        _model = model;
        _layout = layout;
        _pointer = pointer;
        _bags = bags;
    }

    internal Button? DrawEquipment()
    {
        _gateway.RequireThread();
        if (_owner.Content is null || _owner.Art is null)
        {
            return null;
        }

        _layout.LabelAt(parent: _owner.Content, text: "Equipment",
                at: new InventoryModelRect(x: 16, y: 4, width: 300, height: 36), heading: true);
        var silhouette = new TextureRect
        {
            Texture = _owner.Art.Silhouette(),
            Position = new Vector2(x: 120, y: 78),
            Size = new Vector2(x: 80, y: 280),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _owner.Content.AddChild(node: silhouette);
        ImmutableArray<InventoryModelItem> equipment = Items(view: _owner.Own);
        Font font = _owner.Art.Theme.DefaultFont;
        int[] tops = [InventoryPaneLayout.EquipmentTop, InventoryPaneLayout.EquipmentTop];
        Button? first = null;
        for (int index = 0; index < FoundationInventoryInteraction.Slots.Length; index++)
        {
            string slot = FoundationInventoryInteraction.Slots[index];
            InventoryModelItem? item = equipment.FirstOrDefault(predicate: entry =>
                    StringComparer.Ordinal.Equals(x: entry.Location.Slot, y: slot));
            int column = index < 6 ? 0 : 1;
            InventoryModelRect rect = InventoryPaneLayout.EquipmentFrame(column: column, top: tops[column],
                    wrapped: font.GetStringSize(text: SlotName(slot: slot),
                            fontSize: InventoryPaneLayout.SlotFontSize).X > InventoryPaneLayout.EquipmentWidth - 8);
            tops[column] = rect.Y + rect.Height + 4;
            Button button = DrawSlot(parent: _owner.Content, slot: slot, item: item, owner: _owner.OwnerId,
                    kind: "equipment", token: 0, frame: rect);
            first ??= button;
        }

        DrawQuick();
        return first;
    }

    internal void DrawStorage()
    {
        _gateway.RequireThread();
        if (_owner.Content is null)
        {
            return;
        }

        int width = _model.External ? 416 : _layout.Bounds().Width - 348;
        const int Left = 336;
        if (_owner.CampMode)
        {
            _ = _layout.BoundedHeading(parent: _owner.Content, text: "Carried storage", left: Left, top: 4,
                    limit: CampWindowChrome.CarriedLimit(stripLeft: _owner.CampStripLeft));
        }
        else
        {
            _layout.LabelAt(parent: _owner.Content, text: "Carried storage",
                    at: new InventoryModelRect(x: Left, y: 4, width: width, height: 36), heading: true);
        }

        VBoxContainer content = _layout.ScrollFlow(parent: _owner.Content, name: "CarriedStorage",
                at: new InventoryModelRect(x: Left, y: 50, width: width, height: 400));
        InventoryModelItem[] storage = [.. Items(view: _owner.Own)
                .Where(predicate: item => item.StorageWidth.HasValue)];
        if (storage.Length == 0)
        {
            _layout.TextLine(parent: content,
                    text: "No storage equipped.\nEquip clothing, a belt or a backpack with storage.");
        }

        foreach (InventoryModelItem item in storage)
        {
            AddStorage(parent: content, item: item, external: false, token: 0);
        }
    }

    /// <summary>
    /// Draws one equipment slot. Its title is a mouse-ignored child label, so the button itself carries the slot name:
    /// as its accessible name and ahead of the item details in its tooltip (UI-SPEC accessible names).
    /// </summary>
    internal Button DrawSlot(Control parent, string slot, InventoryModelItem? item, string owner, string kind,
            long token, InventoryModelRect frame, ScrollContainer? clip = null)
    {
        _gateway.RequireThread();
        string label = SlotName(slot: slot);
        var button = new Button
        {
            Name = (token > 0 ? "nearby_" : "") + kind + "_" + slot,
            TooltipText = item is null ? label + " empty" : "",
            AccessibilityName = item is null ? label + " empty"
                    : label + " · " + (_owner.Art?.Name(item: item) ?? item.Definition),
        };
        _layout.Put(control: button, frame: frame);
        parent.AddChild(node: button);
        var title = new Label
        {
            Name = "Label",
            Text = label,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        title.AddThemeFontSizeOverride(name: "font_size", fontSize: InventoryPaneLayout.SlotFontSize);
        button.AddChild(node: title);
        title.Position = new Vector2(x: 4, y: 2);
        title.Size = new Vector2(x: frame.Width - 8, y: frame.Height - InventoryPaneLayout.SlotIconRegion - 4);
        if (item is null)
        {
            var region = new Rect2(x: 4, y: frame.Height - InventoryPaneLayout.SlotIconRegion, width: frame.Width - 8,
                    height: 24);
            button.AddChild(node: new TextureRect
            {
                Name = "Icon",
                Position = region.Position,
                Size = region.Size,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
            var marker = new Label
            {
                Name = "Empty",
                Text = "Empty",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            button.AddChild(node: marker);
            marker.Position = region.Position;
            marker.Size = region.Size;
        }
        else
        {
            _owner.Grid?.Decorate(button: button, item: item, equipment: true);
            button.TooltipText = button.TooltipText.Length > 0 ? label + "\n" + button.TooltipText : label;
            button.GuiInput += input => _pointer.ItemInput(button: button, item: item, external: token > 0,
                    token: token, input: input);
        }

        _pointer.Targets.Add(item: new InventoryPaneTargetRegion(control: button, clip: clip, grid: null, slot: slot,
                owner: owner, kind: kind, occupied: item, token: token, quick: null));
        return button;
    }

    internal void AddStorage(VBoxContainer parent, InventoryModelItem item, bool external, long token)
    {
        _gateway.RequireThread();
        FoundationRunView? view = _bags.WindowView(id: item.Id, external: external);
        _layout.TextLine(parent: parent, text: _owner.Art?.Name(item: item) ?? item.Definition);
        if (view is null)
        {
            bool requested = _bags.DesiredWindows(root: external ? _owner.External : _owner.Own, external: external)
                    .Contains(item: item.Id);
            _layout.TextLine(parent: parent,
                    text: requested ? "Opening inventory…" : "Close a bag to see this inventory.");
            return;
        }

        AddBoard(parent: parent, grid: Board(view: view, container: item, token: token, ancestors: [item.Id]),
                external: external);
    }

    internal void AddBoard(VBoxContainer parent, InventoryModelGrid grid, bool external,
            ImmutableArray<(int x, int y)> highlights = default)
    {
        _gateway.RequireThread();
        if (_owner.Grid is null)
        {
            return;
        }

        Control board = _owner.Grid.Add(parent: parent, grid: grid, highlights: highlights,
                itemInput: (button, item, input) => _pointer.ItemInput(button: button, item: item,
                        external: external, token: grid.Token, input: input));
        _pointer.Targets.Add(item: new InventoryPaneTargetRegion(control: board,
                clip: parent.GetParent() as ScrollContainer, grid: grid, slot: null, owner: "", kind: "",
                occupied: null, token: grid.Token, quick: null));
    }

    internal static ImmutableArray<InventoryModelItem> Items(FoundationRunView? view)
    {
        return view is null ? [] : [.. view.Rows.Select(selector: InventoryReadback.ReadItem)];
    }

    internal static InventoryModelGrid Board(FoundationRunView view, InventoryModelItem? container, long token,
            ImmutableArray<long> ancestors)
    {
        return new InventoryModelGrid(kind: container is null ? "stash" : "container",
                id: container?.Id ?? view.Header.GetProperty(propertyName: "Page").GetInt32() - 1,
                width: view.Header.GetProperty(propertyName: "Width").GetInt32(),
                height: view.Header.GetProperty(propertyName: "Height").GetInt32(), container: container,
                token: token, items: Items(view: view), ancestors: ancestors);
    }

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationInventoryInteraction _model;
    private readonly InventoryPaneLayout _layout;
    private readonly InventoryPanePointer _pointer;
    private readonly InventoryPaneBags _bags;

    private void DrawQuick()
    {
        _gateway.RequireThread();
        if (_owner.Content is null)
        {
            return;
        }

        JsonElement? header = _owner.Own?.Header;
        for (int slot = 1; slot <= 4; slot++)
        {
            int number = slot;
            JsonElement reference = header is { } data ? data.GetProperty(propertyName: "Quick").EnumerateArray()
                    .FirstOrDefault(predicate: row => row.GetProperty(propertyName: "Slot").GetInt32() == number)
                    : default;
            string title = number.ToString(provider: CultureInfo.InvariantCulture);
            var button = new Button
            {
                Name = "Quick_" + title,
                Text = title,
                TooltipText = reference.ValueKind == JsonValueKind.Object
                        ? "Slot " + title + " assigned" : "Slot " + title + " empty. Drag carried food here.",
            };
            _layout.Put(control: button, frame: new InventoryModelRect(x: 16 + (slot - 1) * 58, y: 464,
                    width: 52, height: 46));
            _owner.Content.AddChild(node: button);
            _pointer.Targets.Add(item: new InventoryPaneTargetRegion(control: button, clip: null, grid: null,
                    slot: null, owner: "", kind: "", occupied: null, token: 0, quick: slot));
        }
    }

    private static string SlotName(string slot)
    {
        return slot switch
        {
            "body-armor" => "Body armor",
            "torso-clothing" => "Torso clothing",
            "left-hand" => "Left hand",
            "right-hand" => "Right hand",
            _ => char.ToUpperInvariant(c: slot[0]) + slot[1..],
        };
    }
}
